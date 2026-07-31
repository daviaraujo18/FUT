using System.Reflection;
using FutSimulator.Core;
using FutSimulator.MatchEngine;
using FutSimulator.Season;
using Xunit;

namespace FutSimulator.Tests.MatchEngine;

/// <summary>
/// Testes para <c>BallEngine</c> (classe internal).
/// Usa reflexão para acessar métodos internos.
/// </summary>
public class BallEngineTests
{
    // ---------------------------------------------------------------
    // Helpers de reflexão
    // ---------------------------------------------------------------

    private static readonly Assembly MatchEngineAssembly = typeof(BallState).Assembly;
    private static readonly Type BallEngineType;
    private static readonly MethodInfo AtualizarBolaMethod;
    private static readonly MethodInfo MoverBolaComJogadorMethod;
    private static readonly MethodInfo ResolverPosseAposEventoMethod;
    private static readonly Type MatchStateType;

    static BallEngineTests()
    {
        BallEngineType = MatchEngineAssembly.GetType("FutSimulator.MatchEngine.BallEngine")
            ?? throw new InvalidOperationException("Tipo BallEngine não encontrado no assembly MatchEngine.");

        AtualizarBolaMethod = BallEngineType.GetMethod("AtualizarBola",
            BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("Método AtualizarBola não encontrado.");

        MoverBolaComJogadorMethod = BallEngineType.GetMethod("MoverBolaComJogador",
            BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("Método MoverBolaComJogador não encontrado.");

        ResolverPosseAposEventoMethod = BallEngineType.GetMethod("ResolverPosseAposEvento",
            BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("Método ResolverPosseAposEvento não encontrado.");

        MatchStateType = MatchEngineAssembly.GetType("FutSimulator.MatchEngine.MatchState")
            ?? throw new InvalidOperationException("Tipo MatchState não encontrado no assembly MatchEngine.");
    }

    /// <summary>
    /// Invoca BallEngine.AtualizarBola via reflexão.
    /// </summary>
    private static void InvokeAtualizarBola(object matchState, double forcaX, double forcaY)
    {
        object engine = Activator.CreateInstance(BallEngineType)!;
        AtualizarBolaMethod.Invoke(engine, [matchState, forcaX, forcaY]);
    }

    /// <summary>
    /// Invoca BallEngine.MoverBolaComJogador via reflexão.
    /// </summary>
    private static void InvokeMoverBolaComJogador(object matchState, int indiceJogador)
    {
        object engine = Activator.CreateInstance(BallEngineType)!;
        MoverBolaComJogadorMethod.Invoke(engine, [matchState, indiceJogador]);
    }

    /// <summary>
    /// Invoca BallEngine.ResolverPosseAposEvento via reflexão.
    /// </summary>
    private static void InvokeResolverPosseAposEvento(object matchState)
    {
        object engine = Activator.CreateInstance(BallEngineType)!;
        ResolverPosseAposEventoMethod.Invoke(engine, [matchState]);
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
    /// Define uma propriedade com setter internal via reflexão.
    /// </summary>
    private static void DefinirPropriedade<T>(object matchState, string nomePropriedade, T valor)
    {
        var prop = MatchStateType.GetProperty(nomePropriedade)
            ?? throw new InvalidOperationException($"Propriedade {nomePropriedade} não encontrada em MatchState.");
        prop.SetValue(matchState, valor);
    }

    /// <summary>
    /// Define a bola no MatchState via reflection.
    /// </summary>
    private static void DefinirBola(object matchState, BallState bola)
    {
        DefinirPropriedade(matchState, "Bola", bola);
    }

    /// <summary>
    /// Cria um MatchState via reflexão.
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
    // Testes: AtualizarBola — movimento
    // ---------------------------------------------------------------

    [Fact]
    public void AtualizarBola_DeveMoverBolaNaDirecaoDaForca()
    {
        // Arrange
        var state = CriarMatchState();
        DefinirBola(state, new BallState(50, 34, 0, 0, false, null));

        // Act: aplica força X positiva
        InvokeAtualizarBola(state, 3.0, 0);

        // Assert: bola deve ter se movido para direita
        var bola = LerPropriedade<BallState>(state, "Bola");
        Assert.True(bola.X > 50, $"Bola deveria ter se movido para direita, mas X={bola.X}");
        Assert.Equal(34, bola.Y, precision: 6);
    }

    [Fact]
    public void AtualizarBola_DeveMoverBolaEmAmbosEixos()
    {
        // Arrange
        var state = CriarMatchState();
        DefinirBola(state, new BallState(50, 34, 0, 0, false, null));

        // Act: força diagonal
        InvokeAtualizarBola(state, 2.0, 3.0);

        // Assert
        var bola = LerPropriedade<BallState>(state, "Bola");
        // X: 50 + (0 + 2.0) = 52, depois decai: velX = 2.0 * 0.95 = 1.9
        // Y: 34 + (0 + 3.0) = 37, depois decai: velY = 3.0 * 0.95 = 2.85
        Assert.Equal(52, bola.X, precision: 6);
        Assert.Equal(37, bola.Y, precision: 6);
    }

    // ---------------------------------------------------------------
    // Testes: Decaimento
    // ---------------------------------------------------------------

    [Fact]
    public void AtualizarBola_DeveAplicarDecaimento()
    {
        // Arrange
        var state = CriarMatchState();
        DefinirBola(state, new BallState(50, 34, 0, 0, false, null));

        // Act: aplica força
        InvokeAtualizarBola(state, 10.0, 0);

        // Assert: velocidade decaiu
        var bola = LerPropriedade<BallState>(state, "Bola");
        Assert.Equal(10.0 * 0.95, bola.VelocidadeX, precision: 6);
        Assert.Equal(0, bola.VelocidadeY, precision: 6);
    }

    [Fact]
    public void AtualizarBola_MultiplosTicks_DecaimentoProgressivo()
    {
        // Arrange
        var state = CriarMatchState();
        DefinirBola(state, new BallState(50, 34, 0, 0, false, null));

        // Act: 3 ticks com força (simula chute com decaimento)
        InvokeAtualizarBola(state, 10.0, 0);
        InvokeAtualizarBola(state, 0, 0);
        InvokeAtualizarBola(state, 0, 0);

        // Assert: tick1: vel=10 → X=60, vel*=0.95 → 9.5
        //         tick2: forca=0, vel efetiva = 9.5+0 = 9.5 => X=69.5, vel*=0.95 → 9.025
        //         tick3: forca=0, vel efetiva = 9.025+0 = 9.025 => X=78.525, vel*=0.95 → 8.57375
        var bola = LerPropriedade<BallState>(state, "Bola");
        double velEsperada = 10.0 * 0.95 * 0.95 * 0.95; // 8.57375
        Assert.Equal(velEsperada, bola.VelocidadeX, precision: 6);
    }

    // ---------------------------------------------------------------
    // Testes: Bola para
    // ---------------------------------------------------------------

    [Fact]
    public void AtualizarBola_BolaPara_QuandoVelocidadeMuitoBaixa()
    {
        // Arrange
        var state = CriarMatchState();
        // Bola com velocidade residual baixa
        DefinirBola(state, new BallState(50, 34, 0.15, 0.08, false, null));

        // Act: sem nova força
        InvokeAtualizarBola(state, 0, 0);

        // Assert: velX = 0.15 + 0 = 0.15 → 0.15 * 0.95 = 0.1425 (ainda > 0.1)
        // velY = 0.08 + 0 = 0.08 → 0.08 * 0.95 = 0.076 (< 0.1, mas Y sozinho não para a bola)
        // Ambos precisam ser < 0.1, e nesse caso não estão.
        // Vamos forçar: aplica várias vezes
        var bola = LerPropriedade<BallState>(state, "Bola");
        Assert.False(bola.VelocidadeX == 0 && bola.VelocidadeY == 0,
            "Bola não deveria ter parado ainda (velocidade ainda > 0.1)");
    }

    [Fact]
    public void AtualizarBola_BolaPara_QuandoAmbosEixosAbaixoDoLimite()
    {
        // Arrange
        var state = CriarMatchState();
        // Bola com velocidade muito baixa (ambos < 0.1 antes do decaimento)
        DefinirBola(state, new BallState(50, 34, 0.05, 0.03, false, null));

        // Act
        InvokeAtualizarBola(state, 0, 0);

        // Assert: velX=0.05+0=0.05 → 0.05*0.95=0.0475 (<0.1)
        //         velY=0.03+0=0.03 → 0.03*0.95=0.0285 (<0.1)
        // Ambos < 0.1 → zera
        var bola = LerPropriedade<BallState>(state, "Bola");
        Assert.Equal(0, bola.VelocidadeX);
        Assert.Equal(0, bola.VelocidadeY);
    }

    // ---------------------------------------------------------------
    // Testes: Bola fora de campo
    // ---------------------------------------------------------------

    [Fact]
    public void AtualizarBola_BolaFora_QuandoXExcedeMax()
    {
        // Arrange
        var state = CriarMatchState();
        DefinirBola(state, new BallState(98, 34, 0, 0, false, null));

        // Act: força positiva em X suficiente para ultrapassar 100
        InvokeAtualizarBola(state, 5.0, 0);

        // Assert: bola deve estar com ComBola=false (fora)
        var bola = LerPropriedade<BallState>(state, "Bola");
        Assert.False(bola.ComBola);
        // X deve estar clamped em 100
        Assert.Equal(100, bola.X);
    }

    [Fact]
    public void AtualizarBola_BolaFora_QuandoXExcedeMin()
    {
        // Arrange
        var state = CriarMatchState();
        DefinirBola(state, new BallState(2, 34, 0, 0, false, null));

        // Act: força negativa em X
        InvokeAtualizarBola(state, -5.0, 0);

        // Assert
        var bola = LerPropriedade<BallState>(state, "Bola");
        Assert.False(bola.ComBola);
        Assert.Equal(0, bola.X);
    }

    [Fact]
    public void AtualizarBola_BolaFora_QuandoYExcedeMax()
    {
        // Arrange
        var state = CriarMatchState();
        DefinirBola(state, new BallState(50, 66, 0, 0, false, null));

        // Act: força Y positiva
        InvokeAtualizarBola(state, 0, 5.0);

        // Assert
        var bola = LerPropriedade<BallState>(state, "Bola");
        Assert.False(bola.ComBola);
        Assert.Equal(68, bola.Y);
    }

    [Fact]
    public void AtualizarBola_BolaFora_QuandoYExcedeMin()
    {
        // Arrange
        var state = CriarMatchState();
        DefinirBola(state, new BallState(50, 2, 0, 0, false, null));

        // Act: força Y negativa
        InvokeAtualizarBola(state, 0, -5.0);

        // Assert
        var bola = LerPropriedade<BallState>(state, "Bola");
        Assert.False(bola.ComBola);
        Assert.Equal(0, bola.Y);
    }

    [Fact]
    public void AtualizarBola_BolaFora_DeveAdicionarEvento()
    {
        // Arrange
        var state = CriarMatchState();
        DefinirBola(state, new BallState(98, 34, 0, 0, false, null));

        // Act
        InvokeAtualizarBola(state, 5.0, 0);

        // Assert: deve ter evento BolaFora
        var eventos = LerPropriedade<List<EventoDePartida>>(state, "EventosTickCorrente");
        Assert.Contains(eventos, e => e.Tipo == TipoEvento.BolaFora);
    }

    // ---------------------------------------------------------------
    // N-01: Bola em X=0 (exato) deve poder ser movida
    // ---------------------------------------------------------------

    [Fact]
    public void AtualizarBola_BolaEmXZero_DeveMoverParaDentroDoCampo()
    {
        // Arrange: bola exatamente em X=0.0 (guard anterior bloqueava)
        var state = CriarMatchState();
        DefinirBola(state, new BallState(0, 34, 0, 0, false, null));

        // Act: força positiva em X
        InvokeAtualizarBola(state, 5.0, 0);

        // Assert: bola moveu (X > 0)
        var bola = LerPropriedade<BallState>(state, "Bola");
        Assert.True(bola.X > 0, $"Bola deveria ter se movido de X=0, mas X={bola.X}");
    }

    [Fact]
    public void AtualizarBola_BolaEmXMax_DeveMoverParaDentroDoCampo()
    {
        // Arrange: bola exatamente em X=100.0 (guard anterior bloqueava)
        var state = CriarMatchState();
        DefinirBola(state, new BallState(100, 34, 0, 0, false, null));

        // Act: força negativa em X
        InvokeAtualizarBola(state, -5.0, 0);

        // Assert: bola moveu (X < 100)
        var bola = LerPropriedade<BallState>(state, "Bola");
        Assert.True(bola.X < 100, $"Bola deveria ter se movido de X=100, mas X={bola.X}");
    }

    // ---------------------------------------------------------------
    // N-03: Bola em X=0 com força negativa → BolaFora (operadores consistentes)
    // ---------------------------------------------------------------

    [Fact]
    public void AtualizarBola_BolaEmXZeroForcaNegativa_DeveDispararBolaFora()
    {
        // Arrange: bola em X=0 (exato) — com guard fixo (< em vez de <=),
        // a bola passa; se forca empurrar para fora, BolaFora deve disparar
        var state = CriarMatchState();
        DefinirBola(state, new BallState(0, 34, 0, 0, false, null));

        // Act: força negativa empurra bola para X < 0
        InvokeAtualizarBola(state, -5.0, 0);

        // Assert: BolaFora foi disparado
        var eventos = LerPropriedade<List<EventoDePartida>>(state, "EventosTickCorrente");
        Assert.Contains(eventos, e => e.Tipo == TipoEvento.BolaFora);
    }

    // ---------------------------------------------------------------
    // Testes: MoverBolaComJogador
    // ---------------------------------------------------------------

    [Fact]
    public void MoverBolaComJogador_DeveMoverBolaComJogador()
    {
        // Arrange
        var state = CriarMatchState();
        var jogadores = LerPropriedade<PlayerState[]>(state, "Jogadores");

        // Posiciona jogador 0 (mandante) em (50, 34) com direção 0 (para direita)
        jogadores[0] = new PlayerState(jogadores[0].Id, 50, 34, 2.0, 0, 0, true, false);
        LerPropriedade<PlayerState[]>(state, "Jogadores")[0] = jogadores[0];

        // Bola associada ao jogador
        DefinirBola(state, new BallState(50, 34, 0, 0, true, jogadores[0].Id));

        // Act
        InvokeMoverBolaComJogador(state, 0);

        // Assert: bola deve estar ~1 unidade à frente (X ≈ 51, Y ≈ 34)
        var bola = LerPropriedade<BallState>(state, "Bola");
        Assert.InRange(bola.X, 50.5, 51.5);
        Assert.Equal(34, bola.Y, precision: 4);
    }

    [Fact]
    public void MoverBolaComJogador_SemPosse_NaoDeveMover()
    {
        // Arrange
        var state = CriarMatchState();
        var jogadores = LerPropriedade<PlayerState[]>(state, "Jogadores");
        jogadores[0] = new PlayerState(jogadores[0].Id, 50, 34, 2.0, 0, 0, true, false);
        LerPropriedade<PlayerState[]>(state, "Jogadores")[0] = jogadores[0];

        // Bola SEM associação (ComBola = false)
        DefinirBola(state, new BallState(60, 40, 0, 0, false, null));

        // Act
        InvokeMoverBolaComJogador(state, 0);

        // Assert: bola não deve ter mudado
        var bola = LerPropriedade<BallState>(state, "Bola");
        Assert.Equal(60, bola.X);
        Assert.Equal(40, bola.Y);
    }

    [Fact]
    public void MoverBolaComJogador_JogadorComDirecao_BolaMoveNaDirecaoCorreta()
    {
        // Arrange
        var state = CriarMatchState();
        var jogadores = LerPropriedade<PlayerState[]>(state, "Jogadores");

        // Jogador em (50, 34) com direção π/2 (para cima, Y negativo)
        jogadores[0] = new PlayerState(jogadores[0].Id, 50, 34, 2.0, Math.PI / 2, 0, true, false);
        LerPropriedade<PlayerState[]>(state, "Jogadores")[0] = jogadores[0];

        DefinirBola(state, new BallState(50, 34, 0, 0, true, jogadores[0].Id));

        // Act
        InvokeMoverBolaComJogador(state, 0);

        // Assert: cos(π/2)≈0, sin(π/2)≈1 → bola move para Y = 34 + 1 = 35
        var bola = LerPropriedade<BallState>(state, "Bola");
        Assert.Equal(50, bola.X, precision: 4);
        Assert.Equal(35, bola.Y, precision: 4);
    }

    // ---------------------------------------------------------------
    // Testes: ResolverPosseAposEvento
    // ---------------------------------------------------------------

    [Fact]
    public void ResolverPosseAposEvento_JogadorProximo_AtribuiPosse()
    {
        // Arrange
        var state = CriarMatchState();
        var jogadores = LerPropriedade<PlayerState[]>(state, "Jogadores");

        // Bola em (50, 34), jogador 0 em (50, 34) — distância 0
        DefinirBola(state, new BallState(50, 34, 0, 0, false, null));
        jogadores[0] = new PlayerState(jogadores[0].Id, 50, 34, 0, 0, 0, true, false);
        LerPropriedade<PlayerState[]>(state, "Jogadores")[0] = jogadores[0];

        // Act
        InvokeResolverPosseAposEvento(state);

        // Assert: posse deve ser Mandante, bola com jogador
        var posse = LerPropriedade<Possession>(state, "Posse");
        var bola = LerPropriedade<BallState>(state, "Bola");
        Assert.Equal(Possession.Mandante, posse);
        Assert.True(bola.ComBola);
        Assert.Equal(jogadores[0].Id, bola.UltimoToque);
    }

    [Fact]
    public void ResolverPosseAposEvento_JogadorVisitanteProximo_AtribuiPosseVisitante()
    {
        // Arrange
        var state = CriarMatchState();
        var jogadores = LerPropriedade<PlayerState[]>(state, "Jogadores");

        // Bola em (50, 34), jogador 11 (visitante) em (50, 35) — distância 1
        DefinirBola(state, new BallState(50, 34, 0, 0, false, null));
        jogadores[11] = new PlayerState(jogadores[11].Id, 50, 35, 0, 0, 0, true, false);
        LerPropriedade<PlayerState[]>(state, "Jogadores")[11] = jogadores[11];

        // Act
        InvokeResolverPosseAposEvento(state);

        // Assert
        var posse = LerPropriedade<Possession>(state, "Posse");
        var bola = LerPropriedade<BallState>(state, "Bola");
        Assert.Equal(Possession.Visitante, posse);
        Assert.True(bola.ComBola);
        Assert.Equal(jogadores[11].Id, bola.UltimoToque);
    }

    [Fact]
    public void ResolverPosseAposEvento_JogadorNoLimiteDistancia_AtribuiPosse()
    {
        // Arrange
        var state = CriarMatchState();
        var jogadores = LerPropriedade<PlayerState[]>(state, "Jogadores");

        // Bola em (50, 34), jogador em (53, 34) — distância exata 3
        DefinirBola(state, new BallState(50, 34, 0, 0, false, null));
        jogadores[0] = new PlayerState(jogadores[0].Id, 53, 34, 0, 0, 0, true, false);
        LerPropriedade<PlayerState[]>(state, "Jogadores")[0] = jogadores[0];

        // Act
        InvokeResolverPosseAposEvento(state);

        // Assert
        var posse = LerPropriedade<Possession>(state, "Posse");
        Assert.Equal(Possession.Mandante, posse);
    }

    [Fact]
    public void ResolverPosseAposEvento_SemJogadorProximo_PosseNenhum()
    {
        // Arrange
        var state = CriarMatchState();
        var jogadores = LerPropriedade<PlayerState[]>(state, "Jogadores");

        // Bola em (50, 34), todos os jogadores longe
        DefinirBola(state, new BallState(50, 34, 0, 0, false, null));
        for (int i = 0; i < 22; i++)
        {
            jogadores[i] = new PlayerState(jogadores[i].Id, 0, 0, 0, 0, 0, true, false);
        }

        // Act
        InvokeResolverPosseAposEvento(state);

        // Assert
        var posse = LerPropriedade<Possession>(state, "Posse");
        var bola = LerPropriedade<BallState>(state, "Bola");
        Assert.Equal(Possession.Nenhum, posse);
        Assert.False(bola.ComBola);
    }

    [Fact]
    public void ResolverPosseAposEvento_JogadorMaisProximo_EntreVarios()
    {
        // Arrange
        var state = CriarMatchState();
        var jogadores = LerPropriedade<PlayerState[]>(state, "Jogadores");

        // Bola em (50, 34)
        DefinirBola(state, new BallState(50, 34, 0, 0, false, null));

        // Jogador 0 a dist 5 (fora do range, não conta)
        // Jogador 1 a dist 2.5 (conta)
        // Jogador 11 a dist 2.0 (conta, mais próximo)
        jogadores[0] = new PlayerState(jogadores[0].Id, 55, 34, 0, 0, 0, true, false); // dist 5
        jogadores[1] = new PlayerState(jogadores[1].Id, 52.5, 34, 0, 0, 0, true, false); // dist 2.5
        jogadores[11] = new PlayerState(jogadores[11].Id, 52, 34, 0, 0, 0, true, false); // dist 2.0

        // Act
        InvokeResolverPosseAposEvento(state);

        // Assert: jogador 11 (visitante) é o mais próximo
        var bola = LerPropriedade<BallState>(state, "Bola");
        Assert.Equal(jogadores[11].Id, bola.UltimoToque);
        Assert.Equal(Possession.Visitante, LerPropriedade<Possession>(state, "Posse"));
    }

    [Fact]
    public void ResolverPosseAposEvento_JogadorForaDeCampo_NaoDeveSerConsiderado()
    {
        // Arrange
        var state = CriarMatchState();
        var jogadores = LerPropriedade<PlayerState[]>(state, "Jogadores");

        // Bola em (50, 34)
        DefinirBola(state, new BallState(50, 34, 0, 0, false, null));

        // Jogador 0 está perto mas fora de campo
        jogadores[0] = new PlayerState(jogadores[0].Id, 50, 34, 0, 0, 0, false, false);
        LerPropriedade<PlayerState[]>(state, "Jogadores")[0] = jogadores[0];

        // Act
        InvokeResolverPosseAposEvento(state);

        // Assert: jogador fora de campo não conta → posse none
        Assert.Equal(Possession.Nenhum, LerPropriedade<Possession>(state, "Posse"));
    }
}
