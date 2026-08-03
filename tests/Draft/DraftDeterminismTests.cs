using FutSimulator.Core;
using FutSimulator.Draft;
using FutSimulator.Season;
using FutSimulator.World;

namespace FutSimulator.Tests.Draft;

public class DraftDeterminismTests
{
    // ──────────────────────────────
    // Helpers (copied from DraftOrchestratorTests)
    // ──────────────────────────────

    private static Clube CriarClube(string id, string nome = "Clube")
    {
        return new Clube(
            ClubeId.From(id),
            nome,
            "Brasil",
            "XXX",
            "#FFF",
            EstadioId.From($"estadio_{id}"),
            new List<string> { "Brasileirao" }
        );
    }

    private static Jogador CriarJogador(string id, string nome, Posicao posicao, ClubeId clubeOrigem)
    {
        return new Jogador(
            JogadorId.From(id),
            nome,
            25,
            "Brasil",
            posicao,
            new List<Posicao>(),
            new AtributosTecnicos(70, 65, 60, 55, 50, 75),
            new AtributosFisicos(70, 65, 60, 55),
            new AtributosMentais(70, 65, 60, 55),
            clubeOrigem
        );
    }

    private static ClubeParticipante CriarParticipante(Clube clube, string formacao = "4-4-2")
    {
        return new ClubeParticipante(clube, Formacao.Criar(formacao).Value);
    }

    /// <summary>
    /// Cria um cenário completo de Draft com N clubes e pool grande o suficiente
    /// (80 jogadores por posicao) para suportar o número de clubes informado.
    /// </summary>
    private static (IReadOnlyList<Clube> clubes, IReadOnlyList<ClubeParticipante> participantes, DraftPool pool)
        CriarCenarioDraft(int numeroDeClubes, string formacao = "4-4-2")
    {
        if (numeroDeClubes < 1)
            throw new ArgumentException("Deve haver pelo menos 1 clube.");

        var clubes = new List<Clube>();
        var participantes = new List<ClubeParticipante>();
        var todosJogadores = new List<Jogador>();

        for (int i = 0; i < numeroDeClubes; i++)
        {
            var clube = CriarClube($"c{i:D3}", $"Clube {i}");
            clubes.Add(clube);
            participantes.Add(CriarParticipante(clube, formacao));
        }

        int jogadorIdx = 0;
        foreach (Posicao pos in Enum.GetValues<Posicao>())
        {
            for (int i = 0; i < 80; i++)
            {
                var clubeOrigem = clubes[i % clubes.Count].Id;
                todosJogadores.Add(CriarJogador(
                    $"j{jogadorIdx:D5}", $"Jogador {jogadorIdx}", pos, clubeOrigem));
                jogadorIdx++;
            }
        }

        var pool = DraftPool.Criar(participantes, todosJogadores);
        return (clubes, participantes, pool);
    }

    private static IDraftSorter CriarSorter() => new DraftSorter();
    private static IDraftChoiceHandler CriarChoiceHandler() => new DraftChoiceHandler();

    // ────────────────────────────────────────────────────────
    // Test 1: Mesmo seed → elencos idênticos (10 seeds)
    // ────────────────────────────────────────────────────────

    [Fact]
    public void DraftDeterminismo_MesmoSeed_ElencosIdenticos_10Seeds()
    {
        // Testa 10 seeds diferentes — para cada seed, executa draft 2x
        // e verifica que os elencos são idênticos entre execuções.
        int[] seeds = [42, 123, 999, 7777, 12345, 54321, 77777, 99999, 111111, 222222];

        foreach (var seed in seeds)
        {
            // Arrange — duas execuções independentes com o mesmo seed
            var (_, participantes1, pool1) = CriarCenarioDraft(4);
            var temporada1 = new Temporada((ulong)seed);
            var engine1 = new RandomEngine(seed);

            var (_, participantes2, pool2) = CriarCenarioDraft(4);
            var temporada2 = new Temporada((ulong)seed);
            var engine2 = new RandomEngine(seed);

            var orchestrator = new DraftOrchestrator(CriarSorter(), CriarChoiceHandler());

            // Act
            var result1 = orchestrator.ExecutarDraft(participantes1, temporada1, pool1, engine1);
            var result2 = orchestrator.ExecutarDraft(participantes2, temporada2, pool2, engine2);

            // Assert
            Assert.True(result1.IsSuccess, $"Seed {seed}: primeira execução falhou.");
            Assert.True(result2.IsSuccess, $"Seed {seed}: segunda execução falhou.");

            Assert.Equal(result1.Value.Clubes.Count, result2.Value.Clubes.Count);

            for (int c = 0; c < result1.Value.Clubes.Count; c++)
            {
                var elenco1 = result1.Value.Clubes[c].Elenco;
                var elenco2 = result2.Value.Clubes[c].Elenco;

                Assert.Equal(elenco1.Count, elenco2.Count);

                for (int j = 0; j < elenco1.Count; j++)
                {
                    Assert.Equal(elenco1[j].Id, elenco2[j].Id);
                }
            }
        }
    }

    // ────────────────────────────────────────────────────────
    // Test 2: Seeds diferentes → elencos diferentes (10 seeds)
    // ────────────────────────────────────────────────────────

    [Fact]
    public void DraftDeterminismo_SeedsDiferentes_ElencosDiferentes_10Seeds()
    {
        // Testa que seeds adjacentes produzem resultados diferentes
        // (pelo menos X% dos elencos diferem entre seeds)
        int[] seeds = [100, 101, 200, 201, 500, 501, 1000, 1001, 5000, 5001];

        // Executa draft com cada seed e guarda os resultados
        var resultados = new List<(int seed, IReadOnlyList<ClubeParticipante> clubes)>();

        foreach (var seed in seeds)
        {
            var (_, participantes, pool) = CriarCenarioDraft(4);
            var temporada = new Temporada((ulong)seed);
            var engine = new RandomEngine(seed);
            var orchestrator = new DraftOrchestrator(CriarSorter(), CriarChoiceHandler());

            var result = orchestrator.ExecutarDraft(participantes, temporada, pool, engine);
            Assert.True(result.IsSuccess, $"Seed {seed}: execução falhou.");
            resultados.Add((seed, result.Value.Clubes));
        }

        // Verifica que todas as execuções produzem elencos diferentes entre si
        // Para cada clube (índice), verifica que as sequências de jogadores diferem
        int paresDiferentes = 0;
        int totalPares = 0;

        for (int a = 0; a < resultados.Count; a++)
        {
            for (int b = a + 1; b < resultados.Count; b++)
            {
                totalPares++;
                bool diferenca = false;

                for (int c = 0; c < resultados[a].clubes.Count && !diferenca; c++)
                {
                    var elencoA = resultados[a].clubes[c].Elenco;
                    var elencoB = resultados[b].clubes[c].Elenco;

                    for (int j = 0; j < elencoA.Count && !diferenca; j++)
                    {
                        if (elencoA[j].Id != elencoB[j].Id)
                            diferenca = true;
                    }
                }

                if (diferenca)
                    paresDiferentes++;
            }
        }

        // Pelo menos 90% dos pares devem ser diferentes
        // (com seeds diferentes e 4 clubes × 20 slots, a chance de dois seeds
        // diferentes produzirem o MESMO draft completo é negligible)
        Assert.True(paresDiferentes >= totalPares * 0.9,
            $"Apenas {paresDiferentes}/{totalPares} pares de seeds produziram drafts diferentes. " +
            "Esperado pelo menos 90%.");
    }

    // ────────────────────────────────────────────────────────
    // Test 3: IA não enviesada — distribuição de escolhas
    // ────────────────────────────────────────────────────────

    [Fact]
    public void DraftDeterminismo_IA_NaoEnviesada_DistribuicaoChoices()
    {
        // Teste estatístico: executa Draft com 20 seeds diferentes.
        // Para cada clube IA, verifica que a distribuição dos índices
        // escolhidos (0-4) não é sempre o mesmo índice.
        // Com 20 seeds × 20 slots = 400 escolhas IA por clube,
        // cada índice (0-4) deve aparecer pelo menos uma vez.

        int[] seeds =
        [
            1, 2, 3, 4, 5, 6, 7, 8, 9, 10,
            11, 12, 13, 14, 15, 16, 17, 18, 19, 20
        ];

        int numeroDeClubes = 5; // todos IA (sem clube de usuário)

        // Mapa: posição do clube na lista de participantes → conjunto de índices escolhidos pela IA.
        // IMPORTANTE (débito Tarefa 6.11, causa raiz classe L14): NÃO se pode agregar por
        // `clube.Id`/`ClubeParticipanteId`, pois esse Id é um GUID gerado via `New()` a cada
        // chamada de `CriarCenarioDraft` (uma por seed). Usar o Id como chave faz cada seed
        // produzir 5 chaves novas e nunca acumuladas entre si — o dicionário acaba com 100
        // entradas (5 clubes × 20 seeds) de apenas 20 amostras cada, em vez de 5 entradas
        // (uma por posição de clube) com as 400 amostras pretendidas (20 seeds × 20 slots).
        // Com apenas 20 amostras, a chance de um índice específico nunca aparecer é
        // (4/5)^20 ≈ 1,15% — pequena, mas suficiente para tornar o teste ocasionalmente
        // flaky mesmo com a IA corretamente não enviesada (confirmado via distribuição
        // observada: RandomEngine.NextInt(0,5) é uniforme, sem viés estrutural).
        // A posição do clube na lista (0..4) é estável entre execuções — mesma ordem de
        // `participantes` é preservada em `result.Value.Clubes` pelo DraftOrchestrator —
        // por isso serve como chave estável para agregação entre seeds.
        var indicesPorClube = new Dictionary<int, HashSet<int>>();

        foreach (var seed in seeds)
        {
            var (_, participantes, pool) = CriarCenarioDraft(numeroDeClubes);
            var temporada = new Temporada((ulong)seed);
            var engine = new RandomEngine(seed);
            var orchestrator = new DraftOrchestrator(CriarSorter(), CriarChoiceHandler());

            var result = orchestrator.ExecutarDraft(participantes, temporada, pool, engine);
            Assert.True(result.IsSuccess, $"Seed {seed}: execução falhou.");

            // Para cada clube IA, coleta os índices escolhidos
            // (como não há clube de usuário, todos são IA)
            for (int clubeIndex = 0; clubeIndex < result.Value.Clubes.Count; clubeIndex++)
            {
                var clube = result.Value.Clubes[clubeIndex];

                if (!indicesPorClube.ContainsKey(clubeIndex))
                    indicesPorClube[clubeIndex] = new HashSet<int>();

                // Obtém as entradas de log para este clube
                var entradas = result.Value.Log.Entries
                    .Where(e => e.ClubeId == clube.Id)
                    .ToList();

                foreach (var entry in entradas)
                {
                    var indice = entry.Candidatos
                        .Select((j, idx) => (j, idx))
                        .First(t => t.j.Id == entry.Escolhido.Id)
                        .idx;
                    indicesPorClube[clubeIndex].Add(indice);
                }
            }
        }

        // Verifica: para cada clube IA (agregado corretamente entre as 20 seeds),
        // todos os 5 índices (0-4) apareceram ao menos uma vez em 400 escolhas.
        foreach (var kvp in indicesPorClube)
        {
            Assert.True(
                kvp.Value.Count >= 5,
                $"Clube (posição {kvp.Key}): apenas {kvp.Value.Count} índices distintos " +
                $"({string.Join(", ", kvp.Value.OrderBy(i => i))}) em 20 seeds × 20 slots. " +
                "Esperado: todos os 5 índices (0-4) apareçam pelo menos uma vez."
            );
        }
    }

    // ────────────────────────────────────────────────────────
    // Test 4: VerificarDeterminismo via DraftLogReplayService
    // ────────────────────────────────────────────────────────

    [Fact]
    public void DraftDeterminismo_ReplayViaDraftLogReplayService_VerificaDeterminismo()
    {
        // Arrange
        var (_, participantes, pool) = CriarCenarioDraft(3);
        var temporada = new Temporada(42);
        var engine = new RandomEngine(42);
        var orchestrator = new DraftOrchestrator(CriarSorter(), CriarChoiceHandler());

        // Act
        var result = orchestrator.ExecutarDraft(participantes, temporada, pool, engine);
        Assert.True(result.IsSuccess);

        var service = new DraftLogReplayService();
        var determinismoResult = service.VerificarDeterminismo(result.Value.Log);

        // Assert
        Assert.True(determinismoResult.IsSuccess);
        Assert.True(determinismoResult.Value);
    }

    // ────────────────────────────────────────────────────────
    // Test 5: Mesmo seed + clube do usuário → elencos idênticos
    // ────────────────────────────────────────────────────────

    [Fact]
    public void DraftDeterminismo_MesmoSeed_ComUsuario_ElencosIdenticos()
    {
        // Arrange — duas execuções com mesmo seed + mesmo clube do usuário
        var (_, participantes1, pool1) = CriarCenarioDraft(3);
        var temporada1 = new Temporada(7777);
        var engine1 = new RandomEngine(7777);
        var usuarioClubeId1 = participantes1[0].Id;

        var (_, participantes2, pool2) = CriarCenarioDraft(3);
        var temporada2 = new Temporada(7777);
        var engine2 = new RandomEngine(7777);
        var usuarioClubeId2 = participantes2[0].Id;

        var orchestrator = new DraftOrchestrator(CriarSorter(), CriarChoiceHandler());
        var userInput = new UserInputStubConsole();

        // Act
        var result1 = orchestrator.ExecutarDraft(
            participantes1, temporada1, pool1, engine1,
            usuarioClubeId: usuarioClubeId1, userInput: userInput);

        var result2 = orchestrator.ExecutarDraft(
            participantes2, temporada2, pool2, engine2,
            usuarioClubeId: usuarioClubeId2, userInput: userInput);

        // Assert
        Assert.True(result1.IsSuccess);
        Assert.True(result2.IsSuccess);

        // Elencos de todos os clubes devem ser idênticos entre execuções
        Assert.Equal(result1.Value.Clubes.Count, result2.Value.Clubes.Count);

        for (int c = 0; c < result1.Value.Clubes.Count; c++)
        {
            var elenco1 = result1.Value.Clubes[c].Elenco;
            var elenco2 = result2.Value.Clubes[c].Elenco;

            Assert.Equal(elenco1.Count, elenco2.Count);
            for (int j = 0; j < elenco1.Count; j++)
            {
                Assert.Equal(elenco1[j].Id, elenco2[j].Id);
            }
        }

        // Verifica que o clube do usuário seguiu a escolha do stub (índice 0)
        var entradasUsuario1 = result1.Value.Log.Entries
            .Where(e => e.ClubeId == usuarioClubeId1)
            .ToList();

        Assert.Equal(20, entradasUsuario1.Count);
        foreach (var entry in entradasUsuario1)
        {
            Assert.Equal(entry.Candidatos[0].Id, entry.Escolhido.Id);
        }
    }

    // ────────────────────────────────────────────────────────
    // Test 6: ReconstrucaoSequencia via DraftLogReplayService
    // ────────────────────────────────────────────────────────

    [Fact]
    public void DraftDeterminismo_ReconstrucaoSequencia_DraftLogReplayService()
    {
        // Arrange
        var (_, participantes, pool) = CriarCenarioDraft(3);
        var temporada = new Temporada(999);
        var engine = new RandomEngine(999);
        var orchestrator = new DraftOrchestrator(CriarSorter(), CriarChoiceHandler());

        // Act
        var result = orchestrator.ExecutarDraft(participantes, temporada, pool, engine);
        Assert.True(result.IsSuccess);

        var service = new DraftLogReplayService();
        var sequencia = service.ReconstruirSequencia(result.Value.Log);

        // Assert
        // Verifica que o resumo contém a seed
        Assert.Contains("Seed: 999", sequencia);

        // Verifica que contém todos os clubes participantes
        foreach (var clube in result.Value.Clubes)
        {
            Assert.Contains(clube.Id.ToString(), sequencia);
        }

        // Verifica que contém todas as escolhas (cada jogador escolhido aparece)
        foreach (var entry in result.Value.Log.Entries)
        {
            Assert.Contains(entry.Escolhido.Nome, sequencia);
        }

        // Verifica que contém informações de slot
        Assert.Contains("Slot", sequencia);
        Assert.Contains("Goleiro", sequencia);
        Assert.Contains("Zagueiro", sequencia);
        Assert.Contains("Meia", sequencia);
    }
}
