using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using FutSimulator.Core;
using FutSimulator.MatchEngine;
using FutSimulator.Season;
using FutSimulator.World;
using Xunit;

namespace FutSimulator.Tests.MatchEngine;

/// <summary>
/// Testes da Tarefa 5.12 — Publicação de Metadados de Decisão para Debug.
/// Cobre os critérios de aceite AC-1 a AC-6:
/// - AC-4: fora do modo debug, <see cref="EventoDePartida.Metadata"/> é null em
///   todos os eventos (zero overhead de alocação) e <c>DecisoesCompletas</c> é null.
/// - AC-2: no modo debug, os eventos de ação carregam as chaves da Utility AI,
///   da Probability Engine e (quando aplicável) da Rules Engine.
/// - AC-3: <c>DecisoesCompletas</c> mapeia tick → candidatos avaliados (só em debug).
/// - AC-5: nenhum metadado contém nome/identidade civil de jogador.
/// Usa a fachada pública <see cref="IMatchEngine"/> e reflexão para tipos
/// internos (RN-06).
/// </summary>
public class T5_12IntegrationTests
{
    private static readonly Assembly MatchEngineAssembly = typeof(BallState).Assembly;

    private static readonly Type RulesEngineType =
        MatchEngineAssembly.GetType("FutSimulator.MatchEngine.RulesEngine")
        ?? throw new InvalidOperationException("RulesEngine not found");

    private static readonly Type MatchStateType =
        MatchEngineAssembly.GetType("FutSimulator.MatchEngine.MatchState")
        ?? throw new InvalidOperationException("MatchState not found");

    private static readonly MethodInfo IniciarPartidaMethod =
        RulesEngineType.GetMethod("IniciarPartida", BindingFlags.Instance | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("RulesEngine.IniciarPartida not found");

    private static readonly MethodInfo ProcessarFaltaMethod =
        RulesEngineType.GetMethod("ProcessarFalta",
            BindingFlags.Instance | BindingFlags.NonPublic,
            new[]
            {
                MatchStateType, typeof(int), typeof(int),
                typeof(AtributosTecnicos), typeof(AtributosFisicos), typeof(AtributosMentais),
                typeof(AtributosTecnicos), typeof(AtributosMentais), typeof(int), typeof(int),
                typeof(IRandomEngine), typeof(AtributosFisicos), typeof(AtributosMentais)
            })
        ?? throw new InvalidOperationException("RulesEngine.ProcessarFalta not found");

    private static readonly MethodInfo VerificarImpedimentoMethod =
        RulesEngineType.GetMethod("VerificarImpedimento",
            BindingFlags.Instance | BindingFlags.NonPublic,
            new[] { MatchStateType, typeof(int), typeof(bool) })
        ?? throw new InvalidOperationException("RulesEngine.VerificarImpedimento not found");

    private static readonly MethodInfo ProcessarSetPiecesMethod =
        RulesEngineType.GetMethod("ProcessarSetPieces", BindingFlags.Instance | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("RulesEngine.ProcessarSetPieces not found");

    private static readonly MethodInfo CriarMatchStateMethod =
        MatchStateType.GetMethod("Criar",
            BindingFlags.Static | BindingFlags.NonPublic,
            new[] { typeof(MatchSetupRequest), typeof(Formacao), typeof(Formacao), typeof(IRandomEngine) })
        ?? throw new InvalidOperationException("MatchState.Criar not found");

    private static readonly PropertyInfo MatchStateJogadoresProp =
        MatchStateType.GetProperty("Jogadores")!;
    private static readonly PropertyInfo MatchStateBolaProp =
        MatchStateType.GetProperty("Bola")!;
    private static readonly PropertyInfo MatchStateEventosProp =
        MatchStateType.GetProperty("EventosTickCorrente")!;

    // ---------------------------------------------------------------
    // Setup
    // ---------------------------------------------------------------

    private static (MatchSetupRequest request, Formacao formMandante, Formacao formVisitante, IRandomEngine random)
        CriarSetupPartida(ulong seed = 12345UL)
    {
        var formacao = Formacao.Criar("4-4-2").Value;

        var titularesMandante = new JogadorId[11];
        for (int i = 0; i < 11; i++)
            titularesMandante[i] = JogadorId.From($"mand_t_{i}");

        var reservasMandante = new JogadorId[9];
        for (int i = 0; i < 9; i++)
            reservasMandante[i] = JogadorId.From($"mand_r_{i}");

        var titularesVisitante = new JogadorId[11];
        for (int i = 0; i < 11; i++)
            titularesVisitante[i] = JogadorId.From($"vis_t_{i}");

        var reservasVisitante = new JogadorId[9];
        for (int i = 0; i < 9; i++)
            reservasVisitante[i] = JogadorId.From($"vis_r_{i}");

        var escMand = Escalacao.Criar(titularesMandante, reservasMandante, titularesMandante[0]).Value;
        var escVis = Escalacao.Criar(titularesVisitante, reservasVisitante, titularesVisitante[0]).Value;

        var request = new MatchSetupRequest(
            MandanteId: ClubeParticipanteId.New(),
            VisitanteId: ClubeParticipanteId.New(),
            EscalacaoMandante: escMand,
            EscalacaoVisitante: escVis,
            TeamIdentityMandante: TeamIdentity.Default,
            TeamIdentityVisitante: TeamIdentity.Default,
            MatchSeed: seed,
            PartidaIndex: 0);

        var random = new RandomEngine(42);

        return (request, formacao, formacao, random);
    }

    private static object CriarRulesEngine(bool modoDebug)
    {
        return modoDebug
            ? Activator.CreateInstance(RulesEngineType, new object[] { true })!
            : Activator.CreateInstance(RulesEngineType)!;
    }

    private static object CriarMatchState()
    {
        var (request, formM, formV, random) = CriarSetupPartida();
        return CriarMatchStateMethod.Invoke(null, new object[] { request, formM, formV, random })!;
    }

    private static void InvokeIniciarPartida(object rulesEngine, object state)
    {
        IniciarPartidaMethod.Invoke(rulesEngine, new[] { state });
    }

    private static bool InvocarFalta(object rulesEngine, object state, int seed)
    {
        var jogadores = (PlayerState[])MatchStateJogadoresProp.GetValue(state)!;
        jogadores[0] = jogadores[0] with { X = 50.0, Y = 34.0 };

        // Parâmetros calibrados para falta quase certa: defensor com força baixa
        // e agressividade altíssima, atacante com drible baixo, pressão máxima
        // e adversários próximos (FoulDetector).
        var tecDef = new AtributosTecnicos(1, 1, 1, 1, 1, 1);
        var fisDef = new AtributosFisicos(1, 1, 1, 1);
        var menDef = new AtributosMentais(1, 1, 1, 99);
        var tecAtk = new AtributosTecnicos(1, 1, 1, 1, 1, 1);
        var menAtk = new AtributosMentais(50, 50, 50, 50);

        return (bool)ProcessarFaltaMethod.Invoke(rulesEngine, new object[]
        {
            state, 0, 11, tecDef, fisDef, menDef, tecAtk, menAtk,
            100, 10, new RandomEngine(seed), null, null
        })!;
    }

    private static List<EventoDePartida> LerEventos(object state)
    {
        return (List<EventoDePartida>)MatchStateEventosProp.GetValue(state)!;
    }

    // ---------------------------------------------------------------
    // AC-4: fora do modo debug, Metadata null em todos os eventos
    // ---------------------------------------------------------------

    [Fact]
    public void SemModoDebug_NenhumEventoComMetadata()
    {
        // Arrange
        IMatchEngine engine = new MatchEngineService();

        // Act & Assert
        for (int seed = 1; seed <= 3; seed++)
        {
            var (request, formM, formV, _) = CriarSetupPartida((ulong)seed);
            var result = engine.ExecutarPartida(
                request, formM, formV, new RandomEngine(seed), new EventBusSpy());

            Assert.NotEmpty(result.Eventos);
            Assert.DoesNotContain(result.Eventos, e => e.Metadata != null);
        }
    }

    // ---------------------------------------------------------------
    // AC-3: fora do modo debug, DecisoesCompletas é null
    // ---------------------------------------------------------------

    [Fact]
    public void SemModoDebug_DecisoesCompletasNulo()
    {
        // Arrange
        IMatchEngine engine = new MatchEngineService();
        var (request, formM, formV, random) = CriarSetupPartida();

        // Act
        var result = engine.ExecutarPartida(request, formM, formV, random, new EventBusSpy());

        // Assert
        Assert.Null(result.DecisoesCompletas);
    }

    // ---------------------------------------------------------------
    // AC-2: modo debug — eventos de ação com chaves da Utility AI,
    //       Probability Engine e Rules Engine
    // ---------------------------------------------------------------

    [Fact]
    public void ModoDebug_EventosDeAcao_ContemChavesUtilityAI_ProbabilityERules()
    {
        // Arrange
        IMatchEngine engine = new MatchEngineService();
        var (request, formM, formV, _) = CriarSetupPartida();

        // Act
        var result = engine.ExecutarPartida(
            request, formM, formV, new RandomEngine(42), new EventBusSpy(), modoDebug: true);

        var eventosAcao = result.Eventos
            .Where(e => e.Tipo is TipoEvento.Passe or TipoEvento.Finalizacao)
            .ToList();

        // Assert
        Assert.NotEmpty(eventosAcao);

        // Utility AI (T5.2): candidatos, ação vencedora, score e fatores
        Assert.Contains(eventosAcao, e => e.Metadata != null
            && e.Metadata.ContainsKey("candidatos")
            && e.Metadata.ContainsKey("acao_escolhida")
            && e.Metadata.ContainsKey("score_vencedor")
            && e.Metadata.ContainsKey("fatores_dominantes")
            && e.Metadata.ContainsKey("atributo_chave"));

        // Probability Engine (T5.4)
        Assert.Contains(eventosAcao, e => e.Metadata != null
            && e.Metadata.ContainsKey("probabilidade_base")
            && e.Metadata.ContainsKey("rolagem_random")
            && e.Metadata.ContainsKey("resultado_probabilidade"));

        // Um mesmo evento de ação carrega os dois conjuntos (decisão + resolução)
        Assert.Contains(eventosAcao, e => e.Metadata != null
            && new[]
            {
                "candidatos", "acao_escolhida", "score_vencedor",
                "fatores_dominantes", "atributo_chave",
                "probabilidade_base", "rolagem_random", "resultado_probabilidade"
            }.All(k => e.Metadata.ContainsKey(k)));
    }

    // ---------------------------------------------------------------
    // AC-3: modo debug — DecisoesCompletas populado e coerente
    // ---------------------------------------------------------------

    [Fact]
    public void ModoDebug_DecisoesCompletas_PopuladoECoerenteComAcaoEscolhida()
    {
        // Arrange
        IMatchEngine engine = new MatchEngineService();
        var (request, formM, formV, _) = CriarSetupPartida();

        // Act
        var result = engine.ExecutarPartida(
            request, formM, formV, new RandomEngine(42), new EventBusSpy(), modoDebug: true);

        // Assert
        Assert.NotNull(result.DecisoesCompletas);
        Assert.NotEmpty(result.DecisoesCompletas!);

        // Coerência: a ação vencedora de um evento de ação está entre os
        // candidatos avaliados no tick correspondente do DecisoesCompletas.
        var evento = result.Eventos.First(e => e.Tipo is TipoEvento.Passe or TipoEvento.Finalizacao
            && e.Metadata != null
            && e.Metadata.ContainsKey("acao_escolhida"));

        Assert.True(result.DecisoesCompletas!.TryGetValue(evento.TimestampTick, out var listaTick),
            $"Tick {evento.TimestampTick} deveria existir em DecisoesCompletas.");
        Assert.NotEmpty(listaTick);

        var acaoEscolhida = (string)evento.Metadata!["acao_escolhida"]!;
        Assert.Contains(listaTick, c => c.Acao.ToString() == acaoEscolhida);

        // Candidatos válidos (score não-negativo e ação definida no enum)
        Assert.All(listaTick, c =>
        {
            Assert.True(c.Score >= 0.0);
            Assert.True(Enum.IsDefined(typeof(TipoAcao), c.Acao));
        });
    }

    // ---------------------------------------------------------------
    // RN-30: determinismo inclui DecisoesCompletas no modo debug
    // ---------------------------------------------------------------

    [Fact]
    public void ModoDebug_MesmaSeed_ProduzMesmasDecisoesCompletas()
    {
        // Arrange
        const ulong matchSeed = 99999UL;
        IMatchEngine engine = new MatchEngineService();

        // Act
        var (request1, formM1, formV1, random1) = CriarSetupPartida(matchSeed);
        var (request2, formM2, formV2, random2) = CriarSetupPartida(matchSeed);

        var result1 = engine.ExecutarPartida(
            request1, formM1, formV1, random1, new EventBusSpy(), modoDebug: true);
        var result2 = engine.ExecutarPartida(
            request2, formM2, formV2, random2, new EventBusSpy(), modoDebug: true);

        // Assert
        Assert.Equal(Normalizar(result1.DecisoesCompletas), Normalizar(result2.DecisoesCompletas));
    }

    private static List<(long Tick, string Detalhe)> Normalizar(
        IReadOnlyDictionary<long, List<AcaoCandidata>>? decisoes)
    {
        // Normaliza para uma estrutura comparável por valor (lista/tupla com
        // string), pois listas são comparadas por referência em Assert.Equal.
        var resultado = new List<(long, string)>();
        if (decisoes is null)
            return resultado;

        foreach (var kvp in decisoes.OrderBy(k => k.Key))
        {
            string detalhe = string.Join("|", kvp.Value
                .Select(c => $"{c.Acao}:{c.Score.ToString("R", System.Globalization.CultureInfo.InvariantCulture)}"));
            resultado.Add((kvp.Key, detalhe));
        }

        return resultado;
    }

    // ---------------------------------------------------------------
    // AC-5: nenhum metadado contém nome/identidade civil (RN-02)
    // ---------------------------------------------------------------

    [Fact]
    public void ModoDebug_MetadataNaoContemNomeNemIdentidadeCivil()
    {
        // Arrange
        IMatchEngine engine = new MatchEngineService();
        var (request, formM, formV, _) = CriarSetupPartida();

        // Act
        var result = engine.ExecutarPartida(
            request, formM, formV, new RandomEngine(42), new EventBusSpy(), modoDebug: true);

        var eventosComMetadata = result.Eventos.Where(e => e.Metadata != null).ToList();

        // Assert
        Assert.NotEmpty(eventosComMetadata);

        foreach (var evento in eventosComMetadata)
        {
            Assert.DoesNotContain(evento.Metadata!.Keys,
                k => k.Contains("nome", StringComparison.OrdinalIgnoreCase));
            Assert.DoesNotContain(evento.Metadata.Keys,
                k => k.Contains("overall", StringComparison.OrdinalIgnoreCase));

            foreach (var valor in evento.Metadata.Values)
                Assert.False(valor is Jogador,
                    "Metadado não pode expor uma entidade Jogador (RN-02/RN-05).");
        }

        // Identificadores de jogador em eventos/metadata são sempre JogadorId
        // técnico (nunca nomes civis — RN-02/RN-05).
        Assert.All(result.Eventos.Where(e => e.AutorId.HasValue || e.AlvoId.HasValue), e =>
        {
            Assert.True(e.AutorId is null or JogadorId);
            Assert.True(e.AlvoId is null or JogadorId);
        });
    }

    // ---------------------------------------------------------------
    // AC-2 (Rules Engine): motivo_falta e gravidade_cartao no modo debug
    // ---------------------------------------------------------------

    [Fact]
    public void RulesEngine_ModoDebug_FaltaECartao_ContemChaves()
    {
        // Arrange: parâmetros calibrados para falta quase certa (prob ≈ 1.0)
        bool achouFaltaComMetadata = false;
        bool achouCartaoComMetadata = false;

        // Act: loop determinístico de seeds até surgir falta e cartão
        for (int seed = 1; seed <= 100 && !(achouFaltaComMetadata && achouCartaoComMetadata); seed++)
        {
            var rules = CriarRulesEngine(modoDebug: true);
            var state = CriarMatchState();
            InvokeIniciarPartida(rules, state);

            Assert.True(InvocarFalta(rules, state, seed), "Falta deveria ser marcada (prob ≈ 1.0).");

            var eventos = LerEventos(state);
            var faltaEv = eventos.First(e => e.Tipo == TipoEvento.Falta);

            Assert.NotNull(faltaEv.Metadata);
            Assert.True(faltaEv.Metadata!.ContainsKey("motivo_falta"));
            Assert.Contains(faltaEv.Metadata["motivo_falta"],
                new[] { "carga_brusca", "falta_para_impedir_contra_ataque", "desarme_irregular" });
            achouFaltaComMetadata = true;

            var cartaoEv = eventos.FirstOrDefault(e =>
                e.Tipo is TipoEvento.CartaoAmarelo or TipoEvento.CartaoVermelho);
            if (cartaoEv != default)
            {
                Assert.NotNull(cartaoEv.Metadata);
                Assert.True(cartaoEv.Metadata!.ContainsKey("gravidade_cartao"));
                achouCartaoComMetadata = true;
            }
        }

        // Assert
        Assert.True(achouFaltaComMetadata, "Nenhuma execução marcou falta — tuning quebrado?");
        Assert.True(achouCartaoComMetadata,
            "Nenhum cartão em 100 seeds com agressividade 99 — tuning quebrado?");
    }

    // ---------------------------------------------------------------
    // AC-2 (Rules Engine): distancia_impedimento no modo debug
    // ---------------------------------------------------------------

    [Fact]
    public void RulesEngine_ModoDebug_Impedimento_ContemDistancia()
    {
        // Arrange: cenário de impedimento determinístico (sem RNG)
        var rules = CriarRulesEngine(modoDebug: true);
        var state = CriarMatchState();
        InvokeIniciarPartida(rules, state);

        var jogadores = (PlayerState[])MatchStateJogadoresProp.GetValue(state)!;

        // Receptor mandante (índice 3) avançado no campo adversário
        jogadores[3] = jogadores[3] with { X = 70.0, Y = 34.0 };

        // Linha defensiva visitante inteira em X=40
        for (int i = 11; i <= 21; i++)
            jogadores[i] = jogadores[i] with { X = 40.0, Y = 34.0 };

        // Bola em X=45: linha de impedimento = max(bola, 2º último defensor) = 45
        MatchStateBolaProp.SetValue(state, new BallState(45, 34, 0, 0, false, null));

        // Act
        bool impedido = (bool)VerificarImpedimentoMethod.Invoke(rules, new object[] { state, 3, false })!;

        // Assert
        Assert.True(impedido, "Atacante em X=70 com defesa em X=40 deveria estar impedido.");

        var eventos = LerEventos(state);
        var impedimentoEv = eventos.First(e => e.Tipo == TipoEvento.Impedimento);

        Assert.NotNull(impedimentoEv.Metadata);
        Assert.True(impedimentoEv.Metadata!.ContainsKey("distancia_impedimento"));
        Assert.Equal(25.0, Convert.ToDouble(impedimentoEv.Metadata["distancia_impedimento"]));
    }

    // ---------------------------------------------------------------
    // AC-2 (Rules Engine): tipo_reinicio no modo debug
    // ---------------------------------------------------------------

    [Fact]
    public void RulesEngine_ModoDebug_SetPiece_ContemTipoReinicio()
    {
        // Arrange: bola sai pela linha lateral inferior → lateral
        var rules = CriarRulesEngine(modoDebug: true);
        var state = CriarMatchState();
        InvokeIniciarPartida(rules, state);

        MatchStateBolaProp.SetValue(state,
            new BallState(50, -5, 0, 0, false, JogadorId.From("vis_t_3")));

        // Act
        ProcessarSetPiecesMethod.Invoke(rules, new object[] { state });

        // Assert
        var eventos = LerEventos(state);
        var lateralEv = eventos.First(e => e.Tipo == TipoEvento.Lateral);

        Assert.NotNull(lateralEv.Metadata);
        Assert.True(lateralEv.Metadata!.ContainsKey("tipo_reinicio"));
        Assert.Equal("lateral", lateralEv.Metadata["tipo_reinicio"]);
    }

    // ---------------------------------------------------------------
    // AC-4 (Rules Engine): fora do modo debug, eventos da Rules sem metadata
    // ---------------------------------------------------------------

    [Fact]
    public void RulesEngine_SemModoDebug_EventosDaRulesSemMetadata()
    {
        // --- Falta (prob ≈ 1.0) sem modo debug ---
        var rules = CriarRulesEngine(modoDebug: false);
        var state = CriarMatchState();
        InvokeIniciarPartida(rules, state);

        Assert.True(InvocarFalta(rules, state, seed: 1));
        Assert.Null(LerEventos(state).First(e => e.Tipo == TipoEvento.Falta).Metadata);

        // --- Impedimento sem modo debug ---
        var rules2 = CriarRulesEngine(modoDebug: false);
        var state2 = CriarMatchState();
        InvokeIniciarPartida(rules2, state2);

        var jogadores = (PlayerState[])MatchStateJogadoresProp.GetValue(state2)!;
        jogadores[3] = jogadores[3] with { X = 70.0, Y = 34.0 };
        for (int i = 11; i <= 21; i++)
            jogadores[i] = jogadores[i] with { X = 40.0, Y = 34.0 };
        MatchStateBolaProp.SetValue(state2, new BallState(45, 34, 0, 0, false, null));

        Assert.True((bool)VerificarImpedimentoMethod.Invoke(rules2, new object[] { state2, 3, false })!);
        Assert.Null(LerEventos(state2).First(e => e.Tipo == TipoEvento.Impedimento).Metadata);

        // --- Set piece sem modo debug ---
        var rules3 = CriarRulesEngine(modoDebug: false);
        var state3 = CriarMatchState();
        InvokeIniciarPartida(rules3, state3);

        MatchStateBolaProp.SetValue(state3,
            new BallState(50, -5, 0, 0, false, JogadorId.From("vis_t_3")));
        ProcessarSetPiecesMethod.Invoke(rules3, new object[] { state3 });

        Assert.Null(LerEventos(state3).First(e => e.Tipo == TipoEvento.Lateral).Metadata);
    }
}
