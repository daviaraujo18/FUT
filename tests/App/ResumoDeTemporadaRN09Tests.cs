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
/// Tarefa 9.10 — validação de derivação exclusiva do log (RN-09, NFR-05)
/// ponta a ponta: prova, em escala de temporada completa headless, que toda a
/// cadeia de estatísticas da Sprint 9 é reconstruível de forma independente a
/// partir APENAS do log acumulado de <c>EventoDePartida</c> — sem acessar
/// nenhum outro estado (calendário, classificação, resultados) — chamando
/// diretamente as quatro APIs públicas já existentes:
/// <see cref="EstatisticaAggregator"/>,
/// <see cref="SeasonRankingJogadores"/>, <see cref="SeasonRecords"/> e
/// <see cref="EventLogFormatter"/> sobre o log capturado (mesma fixture
/// headless reduzida de <c>SeasonLoopDeterminismoTests</c>/<c>ResumoDeTemporadaTests</c>
/// — 12 clubes, 3 torneios de 4, seeds 111/222/333).
///
/// (1) CA1: ao final da temporada headless, a reconstrução independente
///     (via as quatro APIs) equivale estruturalmente às estatísticas já
///     produzidas pelo <see cref="ResumoDeTemporada"/> do loop — ranking de
///     jogadores (artilharia, assistências, cartões, minutos), artilheiro/
///     assistente/destaque, a parcela de <see cref="SeasonRecords"/> derivada
///     do log (artilheiro parcial) e o relatório de debug (log formatado por
///     <c>MatchId</c>);
/// (2) CA2: reordenar o log (inversão + embaralhamento determinístico via
///     <see cref="RandomEngine.Shuffle{T}"/>) e reprocessar não altera
///     nenhum resultado agregado — associatividade/comutatividade das
///     agregações já garantidas desde a Sprint 6, agora validadas em escala
///     de temporada;
/// (3) CA3: fixture reduzida, mesmo padrão de tempo de execução das suítes
///     de determinismo anteriores.
/// </summary>
/// <remarks>
/// <para>
/// <b>Limite honesto da reconstrução (não é violação de RN-09):</b> campos do
/// resumo que dependem do placar e da identidade mandante/visitante POR
/// PARTIDA não são reconstruíveis do log cru — o log atual não serializa
/// <c>EventoDePartida.ClubeId</c> nos eventos (só a partida de desempate por
/// pênaltis publica <c>FimPenaltis</c> com clube vencedor,
/// <c>KnockoutRulesHandler</c>; placar por lado só existe em metadata com
/// <c>modoDebug = true</c>). Por isso <c>MaiorGoleada*</c>/sequências de
/// <see cref="SeasonRecords"/>, a classificação final/campeões e o
/// aproveitamento de <see cref="EstatisticaClubeTemporada"/> ficam fora desta
/// equivalência — mesma limitação de integração já documentada nas Tarefas
/// 9.3/9.9 (reabrir a Match Engine para preencher <c>ClubeId</c> está fora de
/// escopo desta sprint). Os tipos de Stats continuam derivando exclusivamente
/// do log (RN-09); o placar entra como dado de entrada do
/// <see cref="MatchResult"/> no loop (nunca acesso a <c>MatchState</c>, RN-06).
/// </para>
/// <para>
/// <b>Achado registrado (não corrigido nesta tarefa):</b> o
/// <see cref="EventLogFormatter.Formatar"/> usa <c>OrderBy(TimestampTick)</c>
/// — ordenação ESTÁVEL — e eventos publicados no mesmo tick mantêm a ordem de
/// entrada no texto final; logo o texto do formatter NÃO é independente da
/// ordem de entrada quando há timestamps empatados (o XML doc do formatter
/// afirma "ordem de entrada irrelevante", o que é impreciso nesse caso).
/// Trata-se de texto de apresentação (NFR-05), não de agregação: as
/// agregações de RN-09 validadas no CA2 são todas independentes da ordem.
/// Registrado como candidato a débito técnico da Sprint 10 (corrigir o
/// formatter mudaria a saída de NFR-05 e está fora do escopo da T9.10).
/// </para>
/// </remarks>
public class ResumoDeTemporadaRN09Tests
{
    // ──────────────────────────────
    // Fixture — mesmo padrão de SeasonLoopDeterminismoTests (T8.4/8.6/9.5) e
    // ResumoDeTemporadaTests (T9.9).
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
    /// Executa a temporada headless completa (12 clubes, 3 torneios de 4) e
    /// devolve o loop + a temporada encerrada + o log bruto de
    /// <c>EventoDePartida</c> acumulado (Tarefa 9.4 — L15/ADR-009) — o ÚNICO
    /// insumo permitido para a reconstrução independente desta suíte.
    /// </summary>
    private static (SeasonLoopOrquestrador Loop, Temporada Temporada, SeasonCalendario Calendario, IReadOnlyList<EventoDePartida> Log) ExecutarTemporadaHeadless(
        int seedMestre,
        TorneiosParticipantes torneios,
        IReadOnlyDictionary<ClubeParticipanteId, ClubeParticipante> clubesParticipantes)
    {
        var temporada = new Temporada((ulong)seedMestre);
        temporada.AvancarParaEmAndamento();

        var loop = CriarLoop();
        var seasonEngine = new RandomEngine(seedMestre);
        var calendario = loop.GerarCalendario(temporada, torneios, seasonEngine);

        var agregadorEstatisticas = new EstatisticaAggregator();
        var eventBus = new InProcessEventBus();
        agregadorEstatisticas.Subscribe(eventBus);

        loop.ExecutarTemporadaCompleta(temporada, calendario, torneios, clubesParticipantes, seasonEngine, eventBus, agregadorEstatisticas, new DebugInspector());

        Assert.Equal(SeasonState.Encerrada, temporada.Estado);

        return (loop, temporada, calendario, agregadorEstatisticas.EventosAcumulados);
    }

    public static IEnumerable<object[]> TresSeedsVariadas()
    {
        yield return new object[] { 111 };
        yield return new object[] { 222 };
        yield return new object[] { 333 };
    }

    /// <summary>
    /// Projeção do estado público/semântico de <see cref="EstatisticaJogador"/>
    /// para comparação estrutural (L9 — mesma convenção das suítes 9.1/9.5).
    /// </summary>
    private static IReadOnlyList<(
        JogadorId JogadorId, int Gols, int Assistencias, int CartoesAmarelos, int CartoesVermelhos,
        int FaltasCometidas, int FaltasSofridas, int MinutosJogados)> ProjetarJogadores(
            IEnumerable<EstatisticaJogador> estatisticas) =>
        estatisticas
            .Select(e => (e.JogadorId, e.Gols, e.Assistencias, e.CartoesAmarelos, e.CartoesVermelhos,
                e.FaltasCometidas, e.FaltasSofridas, e.MinutosJogados))
            .OrderBy(t => t.JogadorId.Value)
            .ToList();

    /// <summary>
    /// Projeção do estado público de <see cref="EstatisticaClube"/> (bruta, do
    /// log) para comparação estrutural — inclui os ticks de posse, a parte
    /// mais sensível à ordem de chegada dos eventos (Bug 4, Sprint 6).
    /// </summary>
    private static IReadOnlyList<(
        ClubeParticipanteId ClubeId, int GolsPro, int GolsContra, int Finalizacoes, int Escanteios, int Faltas,
        long PosseTicksAcumulados, double PosseAproximadaPercentual)> ProjetarClubes(
            IEnumerable<EstatisticaClube> estatisticas) =>
        estatisticas
            .Select(c => (c.ClubeId, c.GolsPro, c.GolsContra, c.Finalizacoes, c.Escanteios, c.Faltas,
                c.PosseTicksAcumulados, c.PosseAproximadaPercentual))
            .OrderBy(t => t.ClubeId.Value)
            .ToList();

    // ──────────────────────────────
    // CA1: reconstrução independente a partir do log acumulado equivale
    // estruturalmente às estatísticas já produzidas pelo ResumoDeTemporada.
    // ──────────────────────────────

    [Theory]
    [MemberData(nameof(TresSeedsVariadas))]
    public void LogAcumulado_ReconstrucaoIndependente_EquivaleEstruturalmenteAoResumoDeTemporada(int seedMestre)
    {
        var (torneios, clubesParticipantes) = CriarFixtureTresTorneios();
        var (loop, temporada, _, log) = ExecutarTemporadaHeadless(seedMestre, torneios, clubesParticipantes);

        var resumo = loop.ObterResumoDeTemporada(temporada);

        // O teste só faz sentido se a temporada produziu conteúdo real.
        Assert.NotEmpty(log);

        // ── 1) SeasonRankingJogadores.Derivar(log) == resumo.RankingJogadores
        // (todas as cinco famílias, comparadas por projeção/sequência — L9).
        var rankingReconstruido = SeasonRankingJogadores.Derivar(log);
        Assert.NotEmpty(rankingReconstruido.Artilharia);
        Assert.Equal(resumo.RankingJogadores.Artilharia, rankingReconstruido.Artilharia);
        Assert.Equal(resumo.RankingJogadores.Assistencias, rankingReconstruido.Assistencias);
        Assert.Equal(resumo.RankingJogadores.CartoesAmarelos, rankingReconstruido.CartoesAmarelos);
        Assert.Equal(resumo.RankingJogadores.CartoesVermelhos, rankingReconstruido.CartoesVermelhos);
        Assert.Equal(resumo.RankingJogadores.MinutosJogados, rankingReconstruido.MinutosJogados);

        // ── 2) Artilheiro/Assistente/Destaque == top-1 dos rankings
        // reconstruídos (mesma regra de desempate por JogadorId — RN-30).
        Assert.NotNull(resumo.Artilheiro);
        Assert.NotNull(resumo.Assistente);
        Assert.NotNull(resumo.DestaqueDaTemporada);
        Assert.Equal(rankingReconstruido.Artilharia[0], resumo.Artilheiro);
        Assert.Equal(rankingReconstruido.Assistencias[0], resumo.Assistente);
        Assert.Equal(resumo.Artilheiro, resumo.DestaqueDaTemporada);

        // ── 3) EstatisticaAggregator.DerivarEstatisticasJogadores(log):
        // a linha estatística crua do topo da artilharia reconstruída é
        // exatamente o Artilheiro exposto pelo resumo (o Assert.Equal acima
        // já garantiu a igualdade entre os dois).
        var estatisticasJogadores = EstatisticaAggregator.DerivarEstatisticasJogadores(log);
        var artilheiroReconstruido = rankingReconstruido.Artilharia[0];
        Assert.Equal(estatisticasJogadores[artilheiroReconstruido.JogadorId], artilheiroReconstruido);

        // ── 4) SeasonRecords (parcela derivada do log — artilheiro parcial):
        // a acumulação incremental do loop (Tarefa 9.1, gols por jogador
        // alimentados por partida via EstatisticaAggregator) e a derivação
        // direta do log completo precisam concordar no total de gols do
        // artilheiro parcial. O ID é validado como pertencente aos líderes de
        // gols (não a um ID específico): o desempate interno de
        // SeasonRecords.MaiorValor depende da ordem do dicionário (L9), que
        // pode escolher qualquer líder entre empatados.
        int maxGols = estatisticasJogadores.Values.Max(e => e.Gols);
        Assert.Equal(maxGols, resumo.Records.ArtilheiroParcialGols);
        if (maxGols > 0)
        {
            Assert.NotNull(resumo.Records.ArtilheiroParcialId);
            Assert.Equal(maxGols, estatisticasJogadores[resumo.Records.ArtilheiroParcialId!.Value].Gols);
        }
        else
        {
            Assert.Null(resumo.Records.ArtilheiroParcialId);
        }

        // ── 5) EventLogFormatter.Formatar(log por MatchId) == relatório de
        // debug do resumo (Tarefa 9.7, NFR-05): o LogFormatado de cada entrada
        // é EXATAMENTE o log daquela partida formatado de forma independente.
        var relatorioReconstruido = log
            .GroupBy(e => e.MatchId)
            .OrderBy(g => g.Key)
            .ToDictionary(g => g.Key, g => EventLogFormatter.Formatar(g));

        Assert.Equal(relatorioReconstruido.Count, resumo.RelatorioDebug.Count);
        foreach (var relatorio in resumo.RelatorioDebug)
        {
            Assert.True(relatorioReconstruido.TryGetValue(relatorio.MatchId, out var logFormatadoEsperado),
                $"RelatorioDebug do resumo referencia MatchId {relatorio.MatchId} ausente no log capturado.");
            Assert.Equal(logFormatadoEsperado, relatorio.LogFormatado);
        }

        // ── 6) EstatisticaAggregator.DerivarEstatisticasClubes(log): os
        // campos derivados do log (gols pró/contra, finalizações, escanteios,
        // faltas, posse) das estatísticas coletivas do resumo (Tarefa 9.3)
        // batem com a derivação crua do log. A comparação é feita na projeção
        // NÃO enriquecida: o resumo adiciona Pontos/JogosDisputados/
        // AproveitamentoPercentual a partir da classificação do Brasileirão
        // (estado auxiliar fora do log — ver limite documentado no topo), e
        // PosseTicksAcumulados é estado interno bruto não exposto pelo
        // EstatisticaClubeTemporada — compara-se o percentual derivado.
        var clubesReconstruidos = EstatisticaAggregator.DerivarEstatisticasClubes(log)
            .Values
            .Select(c => (c.ClubeId, c.GolsPro, c.GolsContra, c.Finalizacoes, c.Escanteios, c.Faltas, c.PosseAproximadaPercentual))
            .OrderBy(t => t.ClubeId.Value)
            .ToList();
        var clubesDoResumo = resumo.EstatisticasClubes
            .Select(c => (c.ClubeId, c.GolsPro, c.GolsContra, c.Finalizacoes, c.Escanteios, c.Faltas, c.PosseMediaPercentual))
            .OrderBy(t => t.ClubeId.Value)
            .ToList();

        Assert.Equal(clubesReconstruidos, clubesDoResumo);
    }

    // ──────────────────────────────
    // CA2: reordenar o log (inversão + embaralhamento determinístico) e
    // reprocessar não altera nenhum resultado agregado — associatividade/
    // comutatividade das agregações validada em escala de temporada.
    // ──────────────────────────────

    [Theory]
    [MemberData(nameof(TresSeedsVariadas))]
    public void LogAcumulado_Reordenado_NaoAlteraOsResultadosAgregados(int seedMestre)
    {
        var (torneios, clubesParticipantes) = CriarFixtureTresTorneios();
        var (_, _, _, log) = ExecutarTemporadaHeadless(seedMestre, torneios, clubesParticipantes);

        // Duas reordenações determinísticas do MESMO log:
        // 1) inversão total — permutação garantidamente não-identidade;
        // 2) embaralhamento Fisher-Yates via RandomEngine (nunca System.Random),
        //    derivado deterministicamente do seed mestre (RN-30).
        var invertido = log.Reverse().ToList();

        var embaralhado = log.ToList();
        new RandomEngine(seedMestre + 5000).Shuffle(embaralhado);
        Assert.False(log.SequenceEqual(embaralhado),
            "O embaralhamento deveria alterar a ordem do log — caso contrário o teste não exercita nada.");

        // Baselines derivados do log na ordem original de publicação.
        var rankingOriginal = SeasonRankingJogadores.Derivar(log);
        var jogadoresOriginal = ProjetarJogadores(EstatisticaAggregator.DerivarEstatisticasJogadores(log).Values);
        var clubesOriginal = ProjetarClubes(EstatisticaAggregator.DerivarEstatisticasClubes(log).Values);

        // Nota (achado do CA2 — parte corrigida na fase de correção pós-Sprint 9,
        // família BF9-2): o EventLogFormatter.Formatar NÃO entra nesta validação
        // de independência de ordem. Ele ordena por OrderBy(TimestampTick) —
        // ordenação ESTÁVEL — e eventos publicados no mesmo tick mantêm a ordem
        // de entrada no texto final; reordenar o log altera, portanto, a ordem
        // de linhas com timestamps empatados. O CA2 exige estabilidade do
        // "resultado final AGREGADO" (as agregações abaixo, garantidas por
        // EstatisticaAggregator.EmOrdemCanonica — desempate determinístico por
        // chave derivada dos dados do evento, nunca pela posição de chegada),
        // não do texto de apresentação. O XML doc do formatter afirma "ordem de
        // entrada irrelevante", o que é impreciso para eventos simultâneos —
        // limitação registrada aqui e formalizada como débito Sprint 10 (BF9-2,
        // com o critério canônico definido no XML doc do EmOrdemCanonica).

        foreach (var reordenado in new[] { invertido, embaralhado })
        {
            // SeasonRankingJogadores.Derivar — ordenação determinística (RN-30).
            var rankingReordenado = SeasonRankingJogadores.Derivar(reordenado);
            Assert.Equal(rankingOriginal.Artilharia, rankingReordenado.Artilharia);
            Assert.Equal(rankingOriginal.Assistencias, rankingReordenado.Assistencias);
            Assert.Equal(rankingOriginal.CartoesAmarelos, rankingReordenado.CartoesAmarelos);
            Assert.Equal(rankingOriginal.CartoesVermelhos, rankingReordenado.CartoesVermelhos);
            Assert.Equal(rankingOriginal.MinutosJogados, rankingReordenado.MinutosJogados);

            // EstatisticaAggregator.DerivarEstatisticasJogadores — gols,
            // cartões, faltas e minutos são comutativos entre eventos.
            Assert.Equal(
                jogadoresOriginal,
                ProjetarJogadores(EstatisticaAggregator.DerivarEstatisticasJogadores(reordenado).Values));

            // EstatisticaAggregator.DerivarEstatisticasClubes — valida o
            // hardening por MatchId (Bug 2/4, Sprint 6) + a ordem canônica de
            // agregação (família BF9-2, fase de correção pós-Sprint 9): posse/
            // gols contra são calculados por partida com EmOrdemCanonica —
            // ordenação por TimestampTick com desempate determinístico pelos
            // dados do evento — portanto independentes da ordem de chegada
            // (inclusive com MatchIds intercalados, ADR-005/L15, e eventos de
            // mesmo tick, ativados pelo BF9-5).
            Assert.Equal(
                clubesOriginal,
                ProjetarClubes(EstatisticaAggregator.DerivarEstatisticasClubes(reordenado).Values));
        }
    }
}
