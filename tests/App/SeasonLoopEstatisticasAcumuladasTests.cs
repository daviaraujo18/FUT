using FutSimulator.App;
using FutSimulator.CompetitionSystem;
using FutSimulator.Core;
using FutSimulator.DataLoader;
using FutSimulator.Draft;
using FutSimulator.MatchEngine;
using FutSimulator.Season;
using FutSimulator.Stats;
using FutSimulator.World;
using Xunit;

namespace FutSimulator.Tests.App;

/// <summary>
/// Tarefa 9.4 — valida, em temporada headless completa (mesma fixture
/// reduzida de <c>SeasonLoopDeterminismoTests</c>, Tarefa 8.4: 12 clubes, 3
/// torneios de 4), que o <see cref="Stats.EstatisticaAggregator"/> da
/// temporada — 100% reaproveitado da Sprint 6, sem reimplementação de
/// agregação — fica assinado ao <see cref="IEventBus"/> desde o início da
/// temporada (Draft) e acumula o log completo de <c>EventoDePartida</c> de
/// todas as partidas de forma consultável ao final do loop:
///
/// (1) CA1: o agregador é exposto por <see cref="AppHost"/>/
///     <see cref="CompositionRoot"/> já assinado ao bus no build — um evento
///     publicado antes de qualquer execução do loop já entra no acumulador;
/// (2) CA2: nenhuma colisão de <c>MatchId</c> entre partidas de torneios
///     diferentes (Brasileirão/Copa do Brasil/Libertadores) na mesma
///     temporada — reforça a mitigação de Sprint 6 (<c>contextoId</c> em
///     <c>MatchSetupService.PrepararPartida</c>, L15/ADR-009);
/// (3) CA3: ao final da temporada headless completa, a contagem de
///     <c>MatchId</c> distintos no agregador bate com o total de confrontos
///     resolvidos (confrontos normais dos três torneios + partidas de
///     desempate de mata-mata); nenhum evento duplicado ou perdido — cada
///     partida publica exatamente um <see cref="TipoEvento.ApitoInicial"/> e
///     exatamente um <see cref="TipoEvento.ApitoFinal"/> no log acumulado.
/// </summary>
public class SeasonLoopEstatisticasAcumuladasTests
{
    private static readonly string FixturesDir =
        Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "Fixtures");

    private static WorldDataPaths ValidPaths => new(
        Path.Combine(FixturesDir, "clubes.json"),
        Path.Combine(FixturesDir, "jogadores.json"),
        Path.Combine(FixturesDir, "estadios.json"),
        Path.Combine(FixturesDir, "competition_configs.json"));

    // ──────────────────────────────
    // Fixture — mesmo padrão de SeasonRecordsIntegracaoTests (Tarefa 9.1) /
    // SeasonLoopDeterminismoTests (Tarefa 8.4).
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

    public static IEnumerable<object[]> TresSeedsVariadas()
    {
        yield return new object[] { 111 };
        yield return new object[] { 222 };
        yield return new object[] { 333 };
    }

    /// <summary>
    /// Executa a temporada headless completa com o agregador da temporada
    /// (Tarefa 9.4) assinado ao bus desde antes do início do loop (CA1) e
    /// devolve o calendário + o snapshot consultável do log acumulado.
    /// </summary>
    private static (SeasonCalendario Calendario, IReadOnlyList<EventoDePartida> Log) ExecutarTemporada(
        int seedMestre,
        TorneiosParticipantes torneios,
        IReadOnlyDictionary<ClubeParticipanteId, ClubeParticipante> clubesParticipantes)
    {
        var temporada = new Temporada((ulong)seedMestre);
        temporada.AvancarParaEmAndamento();

        var loop = CriarLoop();
        var seasonEngine = new RandomEngine(seedMestre);
        var calendario = loop.GerarCalendario(temporada, torneios, seasonEngine);

        // CA1: agregador assinado ao bus desde antes do início do loop
        // (Draft) — o loop reaproveita a acumulação, sem duplicá-la.
        var agregadorEstatisticas = new EstatisticaAggregator();
        var eventBus = new InProcessEventBus();
        agregadorEstatisticas.Subscribe(eventBus);

        loop.ExecutarTemporadaCompleta(temporada, calendario, torneios, clubesParticipantes, seasonEngine, eventBus, agregadorEstatisticas, new FutSimulator.Debug.DebugInspector());

        Assert.Equal(SeasonState.Encerrada, temporada.Estado);

        return (calendario, agregadorEstatisticas.EventosAcumulados);
    }

    // ──────────────────────────────
    // Tarefa 9.4 — CA2/CA3: log completo acumulado, sem colisão de MatchId,
    // sem eventos duplicados ou perdidos.
    // ──────────────────────────────

    [Theory]
    [MemberData(nameof(TresSeedsVariadas))]
    public void TemporadaHeadlessCompleta_AgregadorAcumulaTodasAsPartidas_SemDuplicarNemPerderEventos(int seedMestre)
    {
        var (torneios, clubesParticipantes) = CriarFixtureTresTorneios();

        var (calendario, log) = ExecutarTemporada(seedMestre, torneios, clubesParticipantes);

        Assert.NotEmpty(log);

        // Total de confrontos resolvidos: confrontos "normais" do calendário
        // (três torneios) + partidas de desempate de mata-mata (apenas o
        // classificado é persistido no calendário, mas a partida foi jogada e
        // publicou eventos).
        var confrontosNormais = calendario.Brasileirao.Rodadas.SelectMany(r => r.Confrontos)
            .Concat(calendario.FasesCopaDoBrasil.SelectMany(f => f.Rodadas).SelectMany(r => r.Confrontos))
            .Concat(calendario.LibertadoresGrupos.Rodadas.SelectMany(r => r.Confrontos))
            .Concat(calendario.FasesMataMataLibertadores.SelectMany(f => f.Rodadas).SelectMany(r => r.Confrontos))
            .ToList();

        var desempates = calendario.ObterTodosOsConfrontosMataMata()
            .Where(c => c.ClassificadoPorDesempate is not null)
            .ToList();

        int totalConfrontosResolvidos = confrontosNormais.Count + desempates.Count;

        // CA3 (contagem): MatchId distintos no agregador == confrontos
        // resolvidos. Se houvesse colisão de MatchId entre competições (CA2)
        // ou eventos perdidos, a contagem divergiria.
        var matchIdsDistintos = log.Select(e => e.MatchId).Distinct().ToList();
        Assert.Equal(totalConfrontosResolvidos, matchIdsDistintos.Count);

        // Sanidade da fixture: Brasileirão 4 clubes (6 rodadas x 2 confrontos
        // = 12), Copa do Brasil 4 clubes (Semifinal 2 + Final 1 = 3),
        // Libertadores grupo de 4 (6 rodadas x 2 = 12) + mata-mata (Final = 1)
        // — mínimo de 28 partidas normais, além dos desempates eventuais.
        Assert.True(totalConfrontosResolvidos >= 28, "Os três torneios contribuem com partidas além dos desempates.");

        // CA2/CA3 (sem duplicação/perda): a Match Engine finaliza cada partida
        // publicando exatamente um ApitoFinal — inclusive nas partidas de
        // desempate (prorrogação/pênaltis publicam outros tipos, mas o
        // encerramento é único, MatchController.FinalizarPartida). Cada
        // partida inicia com ao menos um ApitoInicial (um "Reinício após gol"
        // também usa o tipo ApitoInicial — por isso o mínimo, não exato).
        // Um evento duplicado (ex.: assinatura duplicada do acumulador) ou
        // perdido quebraria estas contagens por MatchId.
        foreach (var matchId in matchIdsDistintos)
        {
            var eventosDaPartida = log.Where(e => e.MatchId == matchId).ToList();

            Assert.True(eventosDaPartida.Any(e => e.Tipo == TipoEvento.ApitoInicial),
                $"Partida {matchId} sem ApitoInicial (evento perdido).");
            Assert.Equal(1, eventosDaPartida.Count(e => e.Tipo == TipoEvento.ApitoFinal));
        }
    }

    // ──────────────────────────────
    // Tarefa 9.4 — CA1: agregador exposto por AppHost/CompositionRoot já
    // assinado ao IEventBus desde o início da temporada (Draft).
    // ──────────────────────────────

    [Fact]
    public void AppHost_ExpoeAgregadorAssinadoAoBus_DesdeAntesDeQualquerLoop()
    {
        var appHost = CompositionRoot.Build(ValidPaths, seed: 42);

        Assert.NotNull(appHost.EstatisticaAggregator);
        Assert.Empty(appHost.EstatisticaAggregator.EventosAcumulados);

        // CA1: um evento publicado no bus logo após o build (sem nenhuma
        // rodada executada — "desde o Draft") já entra no acumulador exposto
        // pelo AppHost, provando que a assinatura acontece na construção, não
        // partida a partida nem dentro do loop.
        var eventoProva = new EventoDePartida(
            timestampTick: 0,
            tipo: TipoEvento.ApitoInicial,
            autorId: null,
            alvoId: null,
            clubeId: null,
            posX: 50,
            posY: 34,
            descricao: "Apito inicial — prova de assinatura desde o início (CA1)",
            metadata: null,
            matchId: 0x9_4_C_A1);

        appHost.EventBus.Publish(eventoProva);

        var log = appHost.EstatisticaAggregator.EventosAcumulados;
        var eventoAcumulado = Assert.Single(log);
        Assert.Equal(eventoProva.MatchId, eventoAcumulado.MatchId);
        Assert.Equal(eventoProva.Tipo, eventoAcumulado.Tipo);
    }
}
