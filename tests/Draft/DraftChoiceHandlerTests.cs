using FutSimulator.Core;
using FutSimulator.Draft;
using FutSimulator.Season;
using FutSimulator.World;

namespace FutSimulator.Tests.Draft;

public class DraftChoiceHandlerTests
{
    // ──────────────────────────────
    // Helpers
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

    private static ClubeParticipante CriarParticipante(Clube clube)
    {
        return new ClubeParticipante(clube, Formacao.Criar("4-4-2").Value);
    }

    /// <summary>
    /// Cria um pool de Draft que contém exatamente os jogadores informados.
    /// </summary>
    private static DraftPool CriarPool(Clube clubeDono, IReadOnlyList<Jogador> jogadores)
    {
        var participantes = new List<ClubeParticipante>
        {
            CriarParticipante(clubeDono),
        };
        return DraftPool.Criar(participantes, jogadores.ToList());
    }

    /// <summary>
    /// Cria 5 candidatos para um slot, todos com a posição e clubeOrigem informados.
    /// </summary>
    private static IReadOnlyList<Jogador> CriarCandidatos(Posicao posicao, ClubeId clubeOrigem)
    {
        return Enumerable.Range(0, 5)
            .Select(i => CriarJogador(
                $"cand_{posicao}_{i}", $"Candidato {posicao} {i}", posicao, clubeOrigem))
            .ToList()
            .AsReadOnly();
    }

    /// <summary>
    /// Cria um cenário completo para testes: clube, participante, pool e candidatos.
    /// </summary>
    private static (Clube clube, ClubeParticipante participante, DraftPool pool, IReadOnlyList<Jogador> candidatos)
        CriarCenario(Posicao posicao = Posicao.Goleiro)
    {
        var clube = CriarClube("cChoice", "Choice FC");
        var participante = CriarParticipante(clube);
        var candidatos = CriarCandidatos(posicao, clube.Id);
        var pool = CriarPool(clube, candidatos);
        return (clube, participante, pool, candidatos);
    }

    // ──────────────────────────────
    // EscolherParaUsuario — índice válido
    // ──────────────────────────────

    [Fact]
    public void EscolherParaUsuario_IndiceValido_RetornaSuccessComOJogadorEscolhido()
    {
        var (clube, participante, pool, candidatos) = CriarCenario();
        var tracker = new DraftPoolTracker(pool);
        var handler = new DraftChoiceHandler();
        var slot = new SlotSorteio(0, Posicao.Goleiro, candidatos);

        var result = handler.EscolherParaUsuario(participante, slot, 2, tracker);

        Assert.True(result.IsSuccess);
        Assert.Equal(candidatos[2].Id, result.Value.Escolhido.Id);
    }

    [Fact]
    public void EscolherParaUsuario_IndiceZero_RetornaPrimeiroCandidato()
    {
        var (clube, participante, pool, candidatos) = CriarCenario();
        var tracker = new DraftPoolTracker(pool);
        var handler = new DraftChoiceHandler();
        var slot = new SlotSorteio(0, Posicao.Goleiro, candidatos);

        var result = handler.EscolherParaUsuario(participante, slot, 0, tracker);

        Assert.True(result.IsSuccess);
        Assert.Equal(candidatos[0].Id, result.Value.Escolhido.Id);
    }

    [Fact]
    public void EscolherParaUsuario_IndiceQuatro_RetornaUltimoCandidato()
    {
        var (clube, participante, pool, candidatos) = CriarCenario();
        var tracker = new DraftPoolTracker(pool);
        var handler = new DraftChoiceHandler();
        var slot = new SlotSorteio(0, Posicao.Goleiro, candidatos);

        var result = handler.EscolherParaUsuario(participante, slot, 4, tracker);

        Assert.True(result.IsSuccess);
        Assert.Equal(candidatos[4].Id, result.Value.Escolhido.Id);
    }

    // ──────────────────────────────
    // EscolherParaUsuario — índice inválido
    // ──────────────────────────────

    [Fact]
    public void EscolherParaUsuario_IndiceInvalido_MenorQueZero_RetornaFailure()
    {
        var (clube, participante, pool, candidatos) = CriarCenario();
        var tracker = new DraftPoolTracker(pool);
        var handler = new DraftChoiceHandler();
        var slot = new SlotSorteio(0, Posicao.Goleiro, candidatos);

        var result = handler.EscolherParaUsuario(participante, slot, -1, tracker);

        Assert.True(result.IsFailure);
        Assert.Equal("INDICE_INVALIDO", result.Error.Code);
    }

    [Fact]
    public void EscolherParaUsuario_IndiceInvalido_MaiorQueQuatro_RetornaFailure()
    {
        var (clube, participante, pool, candidatos) = CriarCenario();
        var tracker = new DraftPoolTracker(pool);
        var handler = new DraftChoiceHandler();
        var slot = new SlotSorteio(0, Posicao.Goleiro, candidatos);

        var result = handler.EscolherParaUsuario(participante, slot, 5, tracker);

        Assert.True(result.IsFailure);
        Assert.Equal("INDICE_INVALIDO", result.Error.Code);
    }

    // ──────────────────────────────
    // EscolherParaUsuario — null validation
    // ──────────────────────────────

    [Fact]
    public void EscolherParaUsuario_ClubeNulo_RetornaFailure()
    {
        var (clube, participante, pool, candidatos) = CriarCenario();
        var tracker = new DraftPoolTracker(pool);
        var handler = new DraftChoiceHandler();
        var slot = new SlotSorteio(0, Posicao.Goleiro, candidatos);

        var result = handler.EscolherParaUsuario(null!, slot, 0, tracker);

        Assert.True(result.IsFailure);
        Assert.Equal("NULL_CLUBE", result.Error.Code);
    }

    [Fact]
    public void EscolherParaUsuario_TrackerNulo_RetornaFailure()
    {
        var (clube, participante, pool, candidatos) = CriarCenario();
        var handler = new DraftChoiceHandler();
        var slot = new SlotSorteio(0, Posicao.Goleiro, candidatos);

        var result = handler.EscolherParaUsuario(participante, slot, 0, null!);

        Assert.True(result.IsFailure);
        Assert.Equal("NULL_TRACKER", result.Error.Code);
    }

    // ──────────────────────────────
    // EscolherParaUsuario — jogador já selecionado
    // ──────────────────────────────

    [Fact]
    public void EscolherParaUsuario_JaSelecionado_RetornaFailure()
    {
        var (clube, participante, pool, candidatos) = CriarCenario();
        var tracker = new DraftPoolTracker(pool);
        var handler = new DraftChoiceHandler();
        var slot = new SlotSorteio(0, Posicao.Goleiro, candidatos);

        // Primeira escolha — deve funcionar
        var primeiroResult = handler.EscolherParaUsuario(participante, slot, 0, tracker);
        Assert.True(primeiroResult.IsSuccess);

        // Tentar escolher o mesmo jogador novamente (mesmo slot, mesmo candidato)
        var segundoResult = handler.EscolherParaUsuario(participante, slot, 0, tracker);

        Assert.True(segundoResult.IsFailure);
        Assert.Equal("JOGADOR_JA_SELECIONADO", segundoResult.Error.Code);
    }

    [Fact]
    public void EscolherParaUsuario_JogadorJaSelecionadoPorOutroSlot_RetornaFailure()
    {
        var (clube, participante, pool, candidatos) = CriarCenario();
        var tracker = new DraftPoolTracker(pool);
        var handler = new DraftChoiceHandler();

        // Slot 0: escolhe candidato 0
        var slot0 = new SlotSorteio(0, Posicao.Goleiro, candidatos);
        var result0 = handler.EscolherParaUsuario(participante, slot0, 0, tracker);
        Assert.True(result0.IsSuccess);

        // Slot 1: tenta escolher o mesmo candidato (que agora está indisponível)
        var slot1 = new SlotSorteio(1, Posicao.Goleiro, candidatos);
        var result1 = handler.EscolherParaUsuario(participante, slot1, 0, tracker);

        Assert.True(result1.IsFailure);
        Assert.Equal("JOGADOR_JA_SELECIONADO", result1.Error.Code);
    }

    // ──────────────────────────────
    // EscolherParaIA — validação básica
    // ──────────────────────────────

    [Fact]
    public void EscolherParaIA_ClubeNulo_RetornaFailure()
    {
        var (clube, participante, pool, candidatos) = CriarCenario();
        var tracker = new DraftPoolTracker(pool);
        var handler = new DraftChoiceHandler();
        var slot = new SlotSorteio(0, Posicao.Goleiro, candidatos);
        var engine = new RandomEngine(42);

        var result = handler.EscolherParaIA(null!, slot, engine, tracker);

        Assert.True(result.IsFailure);
        Assert.Equal("NULL_CLUBE", result.Error.Code);
    }

    [Fact]
    public void EscolherParaIA_EngineNula_RetornaFailure()
    {
        var (clube, participante, pool, candidatos) = CriarCenario();
        var tracker = new DraftPoolTracker(pool);
        var handler = new DraftChoiceHandler();
        var slot = new SlotSorteio(0, Posicao.Goleiro, candidatos);

        var result = handler.EscolherParaIA(participante, slot, null!, tracker);

        Assert.True(result.IsFailure);
        Assert.Equal("NULL_ENGINE", result.Error.Code);
    }

    [Fact]
    public void EscolherParaIA_TrackerNulo_RetornaFailure()
    {
        var (clube, participante, pool, candidatos) = CriarCenario();
        var handler = new DraftChoiceHandler();
        var slot = new SlotSorteio(0, Posicao.Goleiro, candidatos);
        var engine = new RandomEngine(42);

        var result = handler.EscolherParaIA(participante, slot, engine, null!);

        Assert.True(result.IsFailure);
        Assert.Equal("NULL_TRACKER", result.Error.Code);
    }

    // ──────────────────────────────
    // EscolherParaIA — sub-stream derivation (RN-16, RN-29)
    // ──────────────────────────────

    [Fact]
    public void EscolherParaIA_EscolhaAleatoria_UsaRandomEngineComSubStream()
    {
        var clube = CriarClube("cIASub", "IA Sub");
        var participante = CriarParticipante(clube);
        var candidatos = CriarCandidatos(Posicao.Goleiro, clube.Id);
        var pool = CriarPool(clube, candidatos);
        var tracker = new DraftPoolTracker(pool);
        var handler = new DraftChoiceHandler();
        var engine = new RandomEngine(12345);
        var slot = new SlotSorteio(0, Posicao.Goleiro, candidatos);

        var result = handler.EscolherParaIA(participante, slot, engine, tracker);

        Assert.True(result.IsSuccess);

        // Replay: deriva sub-stream independente com mesmo seed e contexto
        // Deve produzir o mesmo índice → mesmo jogador escolhido
        var engineReplay = new RandomEngine(12345);
        var subEngine = engineReplay.Derive($"draft_ia_choice_{clube.Id}_{0}");
        var indiceEsperado = subEngine.NextInt(0, 5);

        Assert.Equal(candidatos[indiceEsperado].Id, result.Value.Escolhido.Id);
    }

    [Fact]
    public void EscolherParaIA_SubStreamDependeDoClubeId()
    {
        var clubeA = CriarClube("cSubA", "Clube A");
        var clubeB = CriarClube("cSubB", "Clube B");
        var participanteA = CriarParticipante(clubeA);
        var participanteB = CriarParticipante(clubeB);

        // Mesmo seed, mesmo slot index, clubes diferentes → resultados diferentes
        var candidatosA = CriarCandidatos(Posicao.Goleiro, clubeA.Id);
        var candidatosB = CriarCandidatos(Posicao.Zagueiro, clubeB.Id);

        var todosJogadores = candidatosA.Concat(candidatosB).ToList();
        var participantes = new List<ClubeParticipante> { participanteA, participanteB };
        var poolCompleto = DraftPool.Criar(participantes, todosJogadores);

        var trackerA = new DraftPoolTracker(poolCompleto);
        var trackerB = new DraftPoolTracker(poolCompleto);
        var handler = new DraftChoiceHandler();
        var engineA = new RandomEngine(777);
        var engineB = new RandomEngine(777);

        var slotA = new SlotSorteio(0, Posicao.Goleiro, candidatosA);
        var slotB = new SlotSorteio(0, Posicao.Zagueiro, candidatosB);

        var resultA = handler.EscolherParaIA(participanteA, slotA, engineA, trackerA);
        var resultB = handler.EscolherParaIA(participanteB, slotB, engineB, trackerB);

        Assert.True(resultA.IsSuccess);
        Assert.True(resultB.IsSuccess);

        // Sub-streams derivam de clubes diferentes → resultados tendem a diferir
        // (com 5 candidatos cada, a chance de coincidência no índice é 1/5)
        var engineReplayA = new RandomEngine(777);
        var indiceA = engineReplayA.Derive($"draft_ia_choice_{clubeA.Id}_{0}").NextInt(0, 5);

        var engineReplayB = new RandomEngine(777);
        var indiceB = engineReplayB.Derive($"draft_ia_choice_{clubeB.Id}_{0}").NextInt(0, 5);

        // O índice pode coincidir (1/5), mas os jogadores são de posições diferentes
        Assert.Equal(candidatosA[indiceA].Id, resultA.Value.Escolhido.Id);
        Assert.Equal(candidatosB[indiceB].Id, resultB.Value.Escolhido.Id);
    }

    // ──────────────────────────────
    // EscolherParaIA — escolha puramente aleatória (RN-16)
    // ──────────────────────────────

    [Fact]
    public void EscolherParaIA_EscolhaPuramenteAleatoria_NaoConsultaAtributos()
    {
        // RN-16: a escolha da IA é puramente aleatória — não consulta atributos,
        // posição, overall ou qualquer outro dado do jogador.
        // Este teste verifica que a escolha depende exclusivamente do resultado
        // do NextInt da RandomEngine, e não de características dos jogadores.

        var clube = CriarClube("cPure", "Pure IA");
        var participante = CriarParticipante(clube);
        var candidatos = CriarCandidatos(Posicao.Meia, clube.Id);
        var pool = CriarPool(clube, candidatos);
        var handler = new DraftChoiceHandler();

        // Usa seed fixo — o resultado é deterministico
        var engine = new RandomEngine(42);
        var tracker = new DraftPoolTracker(pool);
        var slot = new SlotSorteio(0, Posicao.Meia, candidatos);

        var result = handler.EscolherParaIA(participante, slot, engine, tracker);

        Assert.True(result.IsSuccess);

        // Verifica que o escolhido é exatamente o que o NextInt determinou
        var engineVerif = new RandomEngine(42);
        var subEngine = engineVerif.Derive($"draft_ia_choice_{clube.Id}_{0}");
        var indiceEsperado = subEngine.NextInt(0, 5);

        Assert.Equal(candidatos[indiceEsperado].Id, result.Value.Escolhido.Id);
        // Se a escolha fosse baseada em atributos, o resultado seria diferente
        // do que o NextInt puro determina. Como são iguais, a escolha é puramente
        // aleatória baseada no índice.
    }

    // ──────────────────────────────
    // EscolherParaIA — determinismo (RN-30)
    // ──────────────────────────────

    [Fact]
    public void EscolherParaIA_MesmoSeed_MesmaEscolha_Determinismo()
    {
        var clube = CriarClube("cDet", "Determinismo");
        var participante = CriarParticipante(clube);
        var candidatos = CriarCandidatos(Posicao.Goleiro, clube.Id);
        var pool = CriarPool(clube, candidatos);
        var handler = new DraftChoiceHandler();
        var slot = new SlotSorteio(0, Posicao.Goleiro, candidatos);

        var tracker1 = new DraftPoolTracker(pool);
        var tracker2 = new DraftPoolTracker(pool);

        var result1 = handler.EscolherParaIA(participante, slot, new RandomEngine(42), tracker1);
        var result2 = handler.EscolherParaIA(participante, slot, new RandomEngine(42), tracker2);

        Assert.True(result1.IsSuccess);
        Assert.True(result2.IsSuccess);
        Assert.Equal(result1.Value.Escolhido.Id, result2.Value.Escolhido.Id);
    }

    [Fact]
    public void EscolherParaIA_SeedDiferente_EscolhaDiferente()
    {
        var clube = CriarClube("cSeedDiff", "Seed Diff");
        var participante = CriarParticipante(clube);
        var candidatos = CriarCandidatos(Posicao.Goleiro, clube.Id);
        var pool = CriarPool(clube, candidatos);
        var handler = new DraftChoiceHandler();
        var slot = new SlotSorteio(0, Posicao.Goleiro, candidatos);

        // Executa com 10 seeds diferentes
        var escolhas = new HashSet<JogadorId>();
        for (int seed = 0; seed < 10; seed++)
        {
            var tracker = new DraftPoolTracker(pool);
            var result = handler.EscolherParaIA(participante, slot, new RandomEngine(seed), tracker);
            Assert.True(result.IsSuccess);
            escolhas.Add(result.Value.Escolhido.Id);
        }

        // Com 5 candidatos, a chance de 10 seeds produzirem o MESMO jogador é (1/5)^9 ≈ 0.00005%
        Assert.True(escolhas.Count > 1,
            "Seeds diferentes deveriam produzir pelo menos 2 escolhas diferentes.");
    }

    // ──────────────────────────────
    // EscolherParaIA — jogador já selecionado
    // ──────────────────────────────

    [Fact]
    public void EscolherParaIA_JogadorJaSelecionado_RetornaFailure()
    {
        var (clube, participante, pool, candidatos) = CriarCenario();
        var tracker = new DraftPoolTracker(pool);
        var handler = new DraftChoiceHandler();
        var engine = new RandomEngine(42);
        var slot = new SlotSorteio(0, Posicao.Goleiro, candidatos);

        // Primeira escolha — deve funcionar
        var result1 = handler.EscolherParaIA(participante, slot, engine, tracker);
        Assert.True(result1.IsSuccess);

        // Segunda escolha — o jogador sorteado pode já ter sido selecionado
        // Para garantir o cenário, forçamos a seleção manual do jogador que será sorteado
        var engine2 = new RandomEngine(42);
        var subEngine2 = engine2.Derive($"draft_ia_choice_{clube.Id}_{0}");
        var indice = subEngine2.NextInt(0, 5);
        var jogadorSorteado = candidatos[indice];

        // O jogador já foi selecionado no result1
        Assert.Equal(jogadorSorteado.Id, result1.Value.Escolhido.Id);

        // Tentar selecionar novamente deve falhar
        var result2 = handler.EscolherParaIA(participante, slot, new RandomEngine(42), tracker);
        Assert.True(result2.IsFailure);
        Assert.Equal("JOGADOR_JA_SELECIONADO", result2.Error.Code);
    }

    // ──────────────────────────────
    // EscolherParaUsuario — log entry
    // ──────────────────────────────

    [Fact]
    public void EscolherParaUsuario_RegistraLogEntry_ComDadosCorretos()
    {
        var (clube, participante, pool, candidatos) = CriarCenario();
        var tracker = new DraftPoolTracker(pool);
        var handler = new DraftChoiceHandler();
        var slot = new SlotSorteio(2, Posicao.LateralDireito, candidatos);

        var result = handler.EscolherParaUsuario(participante, slot, 1, tracker);

        Assert.True(result.IsSuccess);
        var entry = result.Value;

        Assert.Equal(participante.Id, entry.ClubeId);
        Assert.Equal(2, entry.SlotIndex);
        Assert.Equal(Posicao.LateralDireito, entry.Posicao);
        Assert.Equal(5, entry.Candidatos.Count);
        Assert.Equal(candidatos[1].Id, entry.Escolhido.Id);
        Assert.Equal(4, entry.Rejeitados.Count);
        Assert.DoesNotContain(entry.Rejeitados, j => j.Id == entry.Escolhido.Id);
    }

    [Fact]
    public void EscolherParaUsuario_RegistraRejeitadosCorretamente()
    {
        var (clube, participante, pool, candidatos) = CriarCenario();
        var tracker = new DraftPoolTracker(pool);
        var handler = new DraftChoiceHandler();
        var slot = new SlotSorteio(0, Posicao.Goleiro, candidatos);

        var result = handler.EscolherParaUsuario(participante, slot, 3, tracker);

        Assert.True(result.IsSuccess);
        var entry = result.Value;

        // Rejeitados = todos os candidatos exceto o escolhido
        Assert.Equal(4, entry.Rejeitados.Count);
        Assert.DoesNotContain(entry.Rejeitados, j => j.Id == candidatos[3].Id);
        Assert.Contains(entry.Rejeitados, j => j.Id == candidatos[0].Id);
        Assert.Contains(entry.Rejeitados, j => j.Id == candidatos[1].Id);
        Assert.Contains(entry.Rejeitados, j => j.Id == candidatos[2].Id);
        Assert.Contains(entry.Rejeitados, j => j.Id == candidatos[4].Id);
    }

    // ──────────────────────────────
    // EscolherParaIA — log entry
    // ──────────────────────────────

    [Fact]
    public void EscolherParaIA_RegistraLogEntry_ComDadosCorretos()
    {
        var clube = CriarClube("cIALog", "IA Log");
        var participante = CriarParticipante(clube);
        var candidatos = CriarCandidatos(Posicao.Zagueiro, clube.Id);
        var pool = CriarPool(clube, candidatos);
        var tracker = new DraftPoolTracker(pool);
        var handler = new DraftChoiceHandler();
        var engine = new RandomEngine(999);
        var slot = new SlotSorteio(5, Posicao.Zagueiro, candidatos);

        var result = handler.EscolherParaIA(participante, slot, engine, tracker);

        Assert.True(result.IsSuccess);
        var entry = result.Value;

        Assert.Equal(participante.Id, entry.ClubeId);
        Assert.Equal(5, entry.SlotIndex);
        Assert.Equal(Posicao.Zagueiro, entry.Posicao);
        Assert.Equal(5, entry.Candidatos.Count);
        Assert.Contains(entry.Escolhido, slot.Candidatos);
        Assert.Equal(4, entry.Rejeitados.Count);
        Assert.DoesNotContain(entry.Rejeitados, j => j.Id == entry.Escolhido.Id);
    }

    [Fact]
    public void EscolherParaIA_RegistraRejeitadosCorretamente()
    {
        var clube = CriarClube("cIARej", "IA Rej");
        var participante = CriarParticipante(clube);
        var candidatos = CriarCandidatos(Posicao.CentroAvante, clube.Id);
        var pool = CriarPool(clube, candidatos);
        var tracker = new DraftPoolTracker(pool);
        var handler = new DraftChoiceHandler();
        var engine = new RandomEngine(555);
        var slot = new SlotSorteio(0, Posicao.CentroAvante, candidatos);

        var result = handler.EscolherParaIA(participante, slot, engine, tracker);

        Assert.True(result.IsSuccess);
        var entry = result.Value;

        Assert.Equal(4, entry.Rejeitados.Count);
        // O escolhido não deve estar entre os rejeitados
        Assert.DoesNotContain(entry.Rejeitados, j => j.Id == entry.Escolhido.Id);
        // Todos os rejeitados devem estar entre os candidatos originais
        Assert.All(entry.Rejeitados, j =>
            Assert.Contains(j.Id, candidatos.Select(c => c.Id)));
    }

    // ──────────────────────────────
    // EscolherParaIA — jogador removido do pool (RN-19)
    // ──────────────────────────────

    [Fact]
    public void EscolherParaIA_RemoveJogadorDoPool()
    {
        var (clube, participante, pool, candidatos) = CriarCenario();
        var tracker = new DraftPoolTracker(pool);
        var handler = new DraftChoiceHandler();
        var engine = new RandomEngine(42);
        var slot = new SlotSorteio(0, Posicao.Goleiro, candidatos);

        Assert.Equal(5, tracker.Disponiveis);

        handler.EscolherParaIA(participante, slot, engine, tracker);

        Assert.Equal(4, tracker.Disponiveis);
    }

    [Fact]
    public void EscolherParaUsuario_RemoveJogadorDoPool()
    {
        var (clube, participante, pool, candidatos) = CriarCenario();
        var tracker = new DraftPoolTracker(pool);
        var handler = new DraftChoiceHandler();
        var slot = new SlotSorteio(0, Posicao.Goleiro, candidatos);

        Assert.Equal(5, tracker.Disponiveis);

        handler.EscolherParaUsuario(participante, slot, 0, tracker);

        Assert.Equal(4, tracker.Disponiveis);
    }
}
