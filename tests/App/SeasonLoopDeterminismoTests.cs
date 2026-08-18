using FutSimulator.App;
using FutSimulator.CompetitionSystem;
using FutSimulator.Core;
using FutSimulator.Draft;
using FutSimulator.MatchEngine;
using FutSimulator.Season;
using FutSimulator.Stats;
using FutSimulator.World;
using Xunit;

namespace FutSimulator.Tests.App;

/// <summary>
/// Tarefa 8.4 (Sprint 8) — valida que a ordem de execução das rodadas do
/// loop de temporada completo (Brasileirão + Copa do Brasil + Libertadores,
/// via <see cref="SeasonLoopOrquestrador.ExecutarTemporadaCompleta"/>) é
/// determinística dado o mesmo seed mestre (RN-30), e que seeds diferentes
/// produzem ao menos uma divergência estrutural — mesmo padrão de suíte
/// dedicada de determinismo já usado em <c>CalendarioDeterminismoTests</c>
/// (Tarefa 7.6) e <c>MataMataDeterminismoTests</c> (Tarefa 7.12).
///
/// Tarefa 8.6 estende esta suíte (mesmo arquivo, conforme "a definir na
/// implementação" do critério de aceite) para comparar, além da classificação
/// e do volume de confrontos já cobertos pela Tarefa 8.4: (1) os três
/// campeões (Brasileirão, Copa do Brasil, Libertadores — RF-21/RF-22); (2) o
/// número total de eventos publicados no <see cref="IEventBus"/> agrupados
/// por <c>MatchId</c> (L15/ADR-009) — nunca comparação byte-a-byte do log
/// bruto de eventos, dado o volume de uma temporada inteira.
///
/// Tarefa 9.5 estende esta suíte (mesmo arquivo) para validar o determinismo
/// das estatísticas de temporada completa (RN-30, RN-09): ranking de
/// artilharia (<see cref="SeasonRankingJogadores"/>), <see cref="SeasonRecords"/>
/// (goleada/sequências/artilheiro — via <see cref="SeasonCalendario.Records"/>,
/// Tarefa 9.1) e estatísticas coletivas por clube
/// (<see cref="EstatisticaClubeTemporada"/>) — comparadas estruturalmente
/// entre duas execuções do mesmo seed mestre, com controle negativo de seeds
/// diferentes (mesma fixture reduzida e mesmo padrão da Tarefa 8.6).
/// </summary>
public class SeasonLoopDeterminismoTests
{
    // ──────────────────────────────
    // Fixture — mesmo padrão de SeasonLoopOrquestradorTests (Tarefa 8.4).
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

    /// <summary>
    /// Resultado estrutural comparável entre execuções — pontos e V/E/D do
    /// Brasileirão (por Id de clube), número total de rodadas resolvidas em
    /// cada torneio, os três campeões (RF-21/RF-22) e o número total de
    /// eventos de partida publicados no <see cref="IEventBus"/>, agrupados
    /// por <c>MatchId</c> (Tarefa 8.6 — L15/ADR-009: nunca assumir "log de
    /// partida única"; comparação estrutural por contagem, nunca
    /// byte-a-byte do log bruto).
    /// </summary>
    private static (
        IReadOnlyDictionary<ClubeParticipanteId, (int Pontos, int Vitorias, int Empates, int Derrotas)> Brasileirao,
        int TotalConfrontosBrasileirao,
        int TotalConfrontosCopa,
        int TotalConfrontosLibertadores,
        SeasonState EstadoFinal,
        ClubeParticipanteId CampeaoBrasileirao,
        ClubeParticipanteId? CampeaoCopaDoBrasil,
        ClubeParticipanteId? CampeaoLibertadores,
        IReadOnlyDictionary<ulong, int> EventosPorMatchId) ExecutarTemporada(
            int seedMestre, TorneiosParticipantes torneios, IReadOnlyDictionary<ClubeParticipanteId, ClubeParticipante> clubesParticipantes)
    {
        // L14 (governance/lessons.md): ClubeParticipanteId é gerado via
        // Guid.NewGuid() na construção do ClubeParticipante — para comparar
        // duas execuções da mesma temporada, os clubes (e seus Ids) devem ser
        // criados uma única vez e reutilizados entre as execuções, nunca
        // regerados a cada chamada.
        var temporada = new Temporada((ulong)seedMestre);
        var loop = CriarLoop();
        temporada.AvancarParaEmAndamento();

        var seasonEngine = new RandomEngine(seedMestre);
        var calendario = loop.GerarCalendario(temporada, torneios, seasonEngine);

        // L15/ADR-009: assinante de vida longa do EventBus (acumula eventos
        // de todas as partidas da temporada inteira) — segmenta por MatchId
        // antes de qualquer comparação, nunca assume "log de partida única".
        var eventosPorMatchId = new Dictionary<ulong, int>();
        var eventBus = new InProcessEventBus();
        eventBus.Subscribe<EventoDePartida>(evento =>
        {
            eventosPorMatchId[evento.MatchId] = eventosPorMatchId.GetValueOrDefault(evento.MatchId) + 1;
        });

        // Tarefa 9.4: agregador da temporada assinado ao MESMO bus desde
        // antes do início do loop (CA1) — o loop reaproveita a acumulação
        // existente (sem duplicar assinatura/acumulação).
        var agregadorEstatisticas = new EstatisticaAggregator();
        agregadorEstatisticas.Subscribe(eventBus);

        loop.ExecutarTemporadaCompleta(temporada, calendario, torneios, clubesParticipantes, seasonEngine, eventBus, agregadorEstatisticas, new FutSimulator.Debug.DebugInspector());

        var brasileirao = calendario.ClassificacaoBrasileirao.Classificacoes.ToDictionary(
            kv => kv.Key,
            kv => (kv.Value.Pontos, kv.Value.Vitorias, kv.Value.Empates, kv.Value.Derrotas));

        int totalCopa = calendario.FasesCopaDoBrasil.SelectMany(f => f.Rodadas).SelectMany(r => r.Confrontos).Count();
        int totalLibertadores = calendario.LibertadoresGrupos.Rodadas.SelectMany(r => r.Confrontos).Count()
            + calendario.FasesMataMataLibertadores.SelectMany(f => f.Rodadas).SelectMany(r => r.Confrontos).Count();

        var configBrasileirao = torneios.ConfigBrasileirao;
        var campeaoBrasileirao = SeasonLoopOrquestrador.ObterCampeaoBrasileirao(calendario, configBrasileirao);

        return (
            brasileirao,
            calendario.Brasileirao.Rodadas.SelectMany(r => r.Confrontos).Count(),
            totalCopa,
            totalLibertadores,
            temporada.Estado,
            campeaoBrasileirao,
            calendario.CampeaoCopaDoBrasil,
            calendario.CampeaoLibertadores,
            eventosPorMatchId);
    }

    public static IEnumerable<object[]> TresSeedsVariadas()
    {
        yield return new object[] { 111 };
        yield return new object[] { 222 };
        yield return new object[] { 333 };
    }

    [Theory]
    [MemberData(nameof(TresSeedsVariadas))]
    public void ExecutarTemporadaCompleta_MesmoSeedMestre_ProduzMesmaClassificacaoEMesmoVolumeDeConfrontos(int seedMestre)
    {
        var (torneios, clubesParticipantes) = CriarFixtureTresTorneios();

        var execucao1 = ExecutarTemporada(seedMestre, torneios, clubesParticipantes);
        var execucao2 = ExecutarTemporada(seedMestre, torneios, clubesParticipantes);

        Assert.Equal(SeasonState.Encerrada, execucao1.EstadoFinal);
        Assert.Equal(SeasonState.Encerrada, execucao2.EstadoFinal);

        Assert.Equal(execucao1.TotalConfrontosBrasileirao, execucao2.TotalConfrontosBrasileirao);
        Assert.Equal(execucao1.TotalConfrontosCopa, execucao2.TotalConfrontosCopa);
        Assert.Equal(execucao1.TotalConfrontosLibertadores, execucao2.TotalConfrontosLibertadores);

        Assert.Equal(execucao1.Brasileirao.Count, execucao2.Brasileirao.Count);
        foreach (var (clubeId, classificacao1) in execucao1.Brasileirao)
        {
            var classificacao2 = execucao2.Brasileirao[clubeId];
            Assert.Equal(classificacao1, classificacao2);
        }
    }

    [Fact]
    public void ExecutarTemporadaCompleta_SeedsDiferentes_ProduzemAlgumaDivergenciaEstrutural()
    {
        var (torneios, clubesParticipantes) = CriarFixtureTresTorneios();
        var resultados = new[] { 111, 222, 333 }
            .Select(seed => ExecutarTemporada(seed, torneios, clubesParticipantes))
            .ToList();

        // Controle negativo: nem todas as classificações do Brasileirão são
        // idênticas entre seeds diferentes — prova que o teste de fato
        // exercita conteúdo distinto, não apenas ordem de execução fixa.
        bool algumaClassificacaoDiferente = resultados
            .Skip(1)
            .Any(r => !r.Brasileirao.OrderBy(kv => kv.Key.Value)
                .Select(kv => kv.Value)
                .SequenceEqual(resultados[0].Brasileirao.OrderBy(kv => kv.Key.Value).Select(kv => kv.Value)));

        Assert.True(algumaClassificacaoDiferente);
    }

    // ──────────────────────────────
    // Tarefa 8.6 — comparação estrutural completa (campeões + eventos por
    // MatchId), estendendo os cenários acima (classificação/volume de
    // confrontos, já cobertos pela Tarefa 8.4).
    // ──────────────────────────────

    [Theory]
    [MemberData(nameof(TresSeedsVariadas))]
    public void ExecutarTemporadaCompleta_MesmoSeedMestre_ProduzMesmosCampeoesNosTresTorneios(int seedMestre)
    {
        var (torneios, clubesParticipantes) = CriarFixtureTresTorneios();

        var execucao1 = ExecutarTemporada(seedMestre, torneios, clubesParticipantes);
        var execucao2 = ExecutarTemporada(seedMestre, torneios, clubesParticipantes);

        Assert.Equal(execucao1.CampeaoBrasileirao, execucao2.CampeaoBrasileirao);

        Assert.NotNull(execucao1.CampeaoCopaDoBrasil);
        Assert.NotNull(execucao2.CampeaoCopaDoBrasil);
        Assert.Equal(execucao1.CampeaoCopaDoBrasil, execucao2.CampeaoCopaDoBrasil);

        Assert.NotNull(execucao1.CampeaoLibertadores);
        Assert.NotNull(execucao2.CampeaoLibertadores);
        Assert.Equal(execucao1.CampeaoLibertadores, execucao2.CampeaoLibertadores);
    }

    [Theory]
    [MemberData(nameof(TresSeedsVariadas))]
    public void ExecutarTemporadaCompleta_MesmoSeedMestre_ProduzMesmoNumeroDeEventosPorMatchId(int seedMestre)
    {
        var (torneios, clubesParticipantes) = CriarFixtureTresTorneios();

        var execucao1 = ExecutarTemporada(seedMestre, torneios, clubesParticipantes);
        var execucao2 = ExecutarTemporada(seedMestre, torneios, clubesParticipantes);

        // L15/ADR-009: comparação estrutural por MatchId — nunca byte-a-byte
        // do log bruto (volume alto demais para uma temporada inteira). Como
        // os MatchIds são derivados do MatchSeed (estável, independente da
        // ordem de execução — L2), o mesmo seed mestre deve produzir o mesmo
        // conjunto de MatchIds com o mesmo número de eventos cada.
        Assert.NotEmpty(execucao1.EventosPorMatchId);
        Assert.Equal(execucao1.EventosPorMatchId.Count, execucao2.EventosPorMatchId.Count);

        var matchIdsOrdenados1 = execucao1.EventosPorMatchId.OrderBy(kv => kv.Key).ToList();
        var matchIdsOrdenados2 = execucao2.EventosPorMatchId.OrderBy(kv => kv.Key).ToList();

        Assert.Equal(
            matchIdsOrdenados1.Select(kv => (kv.Key, kv.Value)),
            matchIdsOrdenados2.Select(kv => (kv.Key, kv.Value)));
    }

    [Fact]
    public void ExecutarTemporadaCompleta_SeedsDiferentes_ProduzemAoMenosUmCampeaoDiferente()
    {
        var (torneios, clubesParticipantes) = CriarFixtureTresTorneios();
        var resultados = new[] { 111, 222, 333 }
            .Select(seed => ExecutarTemporada(seed, torneios, clubesParticipantes))
            .ToList();

        // Controle negativo (Tarefa 8.6): nem todos os campeões (nos três
        // torneios) são idênticos entre seeds diferentes.
        bool algumCampeaoDiferente = resultados
            .Skip(1)
            .Any(r =>
                r.CampeaoBrasileirao != resultados[0].CampeaoBrasileirao ||
                r.CampeaoCopaDoBrasil != resultados[0].CampeaoCopaDoBrasil ||
                r.CampeaoLibertadores != resultados[0].CampeaoLibertadores);

        Assert.True(algumCampeaoDiferente);
    }

    // ──────────────────────────────
    // Tarefa 9.5 — determinismo das estatísticas de temporada: ranking de
    // artilharia, SeasonRecords (goleada/sequências/artilheiro) e
    // estatísticas coletivas por clube são idênticos entre duas execuções da
    // mesma temporada dado o mesmo seed mestre (RN-30, RN-09), com controle
    // negativo de seeds diferentes. Mesma fixture reduzida e mesmo padrão da
    // Tarefa 8.6 (L14: clubes criados uma única vez e reutilizados entre
    // execuções — nunca regerados a cada chamada).
    // ──────────────────────────────

    /// <summary>
    /// Projeção do estado público e semântico de <see cref="SeasonRecords"/>
    /// para comparação estrutural — mesmo padrão de
    /// <c>SeasonRecordsIntegracaoTests</c> (Tarefa 9.1). Não se compara
    /// <see cref="SeasonRecords"/> diretamente: por ser um <c>record struct</c>
    /// com dicionários privados (<c>ImmutableDictionary</c>), a igualdade
    /// gerada compara esses dicionários por referência (L9).
    /// </summary>
    private static (
        int MaiorGoleadaDiferenca,
        ClubeParticipanteId? MaiorGoleadaVencedorId,
        ClubeParticipanteId? MaiorGoleadaPerdedorId,
        int MaiorGoleadaGolsVencedor,
        int MaiorGoleadaGolsPerdedor,
        ClubeParticipanteId? MaiorSequenciaVitoriasClubeId,
        int MaiorSequenciaVitorias,
        ClubeParticipanteId? MaiorSequenciaInvencibilidadeClubeId,
        int MaiorSequenciaInvencibilidade,
        JogadorId? ArtilheiroParcialId,
        int ArtilheiroParcialGols) ProjetarRecords(SeasonRecords records) => (
            records.MaiorGoleadaDiferenca,
            records.MaiorGoleadaVencedorId,
            records.MaiorGoleadaPerdedorId,
            records.MaiorGoleadaGolsVencedor,
            records.MaiorGoleadaGolsPerdedor,
            records.MaiorSequenciaVitoriasClubeId,
            records.MaiorSequenciaVitorias,
            records.MaiorSequenciaInvencibilidadeClubeId,
            records.MaiorSequenciaInvencibilidade,
            records.ArtilheiroParcialId,
            records.ArtilheiroParcialGols);

    /// <summary>
    /// Executa a temporada headless completa e devolve, além do estado final,
    /// as três famílias de estatísticas de temporada comparáveis
    /// estruturalmente (RN-30): o ranking de artilharia
    /// (<see cref="SeasonRankingJogadores"/>), os <see cref="SeasonRecords"/>
    /// acumulados pelo loop (<see cref="SeasonCalendario.Records"/>, Tarefa
    /// 9.1) e as estatísticas coletivas por clube
    /// (<see cref="EstatisticaClubeTemporada"/>, Tarefa 9.3, com
    /// aproveitamento enriquecido pela classificação real do Brasileirão) —
    /// todas derivadas exclusivamente do log agregado de <c>EventoDePartida</c>
    /// (RN-09) exposto por <see cref="EstatisticaAggregator.EventosAcumulados"/>
    /// (Tarefa 9.4), nunca de estado auxiliar.
    /// </summary>
    private static (
        SeasonState EstadoFinal,
        SeasonRankingJogadores Ranking,
        SeasonRecords Records,
        IReadOnlyDictionary<ClubeParticipanteId, EstatisticaClubeTemporada> Clubes) ExecutarTemporadaEstatisticas(
            int seedMestre, TorneiosParticipantes torneios, IReadOnlyDictionary<ClubeParticipanteId, ClubeParticipante> clubesParticipantes)
    {
        var temporada = new Temporada((ulong)seedMestre);
        var loop = CriarLoop();
        temporada.AvancarParaEmAndamento();

        var seasonEngine = new RandomEngine(seedMestre);
        var calendario = loop.GerarCalendario(temporada, torneios, seasonEngine);

        // Tarefa 9.4: agregador da temporada assinado ao MESMO bus desde
        // antes do início do loop — o log observável é o snapshot read-only
        // exposto pelo agregador (L15/ADR-009).
        var agregadorEstatisticas = new EstatisticaAggregator();
        var eventBus = new InProcessEventBus();
        agregadorEstatisticas.Subscribe(eventBus);

        loop.ExecutarTemporadaCompleta(temporada, calendario, torneios, clubesParticipantes, seasonEngine, eventBus, agregadorEstatisticas, new FutSimulator.Debug.DebugInspector());

        var log = agregadorEstatisticas.EventosAcumulados;
        var ranking = SeasonRankingJogadores.Derivar(log);
        var clubes = EstatisticaClubeTemporada.Derivar(log, calendario.ClassificacaoBrasileirao.Classificacoes);

        return (temporada.Estado, ranking, calendario.Records, clubes);
    }

    [Theory]
    [MemberData(nameof(TresSeedsVariadas))]
    public void ExecutarTemporadaCompleta_MesmoSeedMestre_ProduzMesmasEstatisticasDeTemporada(int seedMestre)
    {
        var (torneios, clubesParticipantes) = CriarFixtureTresTorneios();

        var execucao1 = ExecutarTemporadaEstatisticas(seedMestre, torneios, clubesParticipantes);
        var execucao2 = ExecutarTemporadaEstatisticas(seedMestre, torneios, clubesParticipantes);

        Assert.Equal(SeasonState.Encerrada, execucao1.EstadoFinal);
        Assert.Equal(SeasonState.Encerrada, execucao2.EstadoFinal);

        // As estatísticas exercitam conteúdo real (não é "apenas não nulo"):
        // a temporada headless encerrou com partidas de verdade.
        Assert.NotEmpty(execucao1.Ranking.Artilharia);
        Assert.NotEmpty(execucao1.Clubes);
        Assert.True(
            execucao1.Records.MaiorGoleadaDiferenca > 0
            || execucao1.Records.MaiorSequenciaVitorias > 0
            || execucao1.Records.MaiorSequenciaInvencibilidade > 0
            || execucao1.Records.ArtilheiroParcialGols > 0,
            "Os records deveriam refletir partidas encerradas reais (estado não vazio).");

        // Comparação estrutural (L9): projeção do estado público/semântico —
        // nunca igualdade de record struct com coleções privadas (comparadas
        // por referência) nem ordem de dicionário (não garantida, RN-30).
        Assert.Equal(execucao1.Ranking.Artilharia, execucao2.Ranking.Artilharia);
        Assert.Equal(ProjetarRecords(execucao1.Records), ProjetarRecords(execucao2.Records));
        Assert.Equal(
            execucao1.Clubes.OrderBy(kv => kv.Key.Value).Select(kv => (kv.Key, kv.Value)),
            execucao2.Clubes.OrderBy(kv => kv.Key.Value).Select(kv => (kv.Key, kv.Value)));
    }

    [Fact]
    public void ExecutarTemporadaCompleta_SeedsDiferentes_ProduzemDivergenciaEstruturalNasEstatisticasDeTemporada()
    {
        var (torneios, clubesParticipantes) = CriarFixtureTresTorneios();

        var resultados = new[] { 111, 222, 333 }
            .Select(seed => ExecutarTemporadaEstatisticas(seed, torneios, clubesParticipantes))
            .ToList();

        var baseRanking = resultados[0].Ranking.Artilharia;
        var baseRecords = ProjetarRecords(resultados[0].Records);
        var baseClubes = resultados[0].Clubes.OrderBy(kv => kv.Key.Value).Select(kv => (kv.Key, kv.Value)).ToList();

        // Controle negativo (mesmo padrão da Tarefa 8.6): nem todos os
        // resultados são idênticos entre seeds diferentes — ao menos uma das
        // três famílias (ranking de artilharia, records, estatísticas
        // coletivas por clube) diverge. Prova que a comparação do teste
        // acima exerce conteúdo distinto, não apenas a mesma estrutura
        // vazia/constante.
        bool algumaDivergencia = resultados
            .Skip(1)
            .Any(r =>
                !r.Ranking.Artilharia.SequenceEqual(baseRanking)
                || !ProjetarRecords(r.Records).Equals(baseRecords)
                || !r.Clubes.OrderBy(kv => kv.Key.Value).Select(kv => (kv.Key, kv.Value)).SequenceEqual(baseClubes));

        Assert.True(algumaDivergencia, "Seeds diferentes deveriam produzir ao menos uma divergência estrutural nas estatísticas de temporada.");
    }
}
