using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using FutSimulator.Core;
using FutSimulator.MatchEngine;
using FutSimulator.Season;
using Xunit;

namespace FutSimulator.Tests.MatchEngine;

/// <summary>
/// Testes para a fachada pública <see cref="IMatchEngine"/> e sua
/// implementação <see cref="MatchEngineService"/>.
/// Verifica contrato (ExecutarPartida retorna MatchResult não-nulo) e
/// encapsulamento (tipos internos não vazam para fora do assembly).
/// </summary>
public class MatchEngineServiceTests
{
    private static readonly Assembly MatchEngineAssembly = typeof(BallState).Assembly;

    // ---------------------------------------------------------------
    // Helpers
    // ---------------------------------------------------------------

    /// <summary>
    /// Cria um setup básico de partida com formações 4-4-2.
    /// Reutiliza a lógica de <see cref="MatchControllerTests.CriarSetupPartida"/>.
    /// </summary>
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
    // Teste de Contrato: ExecutarPartida retorna MatchResult não-nulo
    // ---------------------------------------------------------------

    [Fact]
    public void ExecutarPartida_DeveRetornarMatchResultValido()
    {
        // Arrange
        IMatchEngine engine = new MatchEngineService();
        var (request, formM, formV, random) = CriarSetupPartida();
        var eventBus = new EventBusSpy();

        // Act
        var result = engine.ExecutarPartida(request, formM, formV, random, eventBus);

        // Assert
        // MatchResult é record struct — valor não-nulo por definição.
        // Verificamos campos obrigatórios.
        Assert.True(result.TotalTicksExecutados > 0);
        Assert.True(result.DuracaoReal.TotalSeconds > 0);
    }

    // ---------------------------------------------------------------
    // Teste de Contrato: ExecutarPartida não lança exceção
    // ---------------------------------------------------------------

    [Fact]
    public void ExecutarPartida_PartidaCompleta_NaoLancaExcecao()
    {
        // Arrange
        IMatchEngine engine = new MatchEngineService();
        var (request, formM, formV, random) = CriarSetupPartida();
        var eventBus = new EventBusSpy();

        // Act
        var exception = Record.Exception(() =>
            engine.ExecutarPartida(request, formM, formV, random, eventBus));

        // Assert
        Assert.Null(exception);
    }

    // ---------------------------------------------------------------
    // Teste de Contrato: ExecutarPartida retorna eventos
    // ---------------------------------------------------------------

    [Fact]
    public void ExecutarPartida_MatchResult_DeveConterEventos()
    {
        // Arrange
        IMatchEngine engine = new MatchEngineService();
        var (request, formM, formV, random) = CriarSetupPartida();
        var eventBus = new EventBusSpy();

        // Act
        var result = engine.ExecutarPartida(request, formM, formV, random, eventBus);

        // Assert
        Assert.NotEmpty(result.Eventos);
        Assert.Contains(result.Eventos, e => e.Tipo == TipoEvento.ApitoInicial);
        Assert.Contains(result.Eventos, e => e.Tipo == TipoEvento.ApitoFinal);
    }

    // ---------------------------------------------------------------
    // Teste de Contrato: seeds iguais produzem mesmo resultado
    // ---------------------------------------------------------------

    [Fact]
    public void ExecutarPartida_MesmaSeed_MesmoResultado()
    {
        // Arrange
        const ulong seed = 99999UL;

        // Act
        var (request1, formM1, formV1, random1) = CriarSetupPartida(seed);
        var (request2, formM2, formV2, random2) = CriarSetupPartida(seed);

        IMatchEngine engine = new MatchEngineService();
        var result1 = engine.ExecutarPartida(
            request1, formM1, formV1, random1, new EventBusSpy());
        var result2 = engine.ExecutarPartida(
            request2, formM2, formV2, random2, new EventBusSpy());

        // Assert
        Assert.Equal(result1.PlacarFinal, result2.PlacarFinal);
        Assert.Equal(result1.Eventos.Count, result2.Eventos.Count);

        for (int i = 0; i < result1.Eventos.Count; i++)
        {
            Assert.Equal(result1.Eventos[i].Tipo, result2.Eventos[i].Tipo);
        }
    }

    // ---------------------------------------------------------------
    // Teste de Encapsulamento: tipos internos não são públicos
    // ---------------------------------------------------------------

    /// <summary>
    /// Lista dos tipos que DEVEM ser internal/private no assembly MatchEngine.
    /// </summary>
    private static readonly string[] TiposInternosEsperados =
    {
        "FutSimulator.MatchEngine.MatchState",
        "FutSimulator.MatchEngine.MatchController",
        "FutSimulator.MatchEngine.PerceptionSystem",
        "FutSimulator.MatchEngine.MovementEngine",
        "FutSimulator.MatchEngine.BallEngine",
        "FutSimulator.MatchEngine.RulesEngine",
        "FutSimulator.MatchEngine.PlaceholderDecisionSystem",
        "FutSimulator.MatchEngine.IDecisionSystem"
    };

    /// <summary>
    /// Lista dos tipos que SÃO permitidos como públicos no assembly MatchEngine.
    /// </summary>
    private static readonly string[] TiposPublicosPermitidos =
    {
        "FutSimulator.MatchEngine.AcaoCandidata",
        "FutSimulator.MatchEngine.IMatchEngine",
        "FutSimulator.MatchEngine.MatchEngineService",
        "FutSimulator.MatchEngine.MatchResult",
        "FutSimulator.MatchEngine.EventoDePartida",
        "FutSimulator.MatchEngine.TipoEvento",
        "FutSimulator.MatchEngine.MotivoEncerramento",
        "FutSimulator.MatchEngine.PerceptionContext",
        "FutSimulator.MatchEngine.MatchSnapshot",
        "FutSimulator.MatchEngine.DecisaoJogador",
        "FutSimulator.MatchEngine.BallState",
        "FutSimulator.MatchEngine.PlayerState",
        "FutSimulator.MatchEngine.Score",
        "FutSimulator.MatchEngine.Clock",
        "FutSimulator.MatchEngine.Possession",
        "FutSimulator.MatchEngine.TipoAcao"
    };

    [Fact]
    public void Encapsulamento_TiposInternos_NaoSaoPublicos()
    {
        // Arrange & Act
        foreach (var tipoNome in TiposInternosEsperados)
        {
            var tipo = MatchEngineAssembly.GetType(tipoNome);

            // Assert
            Assert.NotNull(tipo); // tipo deve existir no assembly
            Assert.False(tipo!.IsPublic,
                $"O tipo '{tipoNome}' não deveria ser público.");
        }
    }

    [Fact]
    public void Encapsulamento_ApenasTiposPermitidos_SaoPublicos()
    {
        // Arrange
        var tiposPublicosReais = MatchEngineAssembly.GetTypes()
            .Where(t => t.IsPublic && t.Namespace == "FutSimulator.MatchEngine")
            .Select(t => t.FullName!)
            .OrderBy(n => n)
            .ToList();

        var tiposPublicosEsperados = TiposPublicosPermitidos
            .OrderBy(n => n)
            .ToList();

        // Act & Assert
        Assert.Equal(tiposPublicosEsperados, tiposPublicosReais);
    }

    // ---------------------------------------------------------------
    // Teste de Contrato: IMatchEngine é interface pública
    // ---------------------------------------------------------------

    [Fact]
    public void IMatchEngine_DeveSerInterfacePublica()
    {
        // Arrange
        var tipo = typeof(IMatchEngine);

        // Assert
        Assert.True(tipo.IsPublic);
        Assert.True(tipo.IsInterface);
    }

    // ---------------------------------------------------------------
    // Teste de Contrato: MatchEngineService é public sealed
    // ---------------------------------------------------------------

    [Fact]
    public void MatchEngineService_DeveSerPublicSealed()
    {
        // Arrange
        var tipo = typeof(MatchEngineService);

        // Assert
        Assert.True(tipo.IsPublic);
        Assert.True(tipo.IsSealed);
        Assert.True(typeof(IMatchEngine).IsAssignableFrom(tipo));
    }
}
