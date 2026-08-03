using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FutSimulator.Core;
using FutSimulator.MatchEngine;
using FutSimulator.Season;
using FutSimulator.World;
using Xunit;

namespace FutSimulator.Tests.MatchEngine;

/// <summary>
/// Suite de replay paralelo (Tarefa 6.7, ADR-005, RN-30).
///
/// Valida que uma rodada de N partidas produz exatamente o mesmo resultado
/// agregado quando executada sequencialmente ou em paralelo (<c>Task.WhenAll</c>),
/// confirmando que a eventual paralelização prevista pela ADR-005 nunca introduz
/// não-determinismo.
///
/// Reaproveita o padrão de <see cref="DeterminismoReplayTests"/> (Tarefa 6.6):
/// comparação de eventos campo a campo, excluindo <c>Metadata</c> comparado por
/// conteúdo (L9), e o helper <c>mandanteId</c>/<c>visitanteId</c> fixos entre
/// execuções para não mascarar determinismo real com GUIDs não-determinísticos.
///
/// Deriva o <c>matchSeed</c> de cada partida via <see cref="IRandomEngine.Derive"/>
/// a partir de um identificador de contexto estável (<c>match_{partidaIndex}</c>),
/// reproduzindo fielmente o algoritmo de produção de
/// <c>Season/MatchSetupService.PrepararPartida</c> (L2, `governance/lessons.md`):
/// a derivação depende exclusivamente do índice da partida e da seed mestre da
/// rodada, nunca da ordem ou do momento em que é chamada — pré-condição que torna
/// a execução paralela seguramente determinística.
/// </summary>
public class ReplayParaleloTests
{
    // ---------------------------------------------------------------
    // Derivação de matchSeed por partida (L2) — replica fielmente o
    // algoritmo de MatchSetupService.PrepararPartida (linhas 59-67).
    // ---------------------------------------------------------------

    private static ulong DerivarMatchSeed(IRandomEngine seasonEngine, int partidaIndex)
    {
        var matchEngine = seasonEngine.Derive($"match_{partidaIndex}");
        var high = unchecked((uint)matchEngine.NextInt(int.MinValue, int.MaxValue));
        var low = unchecked((uint)matchEngine.NextInt(int.MinValue, int.MaxValue));
        return ((ulong)high << 32) | low;
    }

    /// <summary>
    /// Deriva o <see cref="IRandomEngine"/> que efetivamente conduz a partida a
    /// partir do <c>matchSeed</c> de 64 bits já derivado — mantém toda a
    /// aleatoriedade da partida em função exclusiva do <c>matchSeed</c>
    /// (por sua vez função exclusiva do índice da partida), nunca de estado
    /// externo compartilhado entre execuções.
    /// </summary>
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

    /// <summary>
    /// Compara dois logs de eventos campo a campo (mesma técnica de
    /// <see cref="DeterminismoReplayTests"/>, L9) — nunca <c>Assert.Equal</c>
    /// direto no <see cref="EventoDePartida"/> completo, por causa do
    /// <c>Dictionary</c> de <c>Metadata</c> sem igualdade por valor.
    /// </summary>
    private static void AssertLogsIdenticos(IReadOnlyList<EventoDePartida> log1, IReadOnlyList<EventoDePartida> log2, string contexto)
    {
        Assert.True(log1.Count == log2.Count,
            $"[{contexto}] Quantidade de eventos diverge: {log1.Count} vs {log2.Count}.");

        for (int i = 0; i < log1.Count; i++)
        {
            var e1 = log1[i];
            var e2 = log2[i];

            Assert.True(e1.MatchId == e2.MatchId, $"[{contexto}] MatchId diverge no índice {i}.");
            Assert.True(e1.TimestampTick == e2.TimestampTick, $"[{contexto}] TimestampTick diverge no índice {i}.");
            Assert.True(e1.Tipo == e2.Tipo, $"[{contexto}] Tipo diverge no índice {i}.");
            Assert.True(e1.AutorId == e2.AutorId, $"[{contexto}] AutorId diverge no índice {i}.");
            Assert.True(e1.AlvoId == e2.AlvoId, $"[{contexto}] AlvoId diverge no índice {i}.");
            Assert.True(e1.ClubeId == e2.ClubeId, $"[{contexto}] ClubeId diverge no índice {i}.");
            Assert.True(e1.PosX == e2.PosX, $"[{contexto}] PosX diverge no índice {i}.");
            Assert.True(e1.PosY == e2.PosY, $"[{contexto}] PosY diverge no índice {i}.");
            Assert.True(e1.Descricao == e2.Descricao, $"[{contexto}] Descricao diverge no índice {i}.");

            AssertMetadataEquivalente(e1.Metadata, e2.Metadata, contexto, i);
        }
    }

    private static void AssertMetadataEquivalente(
        Dictionary<string, object>? m1, Dictionary<string, object>? m2, string contexto, int indice)
    {
        if (m1 is null && m2 is null)
            return;

        Assert.True(m1 is not null && m2 is not null,
            $"[{contexto}] Metadata nulo em apenas um dos lados no índice {indice}.");

        Assert.True(m1!.Count == m2!.Count,
            $"[{contexto}] Metadata com quantidade de chaves diferente no índice {indice}.");

        foreach (var (chave, valor) in m1)
        {
            Assert.True(m2.TryGetValue(chave, out var valor2),
                $"[{contexto}] Metadata do índice {indice} não contém a chave '{chave}' no segundo log.");
            Assert.True(Equals(valor, valor2),
                $"[{contexto}] Metadata['{chave}'] diverge no índice {indice}.");
        }
    }

    // ---------------------------------------------------------------
    // Fixture da rodada: 10 partidas, mandanteId/visitanteId fixos por
    // índice (gerados uma única vez e reutilizados entre execuções —
    // mesmo cuidado da Tarefa 6.6 para não mascarar determinismo real
    // com GUIDs não-determinísticos de ClubeParticipanteId.New()).
    // ---------------------------------------------------------------

    private const int NumeroDePartidas = 10;
    private const int SeasonSeed = 777;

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

        IMatchEngine engine = new MatchEngineService();
        var result = engine.ExecutarPartida(request, formM, formV, random, new EventBusSpy());

        return new ResultadoPartida { PartidaIndex = partidaIndex, MatchSeed = matchSeed, Result = result };
    }

    // ---------------------------------------------------------------
    // Critério de aceite 1: rodada de N partidas sequencial vs. paralela
    // → mesmos MatchResult agregados.
    // ---------------------------------------------------------------

    [Fact]
    public void ExecutarRodada_SequencialEParalela_ProduzemMesmosResultadosAgregados()
    {
        var pares = CriarParesDeClubesFixos();

        // --- Execução sequencial ---
        var seasonEngineSeq = new RandomEngine(SeasonSeed);
        var resultadosSequenciais = new List<ResultadoPartida>();
        for (int i = 0; i < NumeroDePartidas; i++)
        {
            var (mandanteId, visitanteId) = pares[i];
            resultadosSequenciais.Add(ExecutarPartidaDaRodada(seasonEngineSeq, i, mandanteId, visitanteId));
        }

        // --- Execução paralela (Task.WhenAll, ADR-005) ---
        var seasonEngineParalela = new RandomEngine(SeasonSeed);
        var tasks = new Task<ResultadoPartida>[NumeroDePartidas];
        for (int i = 0; i < NumeroDePartidas; i++)
        {
            int idx = i;
            var (mandanteId, visitanteId) = pares[idx];
            tasks[idx] = Task.Run(() => ExecutarPartidaDaRodada(seasonEngineParalela, idx, mandanteId, visitanteId));
        }
        Task.WhenAll(tasks).GetAwaiter().GetResult();
        var resultadosParalelos = tasks.Select(t => t.Result).OrderBy(r => r.PartidaIndex).ToList();

        // --- Comparação agregada ---
        Assert.Equal(NumeroDePartidas, resultadosSequenciais.Count);
        Assert.Equal(NumeroDePartidas, resultadosParalelos.Count);

        int totalGolsSequencial = 0;
        int totalGolsParalelo = 0;

        for (int i = 0; i < NumeroDePartidas; i++)
        {
            var seq = resultadosSequenciais[i];
            var par = resultadosParalelos[i];

            Assert.Equal(seq.MatchSeed, par.MatchSeed);
            Assert.Equal(seq.Result.PlacarFinal, par.Result.PlacarFinal);
            Assert.Equal(seq.Result.TotalTicksExecutados, par.Result.TotalTicksExecutados);
            Assert.Equal(seq.Result.MotivoEncerramento, par.Result.MotivoEncerramento);

            AssertLogsIdenticos(seq.Result.Eventos, par.Result.Eventos, $"partida {i} (sequencial vs. paralela)");

            totalGolsSequencial += seq.Result.PlacarFinal.Mandante + seq.Result.PlacarFinal.Visitante;
            totalGolsParalelo += par.Result.PlacarFinal.Mandante + par.Result.PlacarFinal.Visitante;
        }

        Assert.Equal(totalGolsSequencial, totalGolsParalelo);
    }

    // ---------------------------------------------------------------
    // Critério de aceite 2: matchSeed de cada partida independe da ordem
    // de execução (L2, validado aqui no contexto de paralelismo real).
    // ---------------------------------------------------------------

    [Fact]
    public void DerivarMatchSeed_IndependeDaOrdemDeExecucao()
    {
        // Instância A: deriva os matchSeeds em ordem crescente (0..9).
        var seasonEngineA = new RandomEngine(SeasonSeed);
        var seedsEmOrdemCrescente = new ulong[NumeroDePartidas];
        for (int i = 0; i < NumeroDePartidas; i++)
            seedsEmOrdemCrescente[i] = DerivarMatchSeed(seasonEngineA, i);

        // Instância B: mesma seed mestre, mas derivando em ordem decrescente
        // (9..0) — simula a ordem não-determinística de conclusão de tasks
        // paralelas.
        var seasonEngineB = new RandomEngine(SeasonSeed);
        var seedsEmOrdemDecrescente = new ulong[NumeroDePartidas];
        for (int i = NumeroDePartidas - 1; i >= 0; i--)
            seedsEmOrdemDecrescente[i] = DerivarMatchSeed(seasonEngineB, i);

        for (int i = 0; i < NumeroDePartidas; i++)
        {
            Assert.True(seedsEmOrdemCrescente[i] == seedsEmOrdemDecrescente[i],
                $"matchSeed da partida {i} diverge conforme a ordem de derivação: " +
                $"{seedsEmOrdemCrescente[i]} (ordem crescente) vs {seedsEmOrdemDecrescente[i]} (ordem decrescente).");
        }

        // Instância C: deriva as seeds concorrentemente, em paralelo real,
        // via Task.WhenAll — confirma que chamadas simultâneas de Derive()
        // sobre a mesma seasonEngine não colidem nem produzem valores
        // diferentes dos derivados sequencialmente.
        var seasonEngineC = new RandomEngine(SeasonSeed);
        var tasks = new Task<ulong>[NumeroDePartidas];
        for (int i = 0; i < NumeroDePartidas; i++)
        {
            int idx = i;
            tasks[idx] = Task.Run(() => DerivarMatchSeed(seasonEngineC, idx));
        }
        Task.WhenAll(tasks).GetAwaiter().GetResult();

        for (int i = 0; i < NumeroDePartidas; i++)
        {
            Assert.True(seedsEmOrdemCrescente[i] == tasks[i].Result,
                $"matchSeed da partida {i} diverge quando derivado concorrentemente: " +
                $"{seedsEmOrdemCrescente[i]} (sequencial) vs {tasks[i].Result} (paralelo).");
        }

        // Controle negativo: seeds de partidas diferentes não colidem entre si
        // (evita falso positivo de uma suíte cujo helper sempre retorna o
        // mesmo valor independentemente do índice).
        Assert.True(seedsEmOrdemCrescente.Distinct().Count() > 1,
            "As 10 seeds derivadas deveriam ser majoritariamente distintas entre si.");
    }

    // ---------------------------------------------------------------
    // Critério de aceite 3: nenhuma partida compartilha estado mutável
    // entre execuções paralelas — repete a rodada paralela múltiplas vezes
    // e confirma resultado estável (ausência de race condition observável).
    // ---------------------------------------------------------------

    [Fact]
    public void ExecutarRodada_Paralela_RepetidaMultiplasVezes_SemRaceCondition()
    {
        var pares = CriarParesDeClubesFixos();

        // Baseline sequencial, calculado uma única vez.
        var seasonEngineBaseline = new RandomEngine(SeasonSeed);
        var baseline = new List<ResultadoPartida>();
        for (int i = 0; i < NumeroDePartidas; i++)
        {
            var (mandanteId, visitanteId) = pares[i];
            baseline.Add(ExecutarPartidaDaRodada(seasonEngineBaseline, i, mandanteId, visitanteId));
        }

        const int repeticoes = 5;
        for (int rep = 0; rep < repeticoes; rep++)
        {
            var seasonEngineParalela = new RandomEngine(SeasonSeed);
            var tasks = new Task<ResultadoPartida>[NumeroDePartidas];

            for (int i = 0; i < NumeroDePartidas; i++)
            {
                int idx = i;
                var (mandanteId, visitanteId) = pares[idx];
                tasks[idx] = Task.Run(() => ExecutarPartidaDaRodada(seasonEngineParalela, idx, mandanteId, visitanteId));
            }

            Task.WhenAll(tasks).GetAwaiter().GetResult();

            for (int i = 0; i < NumeroDePartidas; i++)
            {
                var resultadoRep = tasks[i].Result;
                var esperado = baseline[i];

                Assert.True(esperado.MatchSeed == resultadoRep.MatchSeed,
                    $"[repetição {rep}] matchSeed da partida {i} divergiu do baseline — indício de estado compartilhado entre execuções paralelas.");
                Assert.True(esperado.Result.PlacarFinal.Equals(resultadoRep.Result.PlacarFinal),
                    $"[repetição {rep}] Placar da partida {i} divergiu do baseline — indício de race condition.");

                AssertLogsIdenticos(esperado.Result.Eventos, resultadoRep.Result.Eventos,
                    $"[repetição {rep}] partida {i} (paralela vs. baseline sequencial)");
            }
        }
    }
}
