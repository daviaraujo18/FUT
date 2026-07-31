using System;
using System.Linq;
using System.Reflection;
using FutSimulator.Core;
using FutSimulator.MatchEngine;
using FutSimulator.Season;
using FutSimulator.World;
using Xunit;

namespace FutSimulator.Tests.MatchEngine;

/// <summary>
/// Testes de integração da Tarefa 5.11 — a Match Engine completa:
/// Utility AI (T5.1-T5.3) no lugar do PlaceholderDecisionSystem, resolução
/// de ações via ProbabilityEngine (T5.4), fadiga (T5.10) e as Rules
/// (FoulDetector/CardSystem/OffsideDetector/SetPieceResolver/PenaltyResolver/
/// KnockoutRulesHandler) no fluxo do tick loop.
/// Usa exclusivamente a fachada pública <see cref="IMatchEngine"/> e reflexão
/// para os tipos internos (RN-06).
/// </summary>
public class T5_11IntegrationTests
{
    private static readonly Assembly MatchEngineAssembly = typeof(BallState).Assembly;

    // ---------------------------------------------------------------
    // Setup
    // ---------------------------------------------------------------

    private static (MatchSetupRequest request, Formacao formMandante, Formacao formVisitante, IRandomEngine random)
        CriarSetupPartida(ulong seed = 12345UL)
    {
        var formResult = Formacao.Criar("4-4-2");
        Assert.True(formResult.IsSuccess);

        var formacao = formResult.Value;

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

        var escMand = Escalacao.Criar(titularesMandante, reservasMandante, titularesMandante[0]);
        var escVis = Escalacao.Criar(titularesVisitante, reservasVisitante, titularesVisitante[0]);

        Assert.True(escMand.IsSuccess);
        Assert.True(escVis.IsSuccess);

        var request = new MatchSetupRequest(
            MandanteId: ClubeParticipanteId.New(),
            VisitanteId: ClubeParticipanteId.New(),
            EscalacaoMandante: escMand.Value,
            EscalacaoVisitante: escVis.Value,
            TeamIdentityMandante: TeamIdentity.Default,
            TeamIdentityVisitante: TeamIdentity.Default,
            MatchSeed: seed,
            PartidaIndex: 0);

        var random = new RandomEngine(42);

        return (request, formacao, formacao, random);
    }

    // ---------------------------------------------------------------
    // AC: partida completa roda do início ao fim sem crash
    // ---------------------------------------------------------------

    [Fact]
    public void ExecutarPartida_UtilityAI_ProbabilityEngine_Rules_NaoLancaExcecao()
    {
        // Arrange
        IMatchEngine engine = new MatchEngineService();
        var (request, formM, formV, random) = CriarSetupPartida();

        // Act
        var exception = Record.Exception(() =>
            engine.ExecutarPartida(request, formM, formV, random, new EventBusSpy()));

        // Assert
        Assert.Null(exception);
    }

    // ---------------------------------------------------------------
    // AC: gols são gerados (verificável via log)
    // ---------------------------------------------------------------

    [Fact]
    public void ExecutarPartida_UtilityAI_GolsSaoGerados()
    {
        // Arrange
        IMatchEngine engine = new MatchEngineService();

        // Act
        bool viuGol = false;
        for (int seed = 1; seed <= 30; seed++)
        {
            var (request, formM, formV, _) = CriarSetupPartida((ulong)seed);
            var result = engine.ExecutarPartida(
                request, formM, formV, new RandomEngine(seed), new EventBusSpy());

            if (result.Eventos.Any(e => e.Tipo == TipoEvento.Gol))
            {
                viuGol = true;
                break;
            }
        }

        // Assert
        Assert.True(viuGol,
            "Nenhuma das 30 execuções gerou gol — Utility AI + Probability Engine deveriam produzir gols.");
    }

    // ---------------------------------------------------------------
    // AC: eventos publicados contêm metadados quando modoDebug=true
    // ---------------------------------------------------------------

    [Fact]
    public void ExecutarPartida_ModoDebug_EventosContemMetadadosDeDecisaoEResolucao()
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

        // Metadados da Utility AI (T5.2) — prova que a Utility AI dirigiu a ação
        Assert.Contains(eventosAcao, e => e.Metadata != null
            && e.Metadata.ContainsKey("acao_escolhida")
            && e.Metadata.ContainsKey("score_vencedor")
            && e.Metadata.ContainsKey("candidatos"));

        // Metadados da Probability Engine (T5.4)
        Assert.Contains(eventosAcao, e => e.Metadata != null
            && e.Metadata.ContainsKey("probabilidade_base")
            && e.Metadata.ContainsKey("rolagem_random")
            && e.Metadata.ContainsKey("resultado_probabilidade"));
    }

    // ---------------------------------------------------------------
    // AC: determinismo (RN-30) com a Match Engine completa
    // ---------------------------------------------------------------

    [Fact]
    public void ExecutarPartida_UtilityAI_MesmaSeed_ProduzMesmoResultado()
    {
        // Arrange
        const ulong matchSeed = 99999UL;
        IMatchEngine engine = new MatchEngineService();

        // Act
        var (request1, formM1, formV1, random1) = CriarSetupPartida(matchSeed);
        var (request2, formM2, formV2, random2) = CriarSetupPartida(matchSeed);

        var result1 = engine.ExecutarPartida(request1, formM1, formV1, random1, new EventBusSpy());
        var result2 = engine.ExecutarPartida(request2, formM2, formV2, random2, new EventBusSpy());

        // Assert
        Assert.Equal(result1.PlacarFinal, result2.PlacarFinal);
        Assert.Equal(result1.Eventos.Count, result2.Eventos.Count);

        var sequencia1 = result1.Eventos.Select(e => e.Tipo).ToList();
        var sequencia2 = result2.Eventos.Select(e => e.Tipo).ToList();
        Assert.Equal(sequencia1, sequencia2);
    }

    // ---------------------------------------------------------------
    // AC: KnockoutRules repassado pela fachada pública (RF-19)
    // ---------------------------------------------------------------

    [Fact]
    public void ExecutarPartida_ComKnockoutRules_NaoLancaExcecao()
    {
        // Arrange
        IMatchEngine engine = new MatchEngineService();
        var regras = new KnockoutRules(TemProrrogacao: true, TemPenaltis: true, GolForaDesempata: true);

        // Act
        var exception = Record.Exception(() =>
        {
            for (int seed = 1; seed <= 5; seed++)
            {
                var (request, formM, formV, _) = CriarSetupPartida((ulong)seed);
                engine.ExecutarPartida(
                    request, formM, formV, new RandomEngine(seed), new EventBusSpy(), regras);
            }
        });

        // Assert
        Assert.Null(exception);
    }

    // ---------------------------------------------------------------
    // AC: IDecisionSystem é implementado pela UtilityAIDecisionSystem
    // ---------------------------------------------------------------

    [Fact]
    public void IDecisionSystem_DeveSerImplementadoPelaUtilityAI()
    {
        // Arrange
        var idType = MatchEngineAssembly.GetType("FutSimulator.MatchEngine.IDecisionSystem");
        var utilType = MatchEngineAssembly.GetType("FutSimulator.MatchEngine.UtilityAIDecisionSystem");

        // Act & Assert
        Assert.NotNull(idType);
        Assert.NotNull(utilType);
        Assert.True(idType!.IsAssignableFrom(utilType!),
            "UtilityAIDecisionSystem deveria implementar IDecisionSystem.");
    }

    // ---------------------------------------------------------------
    // AC: PlaceholderDecisionSystem mantido apenas para regressão (nunca no fluxo)
    // ---------------------------------------------------------------

    [Fact]
    public void PlaceholderDecisionSystem_MantidoApenasParaRegressao()
    {
        // O tipo continua existindo no assembly (os testes de regressão o
        // referenciam por reflexão), mas o fluxo principal usa Utility AI —
        // verificado pelo teste ModoDebug (metadados "acao_escolhida" só a
        // Utility AI produz).
        var placeholderType = MatchEngineAssembly.GetType("FutSimulator.MatchEngine.PlaceholderDecisionSystem");

        Assert.NotNull(placeholderType);
        Assert.False(placeholderType!.IsPublic);
    }

    // ---------------------------------------------------------------
    // AC: RN-06 — nenhum tipo interno vaza para o contrato público
    // ---------------------------------------------------------------

    [Fact]
    public void Encapsulamento_TiposNovos_NaoSaoPublicos()
    {
        // Tipos internos novos da Sprint 5 não podem ser públicos.
        string[] internosEsperados =
        {
            "FutSimulator.MatchEngine.UtilityAIDecisionSystem",
            "FutSimulator.MatchEngine.UtilityAIScorer",
            "FutSimulator.MatchEngine.ProbabilityEngine",
            "FutSimulator.MatchEngine.FatigueSystem",
            "FutSimulator.MatchEngine.ResultadoAcao",
            "FutSimulator.MatchEngine.ResultadoTipo",
            "FutSimulator.MatchEngine.FoulDetector",
            "FutSimulator.MatchEngine.CardSystem",
            "FutSimulator.MatchEngine.OffsideDetector",
            "FutSimulator.MatchEngine.SetPieceResolver",
            "FutSimulator.MatchEngine.PenaltyResolver",
            "FutSimulator.MatchEngine.KnockoutRulesHandler"
        };

        foreach (var nome in internosEsperados)
        {
            var tipo = MatchEngineAssembly.GetType(nome);
            Assert.NotNull(tipo);
            Assert.False(tipo!.IsPublic,
                $"O tipo '{nome}' não deveria ser público (RN-06).");
        }
    }
}
