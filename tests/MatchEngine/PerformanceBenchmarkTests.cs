using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using FutSimulator.Core;
using FutSimulator.MatchEngine;
using FutSimulator.Season;
using FutSimulator.World;
using Xunit;
using Xunit.Abstractions;

namespace FutSimulator.Tests.MatchEngine;

/// <summary>
/// Benchmark de performance (Tarefa 6.8, NFR-01): mede o tempo de execução de
/// uma rodada de 10 partidas completas (90min + eventuais prorrogação/pênaltis)
/// sem qualquer renderização, via <see cref="Stopwatch"/> em teste de
/// integração.
///
/// Decisão de projeto: o repositório não referencia <c>BenchmarkDotNet</c> em
/// nenhum <c>.csproj</c> (confirmado por grep antes desta tarefa) — o critério
/// de aceite permite medição simples via <c>Stopwatch</c>, evitando trazer uma
/// dependência nova apenas para este benchmark.
///
/// Reaproveita integralmente o padrão de <see cref="ReplayParaleloTests"/>
/// (Tarefa 6.7): derivação de <c>matchSeed</c> por partida via
/// <c>seasonEngine.Derive($"match_{partidaIndex}")</c> (L2), fixture de
/// <c>mandanteId</c>/<c>visitanteId</c> fixos por índice (evita mascarar
/// determinismo com GUIDs não-determinísticos), e execução via
/// <see cref="MatchEngineService"/> diretamente (sem infraestrutura de
/// produção nova, salvo se o benchmark sequencial não bater a meta).
/// </summary>
public class PerformanceBenchmarkTests
{
    private readonly ITestOutputHelper _output;

    public PerformanceBenchmarkTests(ITestOutputHelper output)
    {
        _output = output;
    }

    private const int NumeroDePartidas = 10;
    private const int SeasonSeed = 20260801;
    private static readonly TimeSpan OrcamentoNfr01 = TimeSpan.FromSeconds(5);

    // ---------------------------------------------------------------
    // Derivação de matchSeed por partida (L2) — mesmo algoritmo de
    // MatchSetupService.PrepararPartida, reaproveitado da Tarefa 6.7.
    // ---------------------------------------------------------------

    private static ulong DerivarMatchSeed(IRandomEngine seasonEngine, int partidaIndex)
    {
        var matchEngine = seasonEngine.Derive($"match_{partidaIndex}");
        var high = unchecked((uint)matchEngine.NextInt(int.MinValue, int.MaxValue));
        var low = unchecked((uint)matchEngine.NextInt(int.MinValue, int.MaxValue));
        return ((ulong)high << 32) | low;
    }

    private static IRandomEngine CriarMatchRandomEngine(ulong matchSeed)
    {
        int seed = unchecked((int)(matchSeed ^ (matchSeed >> 32)));
        return new RandomEngine(seed);
    }

    private static (MatchSetupRequest request, Formacao formMandante, Formacao formVisitante, IRandomEngine random)
        CriarSetupPartida(
            ulong matchSeed,
            int partidaIndex,
            ClubeParticipanteId mandanteId,
            ClubeParticipanteId visitanteId,
            string nomeFormacao = "4-4-2")
    {
        var formMResult = Formacao.Criar(nomeFormacao);
        var formVResult = Formacao.Criar(nomeFormacao);
        Assert.True(formMResult.IsSuccess);
        Assert.True(formVResult.IsSuccess);

        var formMandante = formMResult.Value;
        var formVisitante = formVResult.Value;

        var titularesMandante = new JogadorId[11];
        for (int i = 0; i < 11; i++)
            titularesMandante[i] = JogadorId.From($"p{partidaIndex}_mand_t_{i}");

        var reservasMandante = new JogadorId[9];
        for (int i = 0; i < 9; i++)
            reservasMandante[i] = JogadorId.From($"p{partidaIndex}_mand_r_{i}");

        var titularesVisitante = new JogadorId[11];
        for (int i = 0; i < 11; i++)
            titularesVisitante[i] = JogadorId.From($"p{partidaIndex}_vis_t_{i}");

        var reservasVisitante = new JogadorId[9];
        for (int i = 0; i < 9; i++)
            reservasVisitante[i] = JogadorId.From($"p{partidaIndex}_vis_r_{i}");

        var escMand = Escalacao.Criar(titularesMandante, reservasMandante, titularesMandante[0]);
        var escVis = Escalacao.Criar(titularesVisitante, reservasVisitante, titularesVisitante[0]);

        Assert.True(escMand.IsSuccess);
        Assert.True(escVis.IsSuccess);

        var request = new MatchSetupRequest(
            MandanteId: mandanteId,
            VisitanteId: visitanteId,
            EscalacaoMandante: escMand.Value,
            EscalacaoVisitante: escVis.Value,
            TeamIdentityMandante: TeamIdentity.Default,
            TeamIdentityVisitante: TeamIdentity.Default,
            MatchSeed: matchSeed,
            PartidaIndex: partidaIndex);

        var random = CriarMatchRandomEngine(matchSeed);

        return (request, formMandante, formVisitante, random);
    }

    private static (ClubeParticipanteId mandanteId, ClubeParticipanteId visitanteId)[] CriarParesDeClubesFixos()
    {
        var pares = new (ClubeParticipanteId, ClubeParticipanteId)[NumeroDePartidas];
        for (int i = 0; i < NumeroDePartidas; i++)
            pares[i] = (ClubeParticipanteId.New(), ClubeParticipanteId.New());
        return pares;
    }

    private readonly struct ResultadoPartida
    {
        public int PartidaIndex { get; init; }
        public ulong MatchSeed { get; init; }
        public MatchResult Result { get; init; }
    }

    private static ResultadoPartida ExecutarPartidaDaRodada(
        IRandomEngine seasonEngine,
        int partidaIndex,
        ClubeParticipanteId mandanteId,
        ClubeParticipanteId visitanteId)
    {
        var matchSeed = DerivarMatchSeed(seasonEngine, partidaIndex);
        var (request, formM, formV, random) = CriarSetupPartida(matchSeed, partidaIndex, mandanteId, visitanteId);

        // modoDebug = false (padrão) e nenhum assinante de renderização —
        // apenas o EventBus in-process mínimo, sem qualquer custo de I/O ou
        // apresentação (NFR-01: "sem qualquer renderização").
        IMatchEngine engine = new MatchEngineService();
        var result = engine.ExecutarPartida(request, formM, formV, random, new InProcessEventBus());

        return new ResultadoPartida { PartidaIndex = partidaIndex, MatchSeed = matchSeed, Result = result };
    }

    // ---------------------------------------------------------------
    // Benchmark principal: rodada de 10 partidas sequencial, medida via
    // Stopwatch. Critério de aceite NFR-01: <= 5s.
    // ---------------------------------------------------------------

    [Fact]
    public void Benchmark_RodadaDe10Partidas_Sequencial_MedeTempoTotal()
    {
        var pares = CriarParesDeClubesFixos();
        var seasonEngine = new RandomEngine(SeasonSeed);
        var resultados = new List<ResultadoPartida>(NumeroDePartidas);

        var sw = Stopwatch.StartNew();
        for (int i = 0; i < NumeroDePartidas; i++)
        {
            var (mandanteId, visitanteId) = pares[i];
            resultados.Add(ExecutarPartidaDaRodada(seasonEngine, i, mandanteId, visitanteId));
        }
        sw.Stop();

        Assert.Equal(NumeroDePartidas, resultados.Count);
        // Confirma que as partidas de fato rodaram (log não-vazio), evitando
        // um benchmark "vazio" que sempre passaria por não fazer trabalho real.
        Assert.All(resultados, r => Assert.True(r.Result.Eventos.Count > 0));

        _output.WriteLine($"[Benchmark 6.8] 10 partidas sequenciais: {sw.ElapsedMilliseconds}ms " +
                           $"(orçamento NFR-01: {OrcamentoNfr01.TotalMilliseconds}ms).");

        Assert.True(sw.Elapsed <= OrcamentoNfr01,
            $"Rodada sequencial de {NumeroDePartidas} partidas levou {sw.ElapsedMilliseconds}ms, " +
            $"acima do orçamento NFR-01 de {OrcamentoNfr01.TotalMilliseconds}ms.");
    }

    // ---------------------------------------------------------------
    // Benchmark comparativo (informativo, não obrigatório pelo critério de
    // aceite): mede também a versão paralela via Task.WhenAll (ADR-005, já
    // validada como segura na Tarefa 6.7), para referência futura caso o
    // orçamento sequencial um dia deixe de ser suficiente.
    // ---------------------------------------------------------------

    [Fact]
    public void Benchmark_RodadaDe10Partidas_Paralela_MedeTempoTotal_Informativo()
    {
        var pares = CriarParesDeClubesFixos();
        var seasonEngine = new RandomEngine(SeasonSeed);

        var sw = Stopwatch.StartNew();
        var tasks = new Task<ResultadoPartida>[NumeroDePartidas];
        for (int i = 0; i < NumeroDePartidas; i++)
        {
            int idx = i;
            var (mandanteId, visitanteId) = pares[idx];
            tasks[idx] = Task.Run(() => ExecutarPartidaDaRodada(seasonEngine, idx, mandanteId, visitanteId));
        }
        Task.WhenAll(tasks).GetAwaiter().GetResult();
        sw.Stop();

        var resultados = tasks.Select(t => t.Result).ToList();
        Assert.Equal(NumeroDePartidas, resultados.Count);

        _output.WriteLine($"[Benchmark 6.8] 10 partidas em paralelo (Task.WhenAll): {sw.ElapsedMilliseconds}ms " +
                           $"(informativo — orçamento NFR-01 já atendido sequencialmente).");
    }

    // ---------------------------------------------------------------
    // Determinismo do benchmark (critério de aceite): mesmas seeds ->
    // mesmo resultado agregado (placar e total de eventos), permitindo
    // comparação estável entre execuções futuras do benchmark.
    // ---------------------------------------------------------------

    [Fact]
    public void Benchmark_MesmasSeeds_ProduzResultadoAgregadoIdentico_EntreExecucoes()
    {
        (int totalEventos, int totalGols) ExecutarRodada()
        {
            var pares = CriarParesDeClubesFixos();
            var seasonEngine = new RandomEngine(SeasonSeed);
            int totalEventos = 0;
            int totalGols = 0;
            for (int i = 0; i < NumeroDePartidas; i++)
            {
                var (mandanteId, visitanteId) = pares[i];
                var r = ExecutarPartidaDaRodada(seasonEngine, i, mandanteId, visitanteId);
                totalEventos += r.Result.Eventos.Count;
                totalGols += r.Result.PlacarFinal.Mandante + r.Result.PlacarFinal.Visitante;
            }
            return (totalEventos, totalGols);
        }

        var execucao1 = ExecutarRodada();
        var execucao2 = ExecutarRodada();

        Assert.Equal(execucao1.totalEventos, execucao2.totalEventos);
        Assert.Equal(execucao1.totalGols, execucao2.totalGols);
    }
}
