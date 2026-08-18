using System.Threading;
using System.Threading.Tasks;
using FutSimulator.App;
using FutSimulator.CompetitionSystem;
using FutSimulator.Core;
using FutSimulator.Draft;
using FutSimulator.MatchEngine;
using FutSimulator.Persistence;
using FutSimulator.Season;
using FutSimulator.Stats;
using FutSimulator.World;
using Xunit;

namespace FutSimulator.Tests.App;

/// <summary>
/// Tarefa 8.12 — valida que <see cref="SeasonLoopOrquestrador.PodeSalvar"/> é
/// <c>false</c> durante a execução de uma rodada (via
/// <see cref="CompetitionOrquestrador"/>/<see cref="RodadaOrquestrador"/>,
/// inclusive sob execução concorrente de partidas, <c>Task.WhenAll</c>,
/// ADR-005) e volta a <c>true</c> imediatamente após, e que
/// <see cref="SeasonSaveService.Salvar"/> recusa explicitamente qualquer
/// tentativa de save enquanto <c>PodeSalvar</c> é falso — reforço de NFR-08 no
/// nível de orquestração do loop, além da validação já existente por
/// <see cref="Confronto"/> isolado (Tarefa 8.8).
/// </summary>
public class SeasonLoopSavePointTests
{
    // ──────────────────────────────
    // Helpers (mesmo padrão de SeasonLoopOrquestradorTests, Tarefa 8.4)
    // ──────────────────────────────

    private static Clube CriarClube(string id, string nome) => new(
        ClubeId.From(id), nome, "Brasil", "XXX", "#FFF",
        EstadioId.From($"estadio_{id}"), new List<string> { "Brasileirao" });

    private static Jogador CriarJogador(string id, string nome, Posicao posicao, ClubeId clubeOrigem) => new(
        JogadorId.From(id), nome, 25, "Brasil", posicao, new List<Posicao>(),
        new AtributosTecnicos(70, 65, 60, 55, 50, 75),
        new AtributosFisicos(70, 65, 60, 55),
        new AtributosMentais(70, 65, 60, 55),
        clubeOrigem);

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

    /// <summary>
    /// Fixture reduzida idêntica em espírito à de <c>SeasonLoopOrquestradorTests</c>
    /// (Tarefa 8.4) — 4 clubes por torneio, suficiente para exercitar
    /// <see cref="SeasonLoopOrquestrador.ExecutarTemporadaCompleta"/> de ponta a
    /// ponta com tempo de execução baixo.
    /// </summary>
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

    private static MatchSetupService CriarMatchSetupService() =>
        new(
            new PreMatchValidator(new EscalacaoValidator()),
            new IAEscalacaoGenerator(),
            new IATeamIdentityGenerator());

    /// <summary>
    /// Constrói o loop com um hook opcional (<paramref name="aoIniciarExecucaoDeRodada"/>)
    /// invocado imediatamente após <see cref="SeasonLoopOrquestrador.PodeSalvar"/>
    /// ser marcado como <c>false</c>, no início de cada execução de rodada —
    /// único ponto de extensão que permite sincronizar deterministicamente uma
    /// tentativa de save concorrente com o meio da execução da rodada, sem
    /// depender de timing/`Thread.Sleep`.
    /// </summary>
    private static SeasonLoopOrquestrador CriarLoop(Action? aoIniciarExecucaoDeRodada = null)
    {
        var matchEngine = new MatchEngineService();
        var matchSetupService = CriarMatchSetupService();
        var rodadaOrquestrador = new RodadaOrquestrador(matchEngine, matchSetupService);

        return new(
            new DraftOrchestrator(new DraftSorter(), new DraftChoiceHandler()),
            new EscalacaoValidator(),
            new IAEscalacaoGenerator(),
            new IATeamIdentityGenerator(),
            new CompetitionOrquestrador(rodadaOrquestrador),
            new MataMataOrquestrador(matchEngine),
            matchSetupService,
            aoIniciarExecucaoDeRodada);
    }

    // ──────────────────────────────
    // Testes
    // ──────────────────────────────

    [Fact]
    public void PodeSalvar_AntesDeQualquerExecucao_EhVerdadeiro()
    {
        var loop = CriarLoop();

        Assert.True(loop.PodeSalvar);
    }

    [Fact]
    public void PodeSalvar_DuranteExecucaoDeRodada_EhFalso_EVoltaAVerdadeiroAoTerminar()
    {
        var (torneios, clubesParticipantes) = CriarFixtureTresTorneios();
        var temporada = new Temporada(555);
        var seasonEngine = new RandomEngine(555);

        using var rodadaIniciada = new ManualResetEventSlim(false);
        using var podeContinuar = new ManualResetEventSlim(false);
        int chamadas = 0;

        var loop = CriarLoop(aoIniciarExecucaoDeRodada: () =>
        {
            // Sincroniza apenas na primeira rodada — as demais rodadas do
            // loop completo seguem sem bloqueio, para não travar o teste.
            if (Interlocked.Increment(ref chamadas) == 1)
            {
                rodadaIniciada.Set();
                podeContinuar.Wait();
            }
        });

        // A fixture já vem com elenco/escalação/TeamIdentity prontos (mesmo
        // padrão de SeasonLoopOrquestradorTests, Tarefa 8.4) — o Draft em si
        // não é exercitado por este teste, apenas a transição de estado
        // exigida por RN-10/GerarCalendario.
        var avancoResult = temporada.AvancarParaEmAndamento();
        Assert.True(avancoResult.IsSuccess);

        var calendario = loop.GerarCalendario(temporada, torneios, seasonEngine);

        Assert.True(loop.PodeSalvar);

        // Tarefa 9.4: agregador da temporada assinado ao bus desde antes do
        // início do loop (CA1) — o loop reaproveita a acumulação existente.
        var eventBus = new InProcessEventBus();
        var agregadorEstatisticas = new EstatisticaAggregator();
        agregadorEstatisticas.Subscribe(eventBus);

        var execucao = Task.Run(() => loop.ExecutarTemporadaCompleta(
            temporada, calendario, torneios, clubesParticipantes, seasonEngine, eventBus, agregadorEstatisticas,
            new FutSimulator.Debug.DebugInspector()));

        // Espera a rodada realmente começar (hook disparado logo após
        // PodeSalvar virar falso) antes de fazer qualquer asserção —
        // sincronização determinística, sem Thread.Sleep.
        Assert.True(rodadaIniciada.Wait(TimeSpan.FromSeconds(10)), "A rodada não iniciou a tempo.");

        Assert.False(loop.PodeSalvar);

        var exSave = Assert.Throws<InvalidOperationException>(() => SeasonSaveService.Salvar(
            temporada,
            clubesParticipantes.Values.ToList(),
            new List<Fase> { calendario.Brasileirao },
            new List<ClassificacaoFase> { calendario.ClassificacaoBrasileirao },
            new Dictionary<JogadorId, FutSimulator.Stats.EstatisticaJogador>(),
            new Dictionary<ClubeParticipanteId, FutSimulator.Stats.EstatisticaClube>(),
            Path.Combine(Path.GetTempPath(), $"save_durante_rodada_{Guid.NewGuid():N}.json"),
            eventosAcumulados: Array.Empty<FutSimulator.Persistence.EventoDePartidaSnapshot>(),
            records: null,
            podeSalvar: loop.PodeSalvar));

        Assert.Contains("rodada", exSave.Message, StringComparison.OrdinalIgnoreCase);

        podeContinuar.Set();
        execucao.Wait(TimeSpan.FromSeconds(30));

        Assert.True(loop.PodeSalvar);
        Assert.Equal(SeasonState.Encerrada, temporada.Estado);
    }

    [Fact]
    public void Salvar_ImediatamenteAposTerminoDaRodada_EhAceito()
    {
        var (torneios, clubesParticipantes) = CriarFixtureTresTorneios();
        var temporada = new Temporada(777);
        var avancoResult = temporada.AvancarParaEmAndamento();
        Assert.True(avancoResult.IsSuccess);

        var seasonEngine = new RandomEngine(777);
        var loop = CriarLoop();

        var calendario = loop.GerarCalendario(temporada, torneios, seasonEngine);

        // Tarefa 9.4: agregador da temporada assinado ao bus desde antes do
        // início do loop (CA1) — o loop reaproveita a acumulação existente.
        var eventBus = new InProcessEventBus();
        var agregadorEstatisticas = new EstatisticaAggregator();
        agregadorEstatisticas.Subscribe(eventBus);

        loop.ExecutarTemporadaCompleta(temporada, calendario, torneios, clubesParticipantes, seasonEngine, eventBus, agregadorEstatisticas, new FutSimulator.Debug.DebugInspector());

        Assert.True(loop.PodeSalvar);

        var caminho = Path.Combine(Path.GetTempPath(), $"save_apos_rodada_{Guid.NewGuid():N}.json");

        var exception = Record.Exception(() => SeasonSaveService.Salvar(
            temporada,
            clubesParticipantes.Values.ToList(),
            new List<Fase> { calendario.Brasileirao },
            new List<ClassificacaoFase> { calendario.ClassificacaoBrasileirao },
            new Dictionary<JogadorId, FutSimulator.Stats.EstatisticaJogador>(),
            new Dictionary<ClubeParticipanteId, FutSimulator.Stats.EstatisticaClube>(),
            caminho,
            eventosAcumulados: Array.Empty<FutSimulator.Persistence.EventoDePartidaSnapshot>(),
            records: null,
            podeSalvar: loop.PodeSalvar));

        Assert.Null(exception);
        Assert.True(File.Exists(caminho));

        File.Delete(caminho);
    }

    [Fact]
    public void Salvar_ComPodeSalvarFalsoExplicito_LancaExcecaoMesmoSemPartidaEmAndamento()
    {
        var (torneios, clubesParticipantes) = CriarFixtureTresTorneios();
        var temporada = new Temporada(999);
        var avancoResult = temporada.AvancarParaEmAndamento();
        Assert.True(avancoResult.IsSuccess);

        var seasonEngine = new RandomEngine(999);
        var loop = CriarLoop();
        var calendario = loop.GerarCalendario(temporada, torneios, seasonEngine);

        // Nenhum confronto em andamento (calendário recém-gerado, nada
        // executado ainda) — ainda assim, podeSalvar: false deve recusar.
        var ex = Assert.Throws<InvalidOperationException>(() => SeasonSaveService.Salvar(
            temporada,
            clubesParticipantes.Values.ToList(),
            new List<Fase> { calendario.Brasileirao },
            new List<ClassificacaoFase> { calendario.ClassificacaoBrasileirao },
            new Dictionary<JogadorId, FutSimulator.Stats.EstatisticaJogador>(),
            new Dictionary<ClubeParticipanteId, FutSimulator.Stats.EstatisticaClube>(),
            Path.Combine(Path.GetTempPath(), $"save_recusado_{Guid.NewGuid():N}.json"),
            eventosAcumulados: Array.Empty<FutSimulator.Persistence.EventoDePartidaSnapshot>(),
            records: null,
            podeSalvar: false));

        Assert.Contains("rodada", ex.Message, StringComparison.OrdinalIgnoreCase);
    }
}
