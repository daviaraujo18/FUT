using System.Reflection;
using FutSimulator.Core;
using FutSimulator.MatchEngine;
using FutSimulator.Season;
using Xunit;

namespace FutSimulator.Tests.MatchEngine;

/// <summary>
/// Testes para <c>MovementEngine</c> (classe internal).
/// Usa reflexão para acessar método <c>MoverJogador</c>.
/// </summary>
public class MovementEngineTests
{
    // ---------------------------------------------------------------
    // Helpers de reflexão
    // ---------------------------------------------------------------

    private static readonly Assembly MatchEngineAssembly = typeof(BallState).Assembly;
    private static readonly Type MovementEngineType;
    private static readonly MethodInfo MoverJogadorMethod;
    private static readonly Type MatchStateType;

    static MovementEngineTests()
    {
        MovementEngineType = MatchEngineAssembly.GetType("FutSimulator.MatchEngine.MovementEngine")
            ?? throw new InvalidOperationException("Tipo MovementEngine não encontrado no assembly MatchEngine.");
        MoverJogadorMethod = MovementEngineType.GetMethod("MoverJogador",
            BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("Método MoverJogador não encontrado em MovementEngine.");
        MatchStateType = MatchEngineAssembly.GetType("FutSimulator.MatchEngine.MatchState")
            ?? throw new InvalidOperationException("Tipo MatchState não encontrado no assembly MatchEngine.");
    }

    /// <summary>
    /// Invoca MovementEngine.MoverJogador via reflexão.
    /// </summary>
    private static void InvokeMoverJogador(
        object matchState, int indiceJogador, double alvoX, double alvoY, double intensidade)
    {
        object engine = Activator.CreateInstance(MovementEngineType)!;
        MoverJogadorMethod.Invoke(engine, [matchState, indiceJogador, alvoX, alvoY, intensidade]);
    }

    /// <summary>
    /// Lê uma propriedade pública da instância de MatchState via reflexão.
    /// </summary>
    private static T LerPropriedade<T>(object matchState, string nomePropriedade)
    {
        var prop = MatchStateType.GetProperty(nomePropriedade)
            ?? throw new InvalidOperationException($"Propriedade {nomePropriedade} não encontrada em MatchState.");
        return (T)prop.GetValue(matchState)!;
    }

    /// <summary>
    /// Cria um MatchState com setup básico via reflexão.
    /// </summary>
    private static object CriarMatchState()
    {
        var (request, formM, formV, random) = CriarSetupBasico();
        var metodoCriar = MatchStateType.GetMethod(
            "Criar",
            BindingFlags.Static | BindingFlags.NonPublic,
            new[] { typeof(MatchSetupRequest), typeof(Formacao), typeof(Formacao), typeof(IRandomEngine) })
            ?? throw new InvalidOperationException("Método MatchState.Criar não encontrado.");
        return metodoCriar.Invoke(null, [request, formM, formV, random])!;
    }

    /// <summary>
    /// Cria setup básico com formação 4-4-2.
    /// </summary>
    private static (MatchSetupRequest request, Formacao formMandante, Formacao formVisitante, IRandomEngine random)
        CriarSetupBasico()
    {
        var formMandResult = Formacao.Criar("4-4-2");
        var formVisResult = Formacao.Criar("4-4-2");
        var formMandante = formMandResult.Value;
        var formVisitante = formVisResult.Value;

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
            MatchSeed: 12345UL,
            PartidaIndex: 0);

        var random = new RandomEngine(42);
        return (request, formMandante, formVisitante, random);
    }

    // ---------------------------------------------------------------
    // Testes: Movimento direcional
    // ---------------------------------------------------------------

    [Fact]
    public void MoverJogador_DeveMoverJogadorEmDirecaoAoAlvo()
    {
        // Arrange
        var state = CriarMatchState();
        var jogadores = LerPropriedade<PlayerState[]>(state, "Jogadores");

        // Posiciona jogador 0 em (50, 34)
        jogadores[0] = new PlayerState(jogadores[0].Id, 50, 34, 0, 0, 0, true, false);
        LerPropriedade<PlayerState[]>(state, "Jogadores")[0] = jogadores[0];

        // Act: move em direção a (60, 34) — direita, intensidade 1.0
        InvokeMoverJogador(state, 0, 60, 34, 1.0);

        // Assert
        var jogApos = LerPropriedade<PlayerState[]>(state, "Jogadores")[0];
        Assert.True(jogApos.X > 50,
            $"Jogador deveria ter se movido para direita, mas X={jogApos.X}");
        Assert.Equal(34, jogApos.Y, precision: 6);
        Assert.True(jogApos.Velocidade > 0,
            $"Jogador deveria ter velocidade > 0, mas foi {jogApos.Velocidade}");
    }

    [Fact]
    public void MoverJogador_IntensidadeBaixa_MoveMaisDevagar()
    {
        // Arrange
        var state = CriarMatchState();
        var jogadores = LerPropriedade<PlayerState[]>(state, "Jogadores");
        jogadores[0] = new PlayerState(jogadores[0].Id, 50, 34, 0, 0, 0, true, false);
        LerPropriedade<PlayerState[]>(state, "Jogadores")[0] = jogadores[0];

        // Act: trote (intensidade 0.5)
        InvokeMoverJogador(state, 0, 60, 34, 0.5);

        // Assert: deve ter velocidade ~1.25 (2.5 * 0.5)
        var jogApos = LerPropriedade<PlayerState[]>(state, "Jogadores")[0];
        double velocidadeEsperada = 2.5 * 0.5;
        Assert.Equal(velocidadeEsperada, jogApos.Velocidade, precision: 6);
    }

    [Fact]
    public void MoverJogador_Corrida_IntensidadeAlta()
    {
        // Arrange
        var state = CriarMatchState();
        var jogadores = LerPropriedade<PlayerState[]>(state, "Jogadores");
        jogadores[0] = new PlayerState(jogadores[0].Id, 50, 34, 0, 0, 0, true, false);
        LerPropriedade<PlayerState[]>(state, "Jogadores")[0] = jogadores[0];

        // Act: corrida (intensidade 0.7 — limiar)
        InvokeMoverJogador(state, 0, 60, 34, 0.7);

        // Assert: deve ter velocidade ~3.5 (5.0 * 0.7)
        var jogApos = LerPropriedade<PlayerState[]>(state, "Jogadores")[0];
        double velocidadeEsperada = 5.0 * 0.7;
        Assert.Equal(velocidadeEsperada, jogApos.Velocidade, precision: 6);
    }

    // ---------------------------------------------------------------
    // Testes: Fricção
    // ---------------------------------------------------------------

    [Fact]
    public void MoverJogador_JaNoAlvo_AplicaFriccao()
    {
        // Arrange
        var state = CriarMatchState();
        var jogadores = LerPropriedade<PlayerState[]>(state, "Jogadores");
        jogadores[0] = new PlayerState(jogadores[0].Id, 50, 34, 5.0, 0, 0, true, false);
        LerPropriedade<PlayerState[]>(state, "Jogadores")[0] = jogadores[0];

        // Act: jogador já está no alvo (50, 34) → deve aplicar fricção
        InvokeMoverJogador(state, 0, 50, 34, 1.0);

        // Assert: velocidade deve ter reduzido para 5.0 * 0.9 = 4.5
        var jogApos = LerPropriedade<PlayerState[]>(state, "Jogadores")[0];
        Assert.Equal(4.5, jogApos.Velocidade, precision: 6);
    }

    [Fact]
    public void MoverJogador_FriccaoMultiplosTicks_ReduzVelocidadeProgressivamente()
    {
        // Arrange
        var state = CriarMatchState();
        var jogadores = LerPropriedade<PlayerState[]>(state, "Jogadores");
        jogadores[0] = new PlayerState(jogadores[0].Id, 50, 34, 5.0, 0, 0, true, false);
        LerPropriedade<PlayerState[]>(state, "Jogadores")[0] = jogadores[0];

        // Act: 3 ticks de fricção (parado no alvo)
        InvokeMoverJogador(state, 0, 50, 34, 0);
        InvokeMoverJogador(state, 0, 50, 34, 0);
        InvokeMoverJogador(state, 0, 50, 34, 0);

        // Assert: 5.0 * 0.9^3 = 5.0 * 0.729 = 3.645
        var jogApos = LerPropriedade<PlayerState[]>(state, "Jogadores")[0];
        Assert.Equal(5.0 * 0.9 * 0.9 * 0.9, jogApos.Velocidade, precision: 6);
    }

    // ---------------------------------------------------------------
    // Testes: Não ultrapassa alvo
    // ---------------------------------------------------------------

    [Fact]
    public void MoverJogador_NaoDeveUltrapassarAlvo()
    {
        // Arrange
        var state = CriarMatchState();
        var jogadores = LerPropriedade<PlayerState[]>(state, "Jogadores");
        // Jogador está perto do alvo (distância < 5.0, então não ultrapassa)
        jogadores[0] = new PlayerState(jogadores[0].Id, 59.5, 34, 0, 0, 0, true, false);
        LerPropriedade<PlayerState[]>(state, "Jogadores")[0] = jogadores[0];

        // Act: tenta mover 5 unidades para direita, mas alvo está a 0.5
        InvokeMoverJogador(state, 0, 60, 34, 1.0);

        // Assert: deve chegar exatamente no alvo (60, 34) sem ultrapassar
        var jogApos = LerPropriedade<PlayerState[]>(state, "Jogadores")[0];
        Assert.Equal(60, jogApos.X, precision: 6);
        Assert.Equal(34, jogApos.Y, precision: 6);
    }

    // ---------------------------------------------------------------
    // Testes: Limites do campo
    // ---------------------------------------------------------------

    [Fact]
    public void MoverJogador_DeveRespeitarLimiteXMax()
    {
        // Arrange
        var state = CriarMatchState();
        var jogadores = LerPropriedade<PlayerState[]>(state, "Jogadores");
        jogadores[0] = new PlayerState(jogadores[0].Id, 98, 34, 0, 0, 0, true, false);
        LerPropriedade<PlayerState[]>(state, "Jogadores")[0] = jogadores[0];

        // Act: alvo além do limite
        InvokeMoverJogador(state, 0, 200, 34, 1.0);

        // Assert
        var jogApos = LerPropriedade<PlayerState[]>(state, "Jogadores")[0];
        Assert.InRange(jogApos.X, 0, 100);
        // Com velocidade 5.0, move de 98 para 100 (clamp)
        Assert.Equal(100, jogApos.X, precision: 6);
    }

    [Fact]
    public void MoverJogador_DeveRespeitarLimiteXMin()
    {
        // Arrange
        var state = CriarMatchState();
        var jogadores = LerPropriedade<PlayerState[]>(state, "Jogadores");
        jogadores[0] = new PlayerState(jogadores[0].Id, 2, 34, 0, 0, 0, true, false);
        LerPropriedade<PlayerState[]>(state, "Jogadores")[0] = jogadores[0];

        // Act: alvo além do limite inferior
        InvokeMoverJogador(state, 0, -50, 34, 1.0);

        // Assert
        var jogApos = LerPropriedade<PlayerState[]>(state, "Jogadores")[0];
        Assert.InRange(jogApos.X, 0, 100);
        Assert.Equal(0, jogApos.X, precision: 6);
    }

    [Fact]
    public void MoverJogador_DeveRespeitarLimiteYMax()
    {
        // Arrange
        var state = CriarMatchState();
        var jogadores = LerPropriedade<PlayerState[]>(state, "Jogadores");
        jogadores[0] = new PlayerState(jogadores[0].Id, 50, 66, 0, 0, 0, true, false);
        LerPropriedade<PlayerState[]>(state, "Jogadores")[0] = jogadores[0];

        // Act: alvo além do limite superior
        InvokeMoverJogador(state, 0, 50, 200, 1.0);

        // Assert
        var jogApos = LerPropriedade<PlayerState[]>(state, "Jogadores")[0];
        Assert.Equal(68, jogApos.Y, precision: 6);
    }

    [Fact]
    public void MoverJogador_DeveRespeitarLimiteYMin()
    {
        // Arrange
        var state = CriarMatchState();
        var jogadores = LerPropriedade<PlayerState[]>(state, "Jogadores");
        jogadores[0] = new PlayerState(jogadores[0].Id, 50, 2, 0, 0, 0, true, false);
        LerPropriedade<PlayerState[]>(state, "Jogadores")[0] = jogadores[0];

        // Act: alvo além do limite inferior
        InvokeMoverJogador(state, 0, 50, -50, 1.0);

        // Assert
        var jogApos = LerPropriedade<PlayerState[]>(state, "Jogadores")[0];
        Assert.Equal(0, jogApos.Y, precision: 6);
    }

    // ---------------------------------------------------------------
    // Testes: Direção
    // ---------------------------------------------------------------

    [Fact]
    public void MoverJogador_DirecaoCalculadaCorretamente()
    {
        // Arrange
        var state = CriarMatchState();
        var jogadores = LerPropriedade<PlayerState[]>(state, "Jogadores");
        jogadores[0] = new PlayerState(jogadores[0].Id, 50, 34, 0, 0, 0, true, false);
        LerPropriedade<PlayerState[]>(state, "Jogadores")[0] = jogadores[0];

        // Act: move para nordeste (aumenta X e Y)
        InvokeMoverJogador(state, 0, 60, 44, 1.0);

        // Assert: direção = Atan2(10, 10) ≈ 0.785398 rad
        var jogApos = LerPropriedade<PlayerState[]>(state, "Jogadores")[0];
        double direcaoEsperada = Math.Atan2(10, 10);
        Assert.Equal(direcaoEsperada, jogApos.Direcao, precision: 6);
    }

    [Fact]
    public void MoverJogador_MovimentoDiagonal_XeYIncrementamCorretamente()
    {
        // Arrange
        var state = CriarMatchState();
        var jogadores = LerPropriedade<PlayerState[]>(state, "Jogadores");
        jogadores[0] = new PlayerState(jogadores[0].Id, 50, 34, 0, 0, 0, true, false);
        LerPropriedade<PlayerState[]>(state, "Jogadores")[0] = jogadores[0];

        // Act: move na diagonal (aumenta X e Y igualmente)
        InvokeMoverJogador(state, 0, 60, 44, 1.0);

        // Assert: deve ter se movido na diagonal (dist = 5.0)
        // deslocamento = min(5.0, dist_to_target) = min(5.0, ~14.14) = 5.0
        // dirX = dirY = 10/14.14 ≈ 0.7071
        // ΔX = ΔY = 5.0 * 0.7071 ≈ 3.5355
        // novoX = 53.5355, novoY = 37.5355
        var jogApos = LerPropriedade<PlayerState[]>(state, "Jogadores")[0];
        double deltaX = jogApos.X - 50;
        double deltaY = jogApos.Y - 34;
        Assert.True(deltaX > 0, $"DeltaX deveria ser positivo, foi {deltaX}");
        Assert.True(deltaY > 0, $"DeltaY deveria ser positivo, foi {deltaY}");
        // A proporção deve ser aproximadamente igual
        Assert.Equal(deltaX, deltaY, precision: 4);
    }
}
