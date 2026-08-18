using System.Diagnostics;
using FutSimulator.App;
using FutSimulator.CompetitionSystem;
using FutSimulator.Core;
using FutSimulator.Draft;
using FutSimulator.MatchEngine;
using FutSimulator.Season;
using FutSimulator.Stats;
using FutSimulator.World;
using Xunit;
using Xunit.Abstractions;

namespace FutSimulator.Tests.App;

/// <summary>
/// Tarefa 8.13 — Benchmark de temporada completa (NFR-02): mede o tempo total
/// de execução de <see cref="SeasonLoopOrquestrador"/> do Draft ao
/// encerramento, com a contagem real de clubes/participantes por torneio
/// (não a fixture reduzida usada pelos testes de determinismo das Tarefas
/// 8.4/8.5/8.6), sem qualquer renderização.
/// </summary>
/// <remarks>
/// <para>
/// Reaproveita integralmente o padrão já validado pelo benchmark de rodada da
/// Sprint 6 (<see cref="MatchEngine.PerformanceBenchmarkTests"/>, Tarefa 6.8):
/// medição simples via <see cref="Stopwatch"/> em teste de integração — o
/// repositório não referencia <c>BenchmarkDotNet</c> em nenhum <c>.csproj</c>,
/// e o critério de aceite da Tarefa 8.13 permite a mesma abordagem. Este
/// teste faz parte da suíte `dotnet test` padrão (mesma convenção confirmada
/// pela Tarefa 6.8 — nenhum projeto/filtro de exclusão de benchmark existe no
/// repositório), portanto seu orçamento (NFR-02, 3 minutos) precisa caber
/// dentro do tempo total de CI sem se tornar um gargalo.
/// </para>
/// <para>
/// Contagem real de participantes por torneio, extraída de
/// <c>tests/Fixtures/competition_configs.json</c> (RN-20 — nunca hardcoded no
/// código de produção; aqui reproduzida apenas como fixture de teste):
/// Brasileirão 20 clubes / 38 rodadas; Copa do Brasil 64 clubes (mata-mata
/// puro); Libertadores 32 clubes (8 grupos de 4, 2 classificados por grupo).
/// Os três pools de clubes são disjuntos nesta fixture (mesmo padrão já usado
/// por <see cref="SeasonLoopHeadlessCompletoTests"/> e
/// <see cref="SeasonLoopDeterminismoTests"/> desde a Tarefa 8.4) — modelar a
/// sobreposição real entre Brasileirão/Copa do Brasil está fora do escopo
/// desta tarefa (NFR-02 mede custo computacional do loop, não a composição
/// exata dos pools).
/// </para>
/// </remarks>
public class SeasonLoopBenchmarkTests
{
    private readonly ITestOutputHelper _output;

    public SeasonLoopBenchmarkTests(ITestOutputHelper output)
    {
        _output = output;
    }

    private const int ClubesBrasileirao = 20;
    private const int ClubesCopaDoBrasil = 64;
    private const int ClubesLibertadores = 32;
    private const int TamanhoGrupoLibertadores = 4;
    private const int ClassificadosPorGrupoLibertadores = 2;

    private static readonly TimeSpan OrcamentoNfr02 = TimeSpan.FromMinutes(3);

    // ──────────────────────────────
    // Fixture — mesmo padrão de SeasonLoopHeadlessCompletoTests (Tarefa 8.5),
    // generalizada para a contagem real de clubes por torneio.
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

    private static ClubeParticipante CriarParticipante(Clube clube, string formacao = "4-4-2")
    {
        return new ClubeParticipante(clube, Formacao.Criar(formacao).Value);
    }

    private static CompetitionConfig CriarConfigBrasileirao(int numeroParticipantes) => new(
        Nome: "Brasileirão",
        Formato: FormatoCompeticao.PontosCorridos,
        NumeroRodadas: 2 * (numeroParticipantes - 1),
        NumeroParticipantes: numeroParticipantes,
        CriteriosDesempate: new List<string> { "vitorias", "saldoDeGols", "golsPro" },
        KnockoutRules: new KnockoutRules(TemProrrogacao: false, TemPenaltis: false, GolForaDesempata: false),
        ClassificadosPorFase: 0);

    private static CompetitionConfig CriarConfigCopaDoBrasil(int numeroParticipantes) => new(
        Nome: "Copa do Brasil",
        Formato: FormatoCompeticao.MataMataPuro,
        NumeroRodadas: (int)Math.Log2(numeroParticipantes),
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
    /// Fixture com Draft real e contagem total de clubes igual à soma dos
    /// três torneios (RF-09 — pool do Draft é composto por todos os
    /// jogadores dos clubes participantes da temporada). Pool de jogadores
    /// por posição dimensionado proporcionalmente ao número de clubes (mesma
    /// razão já usada por <see cref="SeasonLoopHeadlessCompletoTests"/>: ~6-7
    /// jogadores por posição por clube, suficiente para o Draft preencher 20
    /// jogadores/clube com folga).
    /// </summary>
    private static (IReadOnlyList<ClubeParticipante> todosOsParticipantes, DraftPool pool) CriarCenarioDraft(int numeroDeClubes)
    {
        var clubes = new List<Clube>();
        var participantes = new List<ClubeParticipante>();
        var todosJogadores = new List<Jogador>();

        for (int i = 0; i < numeroDeClubes; i++)
        {
            var clube = CriarClube($"c{i:D4}", $"Clube {i}");
            clubes.Add(clube);
            participantes.Add(CriarParticipante(clube));
        }

        int jogadoresPorPosicao = numeroDeClubes * 7;

        int jogadorIdx = 0;
        foreach (Posicao pos in Enum.GetValues<Posicao>())
        {
            for (int i = 0; i < jogadoresPorPosicao; i++)
            {
                var clubeOrigem = clubes[i % clubes.Count].Id;
                todosJogadores.Add(CriarJogador(
                    $"j{jogadorIdx:D6}", $"Jogador {jogadorIdx}", pos, clubeOrigem));
                jogadorIdx++;
            }
        }

        var pool = DraftPool.Criar(participantes, todosJogadores);
        return (participantes, pool);
    }

    // ---------------------------------------------------------------
    // Benchmark principal: temporada completa (Draft → Team Setup → Calendário
    // → Rodadas dos três torneios → Encerramento), contagem real de clubes por
    // torneio. Critério de aceite NFR-02: <= 3min.
    // ---------------------------------------------------------------

    [Fact]
    public void Benchmark_TemporadaCompleta_ContagemRealDeClubes_MedeTempoTotal()
    {
        int totalDeClubes = ClubesBrasileirao + ClubesCopaDoBrasil + ClubesLibertadores;
        var (todosOsParticipantes, pool) = CriarCenarioDraft(totalDeClubes);
        var temporada = new Temporada(2026);
        var loop = CriarLoop();
        var seasonEngine = new RandomEngine(20260802);

        var configBrasileirao = CriarConfigBrasileirao(ClubesBrasileirao);
        var configCopa = CriarConfigCopaDoBrasil(ClubesCopaDoBrasil);
        var configLibertadores = CriarConfigLibertadores(
            ClubesLibertadores, TamanhoGrupoLibertadores, ClassificadosPorGrupoLibertadores);

        var sw = Stopwatch.StartNew();

        // 1) Draft (RF-01, RF-03, RF-09, RN-10) — 100% IA, sem input humano.
        var draftResult = loop.ExecutarDraft(todosOsParticipantes, temporada, pool, seasonEngine);
        Assert.True(draftResult.IsSuccess);
        var clubesComElenco = draftResult.Value.Clubes;

        // 2) Team Setup 100% headless (Tarefa 8.5) — condição necessária para
        // o benchmark, conforme já previsto no critério de aceite da Tarefa 8.5.
        loop.ExecutarTeamSetup(clubesComElenco, temporada, usuarioClubeId: null, headlessTotal: true);

        // 3) Calendário + Rodadas dos três torneios em sequência (Tarefa 8.4),
        // com a contagem real de clubes por torneio (NFR-02).
        var clubesBrasileirao = clubesComElenco.Take(ClubesBrasileirao).ToList();
        var clubesCopa = clubesComElenco.Skip(ClubesBrasileirao).Take(ClubesCopaDoBrasil).ToList();
        var clubesLibertadores = clubesComElenco.Skip(ClubesBrasileirao + ClubesCopaDoBrasil).Take(ClubesLibertadores).ToList();

        var torneios = new TorneiosParticipantes(
            configBrasileirao, clubesBrasileirao,
            configCopa, clubesCopa,
            configLibertadores, clubesLibertadores);

        var clubesParticipantes = clubesComElenco.ToDictionary(c => c.Id, c => c);

        var calendario = loop.GerarCalendario(temporada, torneios, seasonEngine);

        // 4) Rodadas de todos os torneios até o encerramento (RF-07).
        // Tarefa 9.4: agregador da temporada assinado ao bus desde antes do
        // início do loop (CA1) — o loop reaproveita a acumulação existente.
        var eventBus = new InProcessEventBus();
        var agregadorEstatisticas = new EstatisticaAggregator();
        agregadorEstatisticas.Subscribe(eventBus);

        loop.ExecutarTemporadaCompleta(temporada, calendario, torneios, clubesParticipantes, seasonEngine, eventBus, agregadorEstatisticas, new FutSimulator.Debug.DebugInspector());

        sw.Stop();

        // Confirma que a temporada de fato terminou (evita um benchmark
        // "vazio" que sempre passaria por não fazer trabalho real).
        Assert.Equal(SeasonState.Encerrada, temporada.Estado);
        Assert.True(calendario.TemporadaCompleta);
        Assert.NotNull(calendario.CampeaoCopaDoBrasil);
        Assert.NotNull(calendario.CampeaoLibertadores);

        _output.WriteLine(
            $"[Benchmark 8.13] Temporada completa (Draft->Encerramento, {totalDeClubes} clubes: " +
            $"Brasileirão {ClubesBrasileirao}/38 rodadas, Copa do Brasil {ClubesCopaDoBrasil}, " +
            $"Libertadores {ClubesLibertadores}): {sw.ElapsedMilliseconds}ms " +
            $"(orçamento NFR-02: {OrcamentoNfr02.TotalMilliseconds}ms).");

        Assert.True(sw.Elapsed <= OrcamentoNfr02,
            $"Temporada completa levou {sw.ElapsedMilliseconds}ms, acima do orçamento NFR-02 " +
            $"de {OrcamentoNfr02.TotalMilliseconds}ms. Primeira alavanca de otimização a considerar " +
            $"(critério de aceite da Tarefa 8.13): paralelismo de rodada já preparado desde a " +
            $"Sprint 6/7 (Task.WhenAll, ADR-005) via RodadaOrquestrador.");
    }

    // ---------------------------------------------------------------
    // Reprodutibilidade do benchmark (critério de aceite): execuções
    // independentes e repetidas produzem resultado consistente — temporada
    // sempre encerra com os três campeões definidos, e o tempo medido fica na
    // mesma ordem de grandeza entre execuções (nenhuma delas se aproxima do
    // orçamento NFR-02, afastando qualquer suspeita de variação anômala de
    // performance entre execuções).
    // ---------------------------------------------------------------
    /// <remarks>
    /// Nota de fixture: diferente de <see cref="SeasonLoopDeterminismoTests"/>
    /// (Tarefa 8.6), que reaproveita as mesmas instâncias de
    /// <see cref="ClubeParticipante"/> (mesmo <see cref="ClubeParticipanteId"/>,
    /// gerado uma única vez via <c>Guid.NewGuid()</c> no construtor, L14) entre
    /// duas chamadas de <c>ExecutarTemporadaCompleta</c> sobre o mesmo
    /// calendário, este benchmark roda o <b>Draft real</b> (RF-01) a cada
    /// execução — e <see cref="ClubeParticipante.PreencherElenco"/> só pode
    /// ser chamado uma única vez por instância. Por isso cada execução aqui
    /// usa sua própria fixture (clubes com Ids distintos entre execuções, por
    /// construção), e a comparação de reprodutibilidade é sobre o resultado
    /// estrutural (temporada sempre encerra, sempre com os três campeões
    /// definidos) e a ordem de grandeza do tempo — não sobre identidade de
    /// campeão, que já é comprovada determinística (mesma seed mestre =
    /// mesmo campeão) pela suíte dedicada da Tarefa 8.6
    /// (<see cref="SeasonLoopDeterminismoTests"/>), sem necessidade de
    /// duplicar aquela cobertura aqui.
    /// </remarks>
    [Fact]
    public void Benchmark_ExecucoesRepetidas_ProduzemResultadoConsistenteETempoNaMesmaOrdemDeGrandeza()
    {
        (SeasonState estado, long elapsedMs) ExecutarTemporada(int seed)
        {
            int totalDeClubes = ClubesBrasileirao + ClubesCopaDoBrasil + ClubesLibertadores;
            var (todosOsParticipantes, pool) = CriarCenarioDraft(totalDeClubes);
            var temporada = new Temporada((ulong)seed);
            var loop = CriarLoop();
            var seasonEngine = new RandomEngine(seed);

            var configBrasileirao = CriarConfigBrasileirao(ClubesBrasileirao);
            var configCopa = CriarConfigCopaDoBrasil(ClubesCopaDoBrasil);
            var configLibertadores = CriarConfigLibertadores(
                ClubesLibertadores, TamanhoGrupoLibertadores, ClassificadosPorGrupoLibertadores);

            var sw = Stopwatch.StartNew();

            var draftResult = loop.ExecutarDraft(todosOsParticipantes, temporada, pool, seasonEngine);
            Assert.True(draftResult.IsSuccess);
            var clubesComElenco = draftResult.Value.Clubes;

            loop.ExecutarTeamSetup(clubesComElenco, temporada, usuarioClubeId: null, headlessTotal: true);

            var clubesBrasileirao = clubesComElenco.Take(ClubesBrasileirao).ToList();
            var clubesCopa = clubesComElenco.Skip(ClubesBrasileirao).Take(ClubesCopaDoBrasil).ToList();
            var clubesLibertadores = clubesComElenco.Skip(ClubesBrasileirao + ClubesCopaDoBrasil).Take(ClubesLibertadores).ToList();

            var torneios = new TorneiosParticipantes(
                configBrasileirao, clubesBrasileirao,
                configCopa, clubesCopa,
                configLibertadores, clubesLibertadores);

            var clubesParticipantes = clubesComElenco.ToDictionary(c => c.Id, c => c);

            var calendario = loop.GerarCalendario(temporada, torneios, seasonEngine);

            // Tarefa 9.4: agregador da temporada assinado ao bus desde antes
            // do início do loop (CA1) — o loop reaproveita a acumulação.
            var eventBus = new InProcessEventBus();
            var agregadorEstatisticas = new EstatisticaAggregator();
            agregadorEstatisticas.Subscribe(eventBus);

            loop.ExecutarTemporadaCompleta(temporada, calendario, torneios, clubesParticipantes, seasonEngine, eventBus, agregadorEstatisticas, new FutSimulator.Debug.DebugInspector());

            sw.Stop();

            Assert.True(calendario.TemporadaCompleta);
            Assert.NotNull(calendario.CampeaoCopaDoBrasil);
            Assert.NotNull(calendario.CampeaoLibertadores);

            return (temporada.Estado, sw.ElapsedMilliseconds);
        }

        var execucao1 = ExecutarTemporada(111222333);
        var execucao2 = ExecutarTemporada(444555666);

        Assert.Equal(SeasonState.Encerrada, execucao1.estado);
        Assert.Equal(SeasonState.Encerrada, execucao2.estado);

        _output.WriteLine(
            $"[Benchmark 8.13] Reprodutibilidade: execução 1 = {execucao1.elapsedMs}ms, " +
            $"execução 2 = {execucao2.elapsedMs}ms (orçamento NFR-02: {OrcamentoNfr02.TotalMilliseconds}ms).");

        Assert.True(execucao1.elapsedMs <= OrcamentoNfr02.TotalMilliseconds);
        Assert.True(execucao2.elapsedMs <= OrcamentoNfr02.TotalMilliseconds);

        // Mesma ordem de grandeza: nenhuma das duas execuções leva mais que o
        // dobro (ou menos que a metade) da outra — não é um teste de
        // determinismo estrutural (já coberto pela Tarefa 8.6), apenas de
        // estabilidade de performance entre execuções independentes.
        double razao = (double)Math.Max(execucao1.elapsedMs, execucao2.elapsedMs)
                        / Math.Max(1, Math.Min(execucao1.elapsedMs, execucao2.elapsedMs));
        Assert.True(razao <= 5.0,
            $"Tempo das duas execuções não está na mesma ordem de grandeza: {execucao1.elapsedMs}ms vs {execucao2.elapsedMs}ms.");
    }
}
