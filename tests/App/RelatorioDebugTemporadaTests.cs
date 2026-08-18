using FutSimulator.App;
using FutSimulator.CompetitionSystem;
using FutSimulator.Core;
using FutSimulator.DataLoader;
using FutSimulator.Debug;
using FutSimulator.Draft;
using FutSimulator.MatchEngine;
using FutSimulator.Season;
using FutSimulator.Stats;
using FutSimulator.World;
using Xunit;

namespace FutSimulator.Tests.App;

/// <summary>
/// Tarefa 9.7 — primeiro consumidor real de produção de
/// <c>DebugInspector</c>/<c>EventLogFormatter</c> (Sprint 6, RF-28/RF-29,
/// lição L17 — nenhuma peça nova pode ficar órfã): o
/// <see cref="RelatorioDebugTemporada"/> é gerado DE FATO pelo
/// <see cref="SeasonLoopOrquestrador.ExecutarTemporadaCompleta"/> ao encerrar
/// a temporada (CA1), o <see cref="DebugInspector"/> é assinado ao
/// <see cref="IEventBus"/> desde o início da temporada via
/// <see cref="CompositionRoot"/> (CA2), e o relatório reaproveita 100% a API
/// pública do módulo <c>Debug</c> — sem reimplementação (CA3), reportando
/// explicitamente "indisponível" por partida quando a temporada roda sem
/// <c>modoDebug</c> (CA4). Estendida na Tarefa 9.8 com os testes de
/// isolamento por <c>MatchId</c> (lição L15/ADR-009): múltiplas partidas na
/// mesma temporada, tanto sequenciais (loop completo) quanto concorrentes via
/// <c>Task.WhenAll</c> (ADR-005), nunca misturam decisões/eventos de
/// <c>MatchId</c>s diferentes na consulta de uma partida específica — sem
/// duplicar a cobertura do <c>DebugInspector</c> isolado (Sprint 6), o foco
/// aqui é a composição <c>RelatorioDebugTemporada</c> sobre o log acumulado +
/// inspector de vida longa. Validação em temporada headless completa com a
/// mesma fixture reduzida de <c>SeasonLoopEstatisticasAcumuladasTests</c>
/// (Tarefa 9.4): 12 clubes, 3 torneios de 4 (L14).
/// </summary>
public class RelatorioDebugTemporadaTests
{
    private static readonly string FixturesDir =
        Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "Fixtures");

    private static WorldDataPaths ValidPaths => new(
        Path.Combine(FixturesDir, "clubes.json"),
        Path.Combine(FixturesDir, "jogadores.json"),
        Path.Combine(FixturesDir, "estadios.json"),
        Path.Combine(FixturesDir, "competition_configs.json"));

    // ──────────────────────────────
    // Fixture — mesmo padrão de SeasonLoopEstatisticasAcumuladasTests (Tarefa
    // 9.4) / SeasonLoopDeterminismoTests (Tarefa 8.6).
    // ──────────────────────────────

    private static Clube CriarClube(string id, string nome)
    {
        return new Clube(ClubeId.From(id), nome, "Brasil", "XXX", "#FFF",
            EstadioId.From($"estadio_{id}"), new List<string> { "Brasileirao" });
    }

    private static Jogador CriarJogador(string id, string nome, Posicao posicao, ClubeId clubeOrigem)
    {
        return new Jogador(
            JogadorId.From(id), nome, 25, "Brasil", posicao, new List<Posicao>(),
            new AtributosTecnicos(70, 65, 60, 55, 50, 75),
            new AtributosFisicos(70, 65, 60, 55),
            new AtributosMentais(70, 65, 60, 55),
            clubeOrigem);
    }

    private static ClubeParticipante CriarParticipanteConfigurado(string clubeId, string nome, string formacaoNome = "4-4-2")
    {
        var clube = CriarClube(clubeId, nome);
        var formacao = Formacao.Criar(formacaoNome).Value;
        var participante = new ClubeParticipante(clube, formacao);

        var slots = FormacaoHelper.ObterSlots(formacaoNome).Value;
        var elenco = slots.Select((s, i) => CriarJogador($"{clubeId}_j{i:D2}", $"Jogador {clubeId} {i}", s.Posicao, clube.Id)).ToList();
        participante.PreencherElenco(elenco);

        var ids = elenco.Select(j => j.Id).ToArray();
        participante.Escalacao = Escalacao.Criar(ids.Take(11).ToArray(), ids.Skip(11).Take(9).ToArray(), ids[0]).Value;
        participante.TeamIdentity = TeamIdentity.Default;

        return participante;
    }

    private static CompetitionConfig CriarConfigBrasileirao(int numeroParticipantes) => new(
        Nome: "Brasileirão",
        Formato: FormatoCompeticao.PontosCorridos,
        NumeroRodadas: 1,
        NumeroParticipantes: numeroParticipantes,
        CriteriosDesempate: new List<string> { "vitorias", "saldoDeGols", "golsPro" },
        KnockoutRules: new KnockoutRules(TemProrrogacao: false, TemPenaltis: false, GolForaDesempata: false),
        ClassificadosPorFase: 0);

    private static CompetitionConfig CriarConfigCopaDoBrasil(int numeroParticipantes) => new(
        Nome: "Copa do Brasil",
        Formato: FormatoCompeticao.MataMataPuro,
        NumeroRodadas: 1,
        NumeroParticipantes: numeroParticipantes,
        CriteriosDesempate: new List<string> { "vitorias" },
        KnockoutRules: new KnockoutRules(TemProrrogacao: true, TemPenaltis: true, GolForaDesempata: false, MinutosProrrogacao: 1),
        ClassificadosPorFase: 0);

    private static CompetitionConfig CriarConfigLibertadores(int numeroParticipantes, int tamanhoGrupo, int classificadosPorFase) => new(
        Nome: "Libertadores",
        Formato: FormatoCompeticao.GruposMaisMatamate,
        NumeroRodadas: 2 * (tamanhoGrupo - 1),
        NumeroParticipantes: numeroParticipantes,
        CriteriosDesempate: new List<string> { "vitorias", "saldoDeGols", "golsPro" },
        KnockoutRules: new KnockoutRules(TemProrrogacao: true, TemPenaltis: true, GolForaDesempata: false, MinutosProrrogacao: 1),
        ClassificadosPorFase: classificadosPorFase);

    private static (TorneiosParticipantes torneios, Dictionary<ClubeParticipanteId, ClubeParticipante> clubesParticipantes)
        CriarFixtureTresTorneios()
    {
        var clubesBrasileirao = Enumerable.Range(0, 4)
            .Select(i => CriarParticipanteConfigurado($"br{i}", $"Brasileirão FC {i}"))
            .ToList();

        var clubesCopa = Enumerable.Range(0, 4)
            .Select(i => CriarParticipanteConfigurado($"cb{i}", $"Copa FC {i}"))
            .ToList();

        var clubesLibertadores = Enumerable.Range(0, 4)
            .Select(i => CriarParticipanteConfigurado($"lib{i}", $"Libertadores FC {i}"))
            .ToList();

        var torneios = new TorneiosParticipantes(
            CriarConfigBrasileirao(4), clubesBrasileirao,
            CriarConfigCopaDoBrasil(4), clubesCopa,
            CriarConfigLibertadores(4, tamanhoGrupo: 4, classificadosPorFase: 2), clubesLibertadores);

        var todosOsClubes = clubesBrasileirao.Concat(clubesCopa).Concat(clubesLibertadores)
            .ToDictionary(c => c.Id, c => c);

        return (torneios, todosOsClubes);
    }

    /// <summary>
    /// Monta um <see cref="CompetitionOrquestrador"/> com as mesmas
    /// dependências de <see cref="CriarLoop"/> — usado pelo teste de rodada
    /// concorrente (Tarefa 9.8), que exercita o caminho paralelo
    /// (<c>Task.WhenAll</c>, ADR-005) que o <see cref="SeasonLoopOrquestrador"/>
    /// não expõe (sempre sequencial).
    /// </summary>
    private static CompetitionOrquestrador CriarCompetitionOrquestrador()
    {
        var matchEngine = new MatchEngineService();
        var matchSetupService = new MatchSetupService(
            new PreMatchValidator(new EscalacaoValidator()),
            new IAEscalacaoGenerator(),
            new IATeamIdentityGenerator());

        return new CompetitionOrquestrador(new RodadaOrquestrador(matchEngine, matchSetupService));
    }

    private static SeasonLoopOrquestrador CriarLoop()
    {
        var matchEngine = new MatchEngineService();
        var matchSetupService = new MatchSetupService(
            new PreMatchValidator(new EscalacaoValidator()),
            new IAEscalacaoGenerator(),
            new IATeamIdentityGenerator());
        var rodadaOrquestrador = new RodadaOrquestrador(matchEngine, matchSetupService);

        return new(
            new DraftOrchestrator(new DraftSorter(), new DraftChoiceHandler()),
            new EscalacaoValidator(),
            new IAEscalacaoGenerator(),
            new IATeamIdentityGenerator(),
            new CompetitionOrquestrador(rodadaOrquestrador),
            new MataMataOrquestrador(matchEngine),
            matchSetupService);
    }

    public static IEnumerable<object[]> TresSeedsVariadas()
    {
        yield return new object[] { 111 };
        yield return new object[] { 222 };
        yield return new object[] { 333 };
    }

    /// <summary>
    /// Executa a temporada headless completa (CA1 — o relatório é gerado DE
    /// FATO pelo loop no encerramento, nunca chamado por esta suíte) com o
    /// <see cref="DebugInspector"/> assinado ao bus desde antes do início do
    /// loop (CA2 — mesmo padrão do <see cref="Stats.EstatisticaAggregator"/>,
    /// Tarefa 9.4) e devolve o loop + agregador + inspector para as
    /// asserções de composição.
    /// </summary>
    private static (SeasonLoopOrquestrador Loop, EstatisticaAggregator Agregador, DebugInspector Inspector)
        ExecutarTemporada(
            int seedMestre,
            TorneiosParticipantes torneios,
            IReadOnlyDictionary<ClubeParticipanteId, ClubeParticipante> clubesParticipantes,
            bool modoDebug)
    {
        var temporada = new Temporada((ulong)seedMestre);
        temporada.AvancarParaEmAndamento();

        var loop = CriarLoop();
        var seasonEngine = new RandomEngine(seedMestre);
        var calendario = loop.GerarCalendario(temporada, torneios, seasonEngine);

        // CA2: inspector (e agregador) assinados ao bus desde antes do início
        // do loop (Draft) — o loop reaproveita a acumulação, sem duplicá-la.
        var eventBus = new InProcessEventBus();
        var agregadorEstatisticas = new EstatisticaAggregator();
        agregadorEstatisticas.Subscribe(eventBus);
        var inspectorDebug = new DebugInspector();
        inspectorDebug.Subscribe(eventBus);

        loop.ExecutarTemporadaCompleta(
            temporada, calendario, torneios, clubesParticipantes, seasonEngine, eventBus,
            agregadorEstatisticas, inspectorDebug, modoDebug: modoDebug);

        Assert.Equal(SeasonState.Encerrada, temporada.Estado);

        return (loop, agregadorEstatisticas, inspectorDebug);
    }

    // ──────────────────────────────
    // CA1 + CA5-1: temporada com modoDebug = true — o loop gera o relatório
    // com decisões inspecionáveis não vazias para ao menos uma partida.
    // ──────────────────────────────

    [Theory]
    [MemberData(nameof(TresSeedsVariadas))]
    public void TemporadaHeadlessComModoDebug_LoopGeraRelatorioComDecisoesInspecionaveisNaoVazias(int seedMestre)
    {
        var (torneios, clubesParticipantes) = CriarFixtureTresTorneios();

        var (loop, agregador, inspector) = ExecutarTemporada(seedMestre, torneios, clubesParticipantes, modoDebug: true);

        // CA1: o relatório é gerado de fato pelo SeasonLoopOrquestrador ao
        // encerrar a temporada (esta suíte nunca chama RelatorioDebugTemporada
        // diretamente) — prova de consumidor real de produção, L17.
        Assert.NotNull(loop.RelatorioDebug);
        var relatorio = loop.RelatorioDebug!;
        Assert.NotEmpty(relatorio);

        // Uma entrada por MatchId distinto do log acumulado (RN-09 — o
        // relatório deriva exclusivamente do log, segmentado por MatchId,
        // L15/ADR-009), ordenada por MatchId.
        var matchIdsDistintos = agregador.EventosAcumulados.Select(e => e.MatchId).Distinct().Count();
        Assert.Equal(matchIdsDistintos, relatorio.Count);
        Assert.Equal(relatorio.Select(e => e.MatchId), relatorio.Select(e => e.MatchId).OrderBy(id => id));

        // CA5-1: ao menos uma partida com decisões inspecionáveis NÃO VAZIAS
        // (RF-28) — e toda entrada tem log formatado não vazio (RF-29).
        Assert.Contains(relatorio, e => e.Decisoes.Disponivel && e.Decisoes.Decisoes.Count > 0);
        Assert.All(relatorio, e => Assert.NotEmpty(e.LogFormatado));
    }

    // ──────────────────────────────
    // CA4 + CA5-2: temporada sem modoDebug (headless padrão da Sprint 8) —
    // relatório explicitamente "indisponível" em todas as partidas, sem
    // exceção nem falha silenciosa.
    // ──────────────────────────────

    [Theory]
    [MemberData(nameof(TresSeedsVariadas))]
    public void TemporadaHeadlessSemModoDebug_RelatorioIndisponivelEmTodasAsPartidas_SemExcecao(int seedMestre)
    {
        var (torneios, clubesParticipantes) = CriarFixtureTresTorneios();

        // "Sem exceção": a execução completa abaixo (do loop até o relatório
        // no encerramento) não lança nada — CA4.
        var (loop, agregador, inspector) = ExecutarTemporada(seedMestre, torneios, clubesParticipantes, modoDebug: false);

        Assert.NotNull(loop.RelatorioDebug);
        var relatorio = loop.RelatorioDebug!;
        Assert.NotEmpty(relatorio);

        // CA4: todas as partidas reportam explicitamente "indisponível",
        // reaproveitando DebugConsultaResultado.Indisponivel() (RF-28) —
        // mensagem canônica, nenhuma decisão, sem exceção nem falha
        // silenciosa.
        Assert.All(relatorio, e => Assert.False(e.Decisoes.Disponivel));
        Assert.All(relatorio, e =>
            Assert.Equal(DebugConsultaResultado.Indisponivel().Mensagem, e.Decisoes.Mensagem));
        Assert.All(relatorio, e => Assert.Empty(e.Decisoes.Decisoes));

        // O log formatado por partida continua sendo produzido mesmo sem
        // debug (RF-29 — a narrativa do evento é independente do modoDebug).
        Assert.All(relatorio, e => Assert.NotEmpty(e.LogFormatado));
    }

    // ──────────────────────────────
    // CA5-3: relatório de uma partida específica bate estruturalmente com uma
    // chamada direta e isolada a DebugInspector.ConsultarPorPartida /
    // EventLogFormatter.Formatar sobre o mesmo log — nenhuma lógica nova
    // duplicada, apenas composição.
    // ──────────────────────────────

    [Fact]
    public void RelatorioDePartidaEspecifica_BateEstruturalmenteComChamadaDiretaEIsolada()
    {
        var (torneios, clubesParticipantes) = CriarFixtureTresTorneios();

        var (loop, agregador, inspector) = ExecutarTemporada(111, torneios, clubesParticipantes, modoDebug: true);

        var relatorio = loop.RelatorioDebug!;
        Assert.NotEmpty(relatorio);

        // Partida de referência: primeira entrada do relatório (ordenado por MatchId).
        var partida = relatorio[0];

        // Via direta e isolada sobre a MESMA API pública do módulo Debug
        // (Sprint 6) e o mesmo log acumulado (Tarefa 9.4) — o que o relatório
        // faz é puramente composição dessas duas chamadas.
        var decisoesDiretas = inspector.ConsultarPorPartida(partida.MatchId);
        var eventosDaPartida = agregador.EventosAcumulados.Where(e => e.MatchId == partida.MatchId).ToList();
        var logDireto = EventLogFormatter.Formatar(eventosDaPartida);

        // Comparação estrutural: log formatado idêntico e decisões idênticas
        // campo a campo. Nota: DecisaoDebugInfo é record, mas sua propriedade
        // Candidatos é IReadOnlyList (comparada por REFERÊNCIA na igualdade de
        // records) — as duas vias criam listas distintas com o mesmo conteúdo,
        // então projetamos os candidatos para texto antes de comparar.
        Assert.Equal(logDireto, partida.LogFormatado);
        Assert.Equal(decisoesDiretas.Disponivel, partida.Decisoes.Disponivel);
        Assert.Equal(decisoesDiretas.Mensagem, partida.Decisoes.Mensagem);
        Assert.Equal(decisoesDiretas.Decisoes.Select(ProjetarDecisao), partida.Decisoes.Decisoes.Select(ProjetarDecisao));
    }

    /// <summary>
    /// Projeção estrutural de uma <see cref="DecisaoDebugInfo"/> para um tipo
    /// anônimo com igualdade por valor campo a campo — usada para comparar
    /// duas listas de decisões produzidas por vias distintas (relatório vs
    /// chamada direta) sem depender da igualdade por referência das listas
    /// internas de candidatos.
    /// </summary>
    private static object? ProjetarDecisao(DecisaoDebugInfo decisao) => new
    {
        decisao.MatchId,
        decisao.TimestampTick,
        decisao.TipoEvento,
        decisao.AutorId,
        Candidatos = string.Join("|", decisao.Candidatos.Select(c => $"{c.Acao}:{c.Score:F6}")),
        decisao.AcaoEscolhida,
        decisao.ScoreVencedor,
        decisao.FatoresDominantes,
        decisao.AtributoChave
    };

    // ──────────────────────────────
    // CA2: AppHost/CompositionRoot expõem um DebugInspector assinado ao
    // IEventBus desde o início da temporada (mesmo padrão do
    // EstatisticaAggregator, Tarefa 9.4).
    // ──────────────────────────────

    [Fact]
    public void AppHost_ExpoeInspectorDebugAssinadoAoBus_DesdeAntesDeQualquerLoop()
    {
        var appHost = CompositionRoot.Build(ValidPaths, seed: 42);

        Assert.NotNull(appHost.InspectorDebug);
        Assert.False(appHost.InspectorDebug.ModoDebugAtivo);

        // CA2: um evento com metadados de decisão publicado logo após o build
        // (sem nenhuma rodada executada — "desde o Draft") já torna o
        // inspector consultável, provando que a assinatura acontece na
        // construção, não partida a partida nem dentro do loop.
        ulong matchIdProva = 0x9_7_C_A2;

        var metadata = new Dictionary<string, object>
        {
            ["candidatos"] = new List<object>
            {
                new Dictionary<string, object> { ["acao"] = "Passe", ["score"] = 0.8 },
                new Dictionary<string, object> { ["acao"] = "Finalizar", ["score"] = 0.6 }
            },
            ["acao_escolhida"] = "Passe",
            ["score_vencedor"] = 0.8,
            ["fatores_dominantes"] = "Posse de Bola",
            ["atributo_chave"] = "PasseCurto"
        };

        var eventoProva = new EventoDePartida(
            timestampTick: 1000,
            tipo: TipoEvento.Passe,
            autorId: null,
            alvoId: null,
            clubeId: null,
            posX: 50,
            posY: 34,
            descricao: "Passe — prova de assinatura desde o início (CA2)",
            metadata: metadata,
            matchId: matchIdProva);

        appHost.EventBus.Publish(eventoProva);

        Assert.True(appHost.InspectorDebug.ModoDebugAtivo);

        var resultado = appHost.InspectorDebug.ConsultarPorPartida(matchIdProva);
        Assert.True(resultado.Disponivel);

        var decisao = Assert.Single(resultado.Decisoes);
        Assert.Equal(matchIdProva, decisao.MatchId);
        Assert.Equal("Passe", decisao.AcaoEscolhida);
        Assert.Equal(2, decisao.Candidatos.Count);
    }

    // ──────────────────────────────
    // Tarefa 9.8 (CA1): isolamento por MatchId no RelatorioDebugTemporada —
    // lição L15/ADR-009. Com múltiplas partidas na mesma temporada, tanto em
    // execução sequencial (loop completo) quanto concorrente (Task.WhenAll,
    // ADR-005 — padrão validado na Tarefa 6.7), o relatório nunca mistura
    // decisões/eventos de MatchIds diferentes na entrada de uma partida
    // específica. Não duplica a cobertura do DebugInspector isolado (Sprint
    // 6): aqui o foco é a COMPOSIÇÃO (RelatorioDebugTemporada sobre o log
    // acumulado pelo EstatisticaAggregator + DebugInspector de vida longa).
    // ──────────────────────────────

    /// <summary>
    /// Invariante de isolamento por <c>MatchId</c> (L15/ADR-009) aplicado a
    /// um relatório inteiro: cada entrada contém exclusivamente eventos e
    /// decisões da própria partida, e o conjunto de entradas particiona o log
    /// acumulado sem perda nem duplicação.
    /// </summary>
    private static void AssertRelatorioIsoladoPorMatchId(
        IReadOnlyList<RelatorioPartidaDebug> relatorio,
        EstatisticaAggregator agregador,
        DebugInspector inspector)
    {
        Assert.NotEmpty(relatorio);
        Assert.True(inspector.ModoDebugAtivo);

        // Guarda contra vacuidade: ao menos uma partida precisa ter decisões
        // inspecionáveis — sem isso, a asserção de isolamento de decisões
        // passaria por vacuidade (entradas todas "indisponíveis").
        Assert.Contains(relatorio, e => e.Decisoes.Disponivel && e.Decisoes.Decisoes.Count > 0);

        var eventosDaTemporada = agregador.EventosAcumulados;

        foreach (var partida in relatorio)
        {
            // (1) Log formatado da entrada X == formatação independente dos
            // eventos de MatchId == X no log acumulado — nenhum evento de
            // outra partida compôs a narrativa de X (RN-09, RF-29).
            var eventosDaPartida = eventosDaTemporada.Where(e => e.MatchId == partida.MatchId).ToList();
            Assert.NotEmpty(eventosDaPartida);
            Assert.Equal(EventLogFormatter.Formatar(eventosDaPartida), partida.LogFormatado);

            // (2) Nenhuma decisão de outra partida vazou para a entrada X —
            // toda decisão inspecionada carrega o MatchId da própria entrada
            // (RF-28, ADR-009).
            Assert.All(partida.Decisoes.Decisoes, d => Assert.Equal(partida.MatchId, d.MatchId));
        }

        // (3) Partição sem perda/duplicação: cada evento do log acumulado
        // pertence a exatamente uma entrada (a do seu MatchId).
        int eventosCobertosPeloRelatorio = relatorio.Sum(
            p => eventosDaTemporada.Count(e => e.MatchId == p.MatchId));
        Assert.Equal(eventosDaTemporada.Count, eventosCobertosPeloRelatorio);

        // MatchIds distintos e ordenados (determinismo do relatório).
        Assert.Equal(
            relatorio.Select(p => p.MatchId),
            relatorio.Select(p => p.MatchId).Distinct().OrderBy(id => id));
    }

    [Theory]
    [MemberData(nameof(TresSeedsVariadas))]
    public void TemporadaSequencial_LoopGeraRelatorioSemMisturarDecisoesNemEventosEntreMatchIds(int seedMestre)
    {
        var (torneios, clubesParticipantes) = CriarFixtureTresTorneios();

        // Sequencial: temporada completa via SeasonLoopOrquestrador (caminho
        // headless padrão da Sprint 8) com modoDebug = true — múltiplas
        // partidas sequenciais na mesma temporada, mesmos assinantes de vida
        // longa (EstatisticaAggregator + DebugInspector) no bus compartilhado.
        var (loop, agregador, inspector) = ExecutarTemporada(seedMestre, torneios, clubesParticipantes, modoDebug: true);

        AssertRelatorioIsoladoPorMatchId(loop.RelatorioDebug!, agregador, inspector);
    }

    [Theory]
    [MemberData(nameof(TresSeedsVariadas))]
    public void RodadaConcorrenteViaTaskWhenAll_RelatorioNaoMisturaDecisoesNemEventosEntreMatchIds(int seedMestre)
    {
        var (torneios, clubesParticipantes) = CriarFixtureTresTorneios();

        // Concorrente: UMA rodada executada via Task.WhenAll (ADR-005 — mesmo
        // mecanismo validado na Tarefa 6.7), com os assinantes de vida longa
        // já assinados ao bus compartilhado. O SeasonLoopOrquestrador sempre
        // executa rodadas sequenciais, então o caminho concorrente é
        // exercitado no nível de rodada (CompetitionOrquestrador com
        // paralelo: true) — o ponto exato onde eventos de múltiplas partidas
        // se intercalam de verdade — e o relatório é composto sobre o log
        // resultante (mesma API pública de produção: RelatorioDebugTemporada
        // nunca é chamado pelo loop aqui, apenas composto sobre o log).
        var temporada = new Temporada((ulong)seedMestre);
        temporada.AvancarParaEmAndamento();

        var loop = CriarLoop();
        var calendario = loop.GerarCalendario(temporada, torneios, new RandomEngine(seedMestre));

        var eventBus = new InProcessEventBus();
        var agregador = new EstatisticaAggregator();
        agregador.Subscribe(eventBus);
        var inspector = new DebugInspector();
        inspector.Subscribe(eventBus);

        var rodada = calendario.Brasileirao.Rodadas[0];
        CriarCompetitionOrquestrador().ExecutarRodadaEAtualizarClassificacao(
            rodada, calendario.ClassificacaoBrasileirao, clubesParticipantes,
            new RandomEngine(seedMestre), eventBus,
            paralelo: true, contextoId: "Brasileirao", modoDebug: true);

        AssertRelatorioIsoladoPorMatchId(
            RelatorioDebugTemporada.Gerar(agregador.EventosAcumulados, inspector),
            agregador,
            inspector);
    }
}
