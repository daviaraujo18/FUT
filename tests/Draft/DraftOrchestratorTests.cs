using FutSimulator.Core;
using FutSimulator.Draft;
using FutSimulator.Season;
using FutSimulator.World;

namespace FutSimulator.Tests.Draft;

public class DraftOrchestratorTests
{
    // ──────────────────────────────
    // Helpers
    // ──────────────────────────────

    private static Clube CriarClube(string id, string nome = "Clube", string pais = "Brasil")
    {
        return new Clube(
            ClubeId.From(id),
            nome,
            pais,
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
    /// Cria um cenário completo de Draft com N clubes e um pool grande o suficiente
    /// (80 jogadores por posicao = 800 total) para suportar 5 clubes sem colisão.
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

        // Cria 80 jogadores por posição, distribuindo ClubeOrigem entre os clubes participantes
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

    /// <summary>
    /// Verifica que uma escolha do usuário é o candidato[0] (caminho feliz, stub sempre
    /// retorna índice 0) OU, se divergir, que a divergência é um fallback LEGÍTIMO de RN-19:
    /// o candidato[0] já havia sido escolhido por outro clube em uma entrada anterior do log
    /// (débito Tarefa 6.11 — ver `iteration_6.md`, causa raiz documentada).
    /// Assumir cegamente "sempre candidato[0]" é frágil por natureza: com pools de posição
    /// compartilhados entre múltiplos clubes (RF-09/RN-19), uma colisão legítima pode ocorrer
    /// para qualquer seed específica sem que isso indique um bug — mesma classe de fragilidade
    /// já documentada nas Lições L12/L13 (`governance/lessons.md`).
    /// </summary>
    private static void AssertEscolhaCandidato0OuFallbackLegitimo(
        DraftLogEntry entry,
        IReadOnlyList<DraftLogEntry> todasAsEntradas)
    {
        if (entry.Escolhido.Id == entry.Candidatos[0].Id)
            return;

        var indiceDaEntrada = todasAsEntradas.ToList()
            .FindIndex(e => e.ClubeId == entry.ClubeId && e.SlotIndex == entry.SlotIndex);

        var candidato0Id = entry.Candidatos[0].Id;
        var candidato0JaFoiEscolhidoAntes = todasAsEntradas
            .Take(indiceDaEntrada)
            .Any(e => e.Escolhido.Id == candidato0Id);

        Assert.True(
            candidato0JaFoiEscolhidoAntes,
            $"Clube {entry.ClubeId}, slot {entry.SlotIndex}: escolheu candidato diferente do " +
            $"índice 0 ({entry.Escolhido.Id}) sem que o candidato[0] ({candidato0Id}) tivesse " +
            "sido selecionado anteriormente por outro clube — não é um fallback legítimo de RN-19, " +
            "e portanto indica um bug real na escolha do usuário.");
    }

    // ──────────────────────────────
    // Test 1: Elenco de 20 jogadores
    // ──────────────────────────────

    [Fact]
    public void ExecutarDraft_ComClubesValidos_PreencheElencoDe20Jogadores()
    {
        // Arrange
        var (clubes, participantes, pool) = CriarCenarioDraft(5);
        var temporada = new Temporada(12345);
        var engine = new RandomEngine(12345);
        var orchestrator = new DraftOrchestrator(CriarSorter(), CriarChoiceHandler());

        // Act
        var result = orchestrator.ExecutarDraft(participantes, temporada, pool, engine);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(5, result.Value.Clubes.Count);

        foreach (var clube in result.Value.Clubes)
        {
            Assert.Equal(20, clube.Elenco.Count);
        }
    }

    // ──────────────────────────────
    // Test 2: Zero duplicação
    // ──────────────────────────────

    [Fact]
    public void ExecutarDraft_ComClubesValidos_NenhumJogadorRepetido()
    {
        // Arrange
        var (clubes, participantes, pool) = CriarCenarioDraft(5);
        var temporada = new Temporada(12345);
        var engine = new RandomEngine(12345);
        var orchestrator = new DraftOrchestrator(CriarSorter(), CriarChoiceHandler());

        // Act
        var result = orchestrator.ExecutarDraft(participantes, temporada, pool, engine);

        // Assert
        Assert.True(result.IsSuccess);

        var todosJogadores = result.Value.Clubes
            .SelectMany(c => c.Elenco)
            .ToList();

        Assert.Equal(100, todosJogadores.Count); // 5 clubes * 20 jogadores
        Assert.Equal(todosJogadores.Count, todosJogadores.Select(j => j.Id).Distinct().Count());
    }

    // ──────────────────────────────
    // Test 3: Transição de estado
    // ──────────────────────────────

    [Fact]
    public void ExecutarDraft_TemporadaTransicionaParaEmAndamento()
    {
        // Arrange
        var (clubes, participantes, pool) = CriarCenarioDraft(3);
        var temporada = new Temporada(42);
        var engine = new RandomEngine(42);
        var orchestrator = new DraftOrchestrator(CriarSorter(), CriarChoiceHandler());

        Assert.Equal(SeasonState.DraftPendente, temporada.Estado);

        // Act
        var result = orchestrator.ExecutarDraft(participantes, temporada, pool, engine);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(SeasonState.EmAndamento, temporada.Estado);
    }

    // ──────────────────────────────
    // Test 4: Determinismo (mesmo seed)
    // ──────────────────────────────

    [Fact]
    public void ExecutarDraft_MesmoSeed_MesmoResultado_Determinismo()
    {
        // Arrange — cria DOIS cenários independentes com o mesmo seed
        // O mesmo seed → mesma seed mestre → mesmas derivações → mesmo resultado
        var (clubes1, participantes1, pool1) = CriarCenarioDraft(4);
        var temporada1 = new Temporada(999);
        var engine1 = new RandomEngine(999);

        var (clubes2, participantes2, pool2) = CriarCenarioDraft(4);
        var temporada2 = new Temporada(999);
        var engine2 = new RandomEngine(999);

        var orchestrator = new DraftOrchestrator(CriarSorter(), CriarChoiceHandler());

        // Act
        var result1 = orchestrator.ExecutarDraft(participantes1, temporada1, pool1, engine1);
        var result2 = orchestrator.ExecutarDraft(participantes2, temporada2, pool2, engine2);

        // Assert
        Assert.True(result1.IsSuccess);
        Assert.True(result2.IsSuccess);

        // Verifica que os elencos são idênticos (mesmo seed → mesmo draft)
        Assert.Equal(result1.Value.Clubes.Count, result2.Value.Clubes.Count);

        for (int i = 0; i < result1.Value.Clubes.Count; i++)
        {
            var elenco1 = result1.Value.Clubes[i].Elenco;
            var elenco2 = result2.Value.Clubes[i].Elenco;

            Assert.Equal(elenco1.Count, elenco2.Count);
            for (int j = 0; j < elenco1.Count; j++)
            {
                Assert.Equal(elenco1[j].Id, elenco2[j].Id);
            }
        }
    }

    // ──────────────────────────────
    // Test 5: Seeds diferentes → resultados diferentes
    // ──────────────────────────────

    [Fact]
    public void ExecutarDraft_SeedDiferente_ResultadoDiferente()
    {
        // Arrange — dois cenários com seeds diferentes
        var (clubes1, participantes1, pool1) = CriarCenarioDraft(4);
        var temporada1 = new Temporada(100);
        var engine1 = new RandomEngine(100);

        var (clubes2, participantes2, pool2) = CriarCenarioDraft(4);
        var temporada2 = new Temporada(200);
        var engine2 = new RandomEngine(200);

        var orchestrator = new DraftOrchestrator(CriarSorter(), CriarChoiceHandler());

        // Act
        var result1 = orchestrator.ExecutarDraft(participantes1, temporada1, pool1, engine1);
        var result2 = orchestrator.ExecutarDraft(participantes2, temporada2, pool2, engine2);

        // Assert
        Assert.True(result1.IsSuccess);
        Assert.True(result2.IsSuccess);

        // Verifica que pelo menos um elenco difere
        bool algumaDiferenca = false;
        for (int i = 0; i < result1.Value.Clubes.Count && !algumaDiferenca; i++)
        {
            var elenco1 = result1.Value.Clubes[i].Elenco;
            var elenco2 = result2.Value.Clubes[i].Elenco;

            for (int j = 0; j < elenco1.Count && !algumaDiferenca; j++)
            {
                if (elenco1[j].Id != elenco2[j].Id)
                    algumaDiferenca = true;
            }
        }

        Assert.True(algumaDiferenca, "Seeds diferentes deveriam produzir drafts diferentes.");
    }

    // ──────────────────────────────
    // Test 6: Clube sem formação → failure
    // ──────────────────────────────

    [Fact]
    public void ExecutarDraft_ClubeComFormacaoInvalida_RetornaFailure()
    {
        // Arrange
        var clube = CriarClube("cFormInv", "Formacao Invalida");
        var pool = CriarPoolMinimo(clube);

        var participante = new ClubeParticipante(clube, new Formacao()); // formacao invalida (nome = null)
        var participantes = new List<ClubeParticipante> { participante };
        var temporada = new Temporada(1);
        var engine = new RandomEngine(1);
        var orchestrator = new DraftOrchestrator(CriarSorter(), CriarChoiceHandler());

        // Act
        var result = orchestrator.ExecutarDraft(participantes, temporada, pool, engine);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal("FORMACAO_INVALIDA", result.Error.Code);
    }

    // ──────────────────────────────
    // Test 7: Log contém todas as escolhas
    // ──────────────────────────────

    [Fact]
    public void ExecutarDraft_LogContemTodasEscolhas()
    {
        // Arrange
        var (clubes, participantes, pool) = CriarCenarioDraft(3);
        var temporada = new Temporada(777);
        var engine = new RandomEngine(777);
        var orchestrator = new DraftOrchestrator(CriarSorter(), CriarChoiceHandler());

        // Act
        var result = orchestrator.ExecutarDraft(participantes, temporada, pool, engine);

        // Assert
        Assert.True(result.IsSuccess);

        // 3 clubes * 20 slots = 60 entradas
        Assert.Equal(60, result.Value.Log.Entries.Count);

        foreach (var entry in result.Value.Log.Entries)
        {
            Assert.NotNull(entry.Escolhido);
            Assert.Equal(5, entry.Candidatos.Count);
            Assert.Equal(4, entry.Rejeitados.Count);
            Assert.Contains(entry.Escolhido, entry.Candidatos);
            Assert.DoesNotContain(entry.Rejeitados, j => j.Id == entry.Escolhido.Id);
        }
    }

    // ──────────────────────────────
    // Test 8: Distribuição por posição compatível com formação
    // ──────────────────────────────

    [Fact]
    public void ExecutarDraft_DistribuicaoPorPosicao_CompativelComFormacao()
    {
        // Arrange
        var (clubes, participantes, pool) = CriarCenarioDraft(3, "4-3-3");
        var temporada = new Temporada(555);
        var engine = new RandomEngine(555);
        var orchestrator = new DraftOrchestrator(CriarSorter(), CriarChoiceHandler());

        // Act
        var result = orchestrator.ExecutarDraft(participantes, temporada, pool, engine);

        // Assert
        Assert.True(result.IsSuccess);

        var slotsResult = FormacaoHelper.ObterSlots(Formacao.Criar("4-3-3").Value);
        Assert.True(slotsResult.IsSuccess);
        var slotsEsperados = slotsResult.Value;

        foreach (var clube in result.Value.Clubes)
        {
            // Para cada slot, verifica que o jogador escolhido tem a posição esperada
            // (ou joga na posição principal correta)
            var jogadores = clube.Elenco;
            Assert.Equal(20, jogadores.Count);

            // Verifica compatibilidade: cada jogador escolhido deve ter posição principal
            // igual à do slot correspondente OU a posição principal deve ser compatível
            var posicoesEsperadas = slotsEsperados;
            for (int i = 0; i < 20; i++)
            {
                Assert.Equal(
                    posicoesEsperadas[i].Posicao,
                    jogadores[i].PosicaoPrincipal);
            }
        }
    }

    // ──────────────────────────────
    // Test 9: Draft já executado → failure
    // ──────────────────────────────

    [Fact]
    public void ExecutarDraft_ClubeComElencoJaPreenchido_RetornaFailure()
    {
        // Arrange
        var (clubes, participantes, pool) = CriarCenarioDraft(2);
        var temporada = new Temporada(333);
        var engine = new RandomEngine(333);
        var orchestrator = new DraftOrchestrator(CriarSorter(), CriarChoiceHandler());

        // Preenche o elenco do primeiro participante manualmente.
        // IMPORTANTE (débito Tarefa 6.11): `Elenco.Criar` exige exatamente 20 jogadores
        // distintos (ver `Season/Elenco.cs`) — um único jogador faz `PreencherElenco` retornar
        // Failure ("INVALID_ELENCO_SIZE") sem nunca setar o campo interno `_elenco`, deixando o
        // clube "não preenchido" de fato. A pré-condição pretendida por este teste (elenco já
        // preenchido antes do Draft rodar) nunca era estabelecida, por isso o Orchestrator
        // sempre tinha sucesso — a asserção de falha abaixo nunca podia ser exercitada de
        // verdade. A correção usa um elenco de 20 jogadores distintos, que efetivamente
        // preenche o clube antes do Draft.
        var elencoPreenchido = Enumerable.Range(0, 20)
            .Select(i => CriarJogador($"jaPreenchido{i:D2}", $"Ja Preenchido {i}", Posicao.Goleiro, participantes[0].Clube.Id))
            .ToList();
        var preFillResult = participantes[0].PreencherElenco(elencoPreenchido);
        Assert.True(preFillResult.IsSuccess, "Pré-condição do teste falhou: elenco não foi preenchido antes do Draft.");

        // Act
        var result = orchestrator.ExecutarDraft(participantes, temporada, pool, engine);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal("ELENCO_ALREADY_FILLED", result.Error.Code);
    }

    // ──────────────────────────────
    // Test 10: Validações de entrada
    // ──────────────────────────────

    [Fact]
    public void ExecutarDraft_ClubesNulo_RetornaFailure()
    {
        var pool = CriarPoolMinimo(CriarClube("cNull", "Null"));
        var temporada = new Temporada(1);
        var engine = new RandomEngine(1);
        var orchestrator = new DraftOrchestrator(CriarSorter(), CriarChoiceHandler());

        var result = orchestrator.ExecutarDraft(null!, temporada, pool, engine);

        Assert.True(result.IsFailure);
        Assert.Equal("INVALID_CLUBES", result.Error.Code);
    }

    [Fact]
    public void ExecutarDraft_ClubesVazio_RetornaFailure()
    {
        // Cria um pool válido (com participantes dummy) mas passa lista vazia para o orchestrator
        var clubeDummy = CriarClube("cDummyVazio", "Dummy Vazio");
        var pool = CriarPoolMinimo(clubeDummy);
        var temporada = new Temporada(1);
        var engine = new RandomEngine(1);
        var orchestrator = new DraftOrchestrator(CriarSorter(), CriarChoiceHandler());

        var result = orchestrator.ExecutarDraft(new List<ClubeParticipante>(), temporada, pool, engine);

        Assert.True(result.IsFailure);
        Assert.Equal("INVALID_CLUBES", result.Error.Code);
    }

    [Fact]
    public void ExecutarDraft_TemporadaNula_RetornaFailure()
    {
        var clube = CriarClube("cTempNula", "Temp Nula");
        var pool = CriarPoolMinimo(clube);
        var participantes = new List<ClubeParticipante> { CriarParticipante(clube) };
        var engine = new RandomEngine(1);
        var orchestrator = new DraftOrchestrator(CriarSorter(), CriarChoiceHandler());

        var result = orchestrator.ExecutarDraft(participantes, null!, pool, engine);

        Assert.True(result.IsFailure);
        Assert.Equal("NULL_TEMPORADA", result.Error.Code);
    }

    [Fact]
    public void ExecutarDraft_PoolNulo_RetornaFailure()
    {
        var clube = CriarClube("cPoolNulo", "Pool Nulo");
        var participantes = new List<ClubeParticipante> { CriarParticipante(clube) };
        var temporada = new Temporada(1);
        var engine = new RandomEngine(1);
        var orchestrator = new DraftOrchestrator(CriarSorter(), CriarChoiceHandler());

        var result = orchestrator.ExecutarDraft(participantes, temporada, null!, engine);

        Assert.True(result.IsFailure);
        Assert.Equal("NULL_POOL", result.Error.Code);
    }

    [Fact]
    public void ExecutarDraft_EngineNula_RetornaFailure()
    {
        var clube = CriarClube("cEngNula", "Eng Nula");
        var pool = CriarPoolMinimo(clube);
        var participantes = new List<ClubeParticipante> { CriarParticipante(clube) };
        var temporada = new Temporada(1);
        var orchestrator = new DraftOrchestrator(CriarSorter(), CriarChoiceHandler());

        var result = orchestrator.ExecutarDraft(participantes, temporada, pool, null!);

        Assert.True(result.IsFailure);
        Assert.Equal("NULL_ENGINE", result.Error.Code);
    }

    // ──────────────────────────────
    // Test 11: Temporada já em andamento → failure
    // ──────────────────────────────

    [Fact]
    public void ExecutarDraft_TemporadaJaEmAndamento_RetornaFailure()
    {
        var (clubes, participantes, pool) = CriarCenarioDraft(2);
        var temporada = new Temporada(444);
        var engine = new RandomEngine(444);
        var orchestrator = new DraftOrchestrator(CriarSorter(), CriarChoiceHandler());

        // Avança manualmente para em_andamento
        temporada.AvancarParaEmAndamento();

        var result = orchestrator.ExecutarDraft(participantes, temporada, pool, engine);

        Assert.True(result.IsFailure);
        Assert.Contains("SEASON_INVALID_TRANSITION", result.Error.Code);
    }

    // ──────────────────────────────
    // Test 12: DraftLog completo após execução
    // ──────────────────────────────

    [Fact]
    public void ExecutarDraft_LogEstaCompleto()
    {
        var (clubes, participantes, pool) = CriarCenarioDraft(3);
        var temporada = new Temporada(888);
        var engine = new RandomEngine(888);
        var orchestrator = new DraftOrchestrator(CriarSorter(), CriarChoiceHandler());

        var result = orchestrator.ExecutarDraft(participantes, temporada, pool, engine);

        Assert.True(result.IsSuccess);
        Assert.True(result.Value.Log.IsCompleted);
    }

    // ────────────────────────────────────────────────────
    // Test 13–17: Escolha do usuário (Tarefa 5 — gaps)
    // ────────────────────────────────────────────────────

    [Fact]
    public void ExecutarDraft_ComUsuarioClube_UsaEscolherParaUsuario()
    {
        // Arrange
        var (clubes, participantes, pool) = CriarCenarioDraft(3);
        var temporada = new Temporada(999);
        var engine = new RandomEngine(999);
        var orchestrator = new DraftOrchestrator(CriarSorter(), CriarChoiceHandler());
        var userInput = new UserInputStubConsole();
        var usuarioClubeId = participantes[0].Id;

        // Act
        var result = orchestrator.ExecutarDraft(
            participantes, temporada, pool, engine,
            usuarioClubeId: usuarioClubeId, userInput: userInput);

        // Assert
        Assert.True(result.IsSuccess);

        // O UserInputStubConsole sempre retorna 0, portanto o clube do usuário deve ter
        // escolhido o primeiro candidato (índice 0) em cada slot — EXCETO quando o
        // candidato[0] já tiver sido legitimamente escolhido por outro clube antes (RN-19,
        // débito Tarefa 6.11: ver `AssertEscolhaCandidato0OuFallbackLegitimo`).
        var todasAsEntradas = result.Value.Log.Entries;
        var entradasDoUsuario = todasAsEntradas
            .Where(e => e.ClubeId == usuarioClubeId)
            .ToList();

        Assert.Equal(20, entradasDoUsuario.Count);
        foreach (var entry in entradasDoUsuario)
        {
            AssertEscolhaCandidato0OuFallbackLegitimo(entry, todasAsEntradas);
        }
    }

    [Fact]
    public void ExecutarDraft_UsuarioEscolhePrimeiroCandidato_StubRetornaZero()
    {
        // Arrange
        var (clubes, participantes, pool) = CriarCenarioDraft(3);
        var temporada = new Temporada(123);
        var engine = new RandomEngine(123);
        var orchestrator = new DraftOrchestrator(CriarSorter(), CriarChoiceHandler());
        var userInput = new UserInputStubConsole();
        var usuarioClubeId = participantes[1].Id; // segundo clube é o do usuário

        // Act
        var result = orchestrator.ExecutarDraft(
            participantes, temporada, pool, engine,
            usuarioClubeId: usuarioClubeId, userInput: userInput);

        // Assert
        Assert.True(result.IsSuccess);

        var todasAsEntradas = result.Value.Log.Entries;
        var entradasDoUsuario = todasAsEntradas
            .Where(e => e.ClubeId == usuarioClubeId)
            .ToList();

        // Para cada entrada, verifica que o escolhido é o primeiro candidato — ou, se
        // divergir, que é um fallback legítimo de RN-19 (débito Tarefa 6.11).
        foreach (var entry in entradasDoUsuario)
        {
            AssertEscolhaCandidato0OuFallbackLegitimo(entry, todasAsEntradas);
        }

        // Verifica também o primeiro slot explicitamente (mesmo critério tolerante a
        // fallback legítimo — outros clubes processados antes do clube do usuário no
        // mesmo slot 0 também podem, em tese, colidir com o candidato[0] dele).
        var primeiroSlot = entradasDoUsuario.First(e => e.SlotIndex == 0);
        AssertEscolhaCandidato0OuFallbackLegitimo(primeiroSlot, todasAsEntradas);
    }

    [Fact]
    public void ExecutarDraft_UsuarioClubeESemUserInput_RetornaFailure()
    {
        // Arrange
        var (clubes, participantes, pool) = CriarCenarioDraft(3);
        var temporada = new Temporada(555);
        var engine = new RandomEngine(555);
        var orchestrator = new DraftOrchestrator(CriarSorter(), CriarChoiceHandler());
        var usuarioClubeId = participantes[0].Id;

        // Act — usuarioClubeId definido mas userInput = null
        var result = orchestrator.ExecutarDraft(
            participantes, temporada, pool, engine,
            usuarioClubeId: usuarioClubeId, userInput: null);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal("NULL_USER_INPUT", result.Error.Code);
    }

    [Fact]
    public void ExecutarDraft_UsuarioClubeComSeed_Determinismo()
    {
        // Arrange — duas execuções com mesmo seed e mesmo clube de usuário
        var (clubes1, participantes1, pool1) = CriarCenarioDraft(3);
        var temporada1 = new Temporada(7777);
        var engine1 = new RandomEngine(7777);

        var (clubes2, participantes2, pool2) = CriarCenarioDraft(3);
        var temporada2 = new Temporada(7777);
        var engine2 = new RandomEngine(7777);

        var orchestrator = new DraftOrchestrator(CriarSorter(), CriarChoiceHandler());
        var userInput = new UserInputStubConsole();
        var usuarioClubeId1 = participantes1[0].Id;
        var usuarioClubeId2 = participantes2[0].Id;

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

        // Elencos do clube do usuário devem ser idênticos
        var elencoUsuario1 = result1.Value.Clubes[0].Elenco;
        var elencoUsuario2 = result2.Value.Clubes[0].Elenco;

        Assert.Equal(elencoUsuario1.Count, elencoUsuario2.Count);
        for (int j = 0; j < elencoUsuario1.Count; j++)
        {
            Assert.Equal(elencoUsuario1[j].Id, elencoUsuario2[j].Id);
        }

        // Elencos dos clubes IA também devem ser idênticos entre execuções
        for (int c = 1; c < 3; c++)
        {
            var elencoIa1 = result1.Value.Clubes[c].Elenco;
            var elencoIa2 = result2.Value.Clubes[c].Elenco;
            for (int j = 0; j < elencoIa1.Count; j++)
            {
                Assert.Equal(elencoIa1[j].Id, elencoIa2[j].Id);
            }
        }
    }

    [Fact]
    public void ExecutarDraft_ComClubesIA_ClubesDiferentesDoUsuario_UsamEscolherParaIA()
    {
        // Arrange — 3 clubes, clube 0 é o do usuário, clubes 1 e 2 são IA
        var (clubes, participantes, pool) = CriarCenarioDraft(3);
        var temporada = new Temporada(42);
        var engine = new RandomEngine(42);
        var orchestrator = new DraftOrchestrator(CriarSorter(), CriarChoiceHandler());
        var userInput = new UserInputStubConsole();
        var usuarioClubeId = participantes[0].Id;

        // Act
        var result = orchestrator.ExecutarDraft(
            participantes, temporada, pool, engine,
            usuarioClubeId: usuarioClubeId, userInput: userInput);

        // Assert
        Assert.True(result.IsSuccess);

        // Clube do usuário: todas as escolhas são candidato[0] (stub retorna 0) — exceto
        // fallback legítimo de RN-19 quando outro clube já pegou o candidato[0] antes
        // (débito Tarefa 6.11).
        var todasAsEntradas = result.Value.Log.Entries;
        var entradasUsuario = todasAsEntradas
            .Where(e => e.ClubeId == usuarioClubeId)
            .ToList();
        foreach (var entry in entradasUsuario)
        {
            AssertEscolhaCandidato0OuFallbackLegitimo(entry, todasAsEntradas);
        }

        // Clubes IA: verificamos que os clubes 1 e 2 usaram IA (não têm todas
        // as escolhas em candidato[0] — a IA escolhe aleatoriamente).
        for (int i = 1; i < 3; i++)
        {
            var clubeIa = participantes[i];
            var entradasIa = result.Value.Log.Entries
                .Where(e => e.ClubeId == clubeIa.Id)
                .ToList();

            // Com 5 candidatos, a probabilidade de a IA escolher SEMPRE
            // o índice 0 em todos os 20 slots é (1/5)^20 ≈ 0.
            // Se alguma escolha não for do índice 0, a IA foi usada.
            bool todasPrimeiroIndice = entradasIa.All(e => e.Escolhido.Id == e.Candidatos[0].Id);
            Assert.False(todasPrimeiroIndice,
                $"Clube IA {i} ({clubeIa.Clube.Nome}) parece ter usado a rota do usuário " +
                "(todas as escolhas são candidato[0]).");

            // Cada entrada de IA deve ter um Escolhido que está entre os Candidatos
            foreach (var entry in entradasIa)
            {
                Assert.Contains(entry.Escolhido, entry.Candidatos);
            }
        }
    }

    // ──────────────────────────────
    // Helpers auxiliares
    // ──────────────────────────────

    /// <summary>
    /// Cria um pool mínimo com jogadores de todas as posições para um clube.
    /// Útil para testes de validação de argumentos.
    /// </summary>
    private static DraftPool CriarPoolMinimo(Clube clubeDono)
    {
        var jogadores = new List<Jogador>();
        int idx = 0;
        foreach (Posicao pos in Enum.GetValues<Posicao>())
        {
            for (int i = 0; i < 20; i++)
            {
                jogadores.Add(CriarJogador(
                    $"pMin_{idx}", $"Jogador {idx}", pos, clubeDono.Id));
                idx++;
            }
        }

        var participantes = new List<ClubeParticipante> { CriarParticipante(clubeDono) };
        return DraftPool.Criar(participantes, jogadores);
    }
}
