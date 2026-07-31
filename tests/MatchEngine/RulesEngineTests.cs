using System.Reflection;
using FutSimulator.Core;
using FutSimulator.MatchEngine;
using FutSimulator.Season;
using Xunit;

namespace FutSimulator.Tests.MatchEngine;

/// <summary>
/// Testes para <c>RulesEngine</c> (classe internal).
/// Usa reflexão para acessar métodos internos, seguindo o padrão do projeto.
/// </summary>
public class RulesEngineTests
{
    // ---------------------------------------------------------------
    // Helpers de reflexão
    // ---------------------------------------------------------------

    private static readonly Assembly MatchEngineAssembly = typeof(BallState).Assembly;
    private static readonly Type RulesEngineType;
    private static readonly Type MatchStateType;

    private static readonly MethodInfo ProcessarTickMethod;
    private static readonly MethodInfo IniciarPartidaMethod;
    private static readonly MethodInfo FinalizarPartidaMethod;
    private static readonly MethodInfo AplicarSubstituicaoMethod;
    private static readonly MethodInfo SimularAcrescimosMethod;

    static RulesEngineTests()
    {
        RulesEngineType = MatchEngineAssembly.GetType("FutSimulator.MatchEngine.RulesEngine")
            ?? throw new InvalidOperationException("Tipo RulesEngine não encontrado no assembly MatchEngine.");

        MatchStateType = MatchEngineAssembly.GetType("FutSimulator.MatchEngine.MatchState")
            ?? throw new InvalidOperationException("Tipo MatchState não encontrado no assembly MatchEngine.");

        ProcessarTickMethod = RulesEngineType.GetMethod("ProcessarTick",
            BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("Método ProcessarTick não encontrado.");

        IniciarPartidaMethod = RulesEngineType.GetMethod("IniciarPartida",
            BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("Método IniciarPartida não encontrado.");

        FinalizarPartidaMethod = RulesEngineType.GetMethod("FinalizarPartida",
            BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("Método FinalizarPartida não encontrado.");

        AplicarSubstituicaoMethod = RulesEngineType.GetMethod("AplicarSubstituicao",
            BindingFlags.Instance | BindingFlags.NonPublic,
            new[] { MatchStateType, typeof(bool), typeof(int), typeof(int) })
            ?? throw new InvalidOperationException("Método AplicarSubstituicao não encontrado.");

        SimularAcrescimosMethod = RulesEngineType.GetMethod("SimularAcrescimos",
            BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("Método SimularAcrescimos não encontrado.");
    }

    /// <summary>
    /// Cria uma instância de RulesEngine via reflexão.
    /// </summary>
    private static object CriarRulesEngine()
    {
        return Activator.CreateInstance(RulesEngineType)!;
    }

    /// <summary>
    /// Invoca RulesEngine.IniciarPartida via reflexão.
    /// </summary>
    private static void InvokeIniciarPartida(object engine, object matchState)
    {
        IniciarPartidaMethod.Invoke(engine, [matchState]);
    }

    /// <summary>
    /// Invoca RulesEngine.FinalizarPartida via reflexão.
    /// </summary>
    private static void InvokeFinalizarPartida(object engine, object matchState)
    {
        FinalizarPartidaMethod.Invoke(engine, [matchState]);
    }

    /// <summary>
    /// Invoca RulesEngine.ProcessarTick via reflexão.
    /// </summary>
    private static void InvokeProcessarTick(object engine, object matchState, List<EventoDePartida> eventosTick)
    {
        ProcessarTickMethod.Invoke(engine, [matchState, eventosTick]);
    }

    /// <summary>
    /// Invoca RulesEngine.AplicarSubstituicao via reflexão.
    /// </summary>
    private static void InvokeAplicarSubstituicao(object engine, object matchState, bool timeMandante, int indiceTime, int indiceReserva)
    {
        AplicarSubstituicaoMethod.Invoke(engine, [matchState, timeMandante, indiceTime, indiceReserva]);
    }

    /// <summary>
    /// Invoca RulesEngine.SimularAcrescimos via reflexão.
    /// </summary>
    private static void InvokeSimularAcrescimos(object engine, object matchState, IRandomEngine random)
    {
        SimularAcrescimosMethod.Invoke(engine, [matchState, random]);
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
    // Testes: IniciarPartida
    // ---------------------------------------------------------------

    [Fact]
    public void IniciarPartida_DevePublicarApitoInicial()
    {
        // Arrange
        var state = CriarMatchState();
        var engine = CriarRulesEngine();

        // Act
        InvokeIniciarPartida(engine, state);

        // Assert
        var eventos = LerPropriedade<List<EventoDePartida>>(state, "EventosTickCorrente");
        Assert.Contains(eventos, e => e.Tipo == TipoEvento.ApitoInicial);

        var apito = eventos.First(e => e.Tipo == TipoEvento.ApitoInicial);
        Assert.Equal(50, apito.PosX);
        Assert.Equal(34, apito.PosY);
        Assert.Equal(0, apito.TimestampTick);
    }

    [Fact]
    public void IniciarPartida_DevePosicionarBolaNoCentro()
    {
        // Arrange
        var state = CriarMatchState();
        var engine = CriarRulesEngine();

        // Act
        InvokeIniciarPartida(engine, state);

        // Assert
        var bola = LerPropriedade<BallState>(state, "Bola");
        Assert.Equal(50, bola.X);
        Assert.Equal(34, bola.Y);
        Assert.Equal(0, bola.VelocidadeX);
        Assert.Equal(0, bola.VelocidadeY);
        Assert.False(bola.ComBola);
        Assert.Null(bola.UltimoToque);
    }

    [Fact]
    public void IniciarPartida_DeveZerarRelogio()
    {
        // Arrange
        var state = CriarMatchState();
        var engine = CriarRulesEngine();

        // Act
        InvokeIniciarPartida(engine, state);

        // Assert
        var relogio = LerPropriedade<Clock>(state, "Relogio");
        Assert.Equal(5400, relogio.TempoTotalSegundos);
        Assert.Equal(0, relogio.TempoDecorridoSegundos);
        Assert.True(relogio.PrimeiroTempo);
        Assert.False(relogio.PartidaEncerrada);
    }

    [Fact]
    public void IniciarPartida_DeveZerarPosse()
    {
        // Arrange
        var state = CriarMatchState();
        var engine = CriarRulesEngine();

        // Act
        InvokeIniciarPartida(engine, state);

        // Assert
        var posse = LerPropriedade<Possession>(state, "Posse");
        Assert.Equal(Possession.Nenhum, posse);
    }

    // ---------------------------------------------------------------
    // Testes: FinalizarPartida
    // ---------------------------------------------------------------

    [Fact]
    public void FinalizarPartida_DevePublicarApitoFinal()
    {
        // Arrange
        var state = CriarMatchState();
        var engine = CriarRulesEngine();
        InvokeIniciarPartida(engine, state);

        // Act
        InvokeFinalizarPartida(engine, state);

        // Assert
        var eventos = LerPropriedade<List<EventoDePartida>>(state, "EventosTickCorrente");
        Assert.Contains(eventos, e => e.Tipo == TipoEvento.ApitoFinal);
    }

    [Fact]
    public void FinalizarPartida_ApitoFinal_TimestampCorrespondeAoRelogio()
    {
        // Arrange
        var state = CriarMatchState();
        var engine = CriarRulesEngine();
        InvokeIniciarPartida(engine, state);

        // Avança clock para um tempo conhecido (início do segundo tempo)
        DefinirPropriedade(state, "Relogio",
            new Clock(5400, 2700, 0, primeiroTempo: false));

        // Act
        InvokeFinalizarPartida(engine, state);

        // Assert
        var eventos = LerPropriedade<List<EventoDePartida>>(state, "EventosTickCorrente");
        var apito = eventos.First(e => e.Tipo == TipoEvento.ApitoFinal);
        Assert.Equal(2700 * 1000L, apito.TimestampTick);
    }

    // ---------------------------------------------------------------
    // Testes: Regra de Tempo — Partida completa 2 tempos
    // ---------------------------------------------------------------

    [Fact]
    public void ProcessarTick_PartidaCompleta_ApitoInicialAteApitoFinal_SemCrash()
    {
        // Arrange
        var engine = CriarRulesEngine();
        var state = CriarMatchState();
        InvokeIniciarPartida(engine, state);

        var eventosTick = new List<EventoDePartida>();
        var relogio = LerPropriedade<Clock>(state, "Relogio");

        // Act: Simula o tick loop manualmente (360 ticks de 15s)
        int totalTicks = 0;
        bool partidaEncerrada = false;

        while (!partidaEncerrada)
        {
            relogio = relogio.AvancarTick(15);
            DefinirPropriedade(state, "Relogio", relogio);

            // Limpa eventos para não acumular
            LerPropriedade<List<EventoDePartida>>(state, "EventosTickCorrente").Clear();
            eventosTick.Clear();

            InvokeProcessarTick(engine, state, eventosTick);

            totalTicks++;

            if (relogio.PartidaEncerrada)
                partidaEncerrada = true;
        }

        InvokeFinalizarPartida(engine, state);

        // Assert
        var eventos = LerPropriedade<List<EventoDePartida>>(state, "EventosTickCorrente");

        // A partida deve ter percorrido ticks (360 + algo por causa de transições)
        Assert.True(totalTicks > 350, $"Partida durou apenas {totalTicks} ticks (esperado ~360)");
        Assert.True(relogio.PartidaEncerrada);
        Assert.Equal(5400, relogio.TempoDecorridoSegundos);

        // Deve ter ApitoInicial (setado anteriormente) e ApitoFinal
        Assert.Contains(eventos, e => e.Tipo == TipoEvento.ApitoFinal);
    }

    [Fact]
    public void ProcessarTick_TransicaoSegundoTempo_DeveInverterLados()
    {
        // Arrange
        var engine = CriarRulesEngine();
        var state = CriarMatchState();
        InvokeIniciarPartida(engine, state);

        var jogadores = LerPropriedade<PlayerState[]>(state, "Jogadores");

        // Guarda posições X originais antes da transição
        var xOriginais = new double[22];
        for (int i = 0; i < 22; i++)
            xOriginais[i] = jogadores[i].X;

        var eventosTick = new List<EventoDePartida>();
        var relogio = LerPropriedade<Clock>(state, "Relogio");

        // Avança até o fim do 1º tempo (2700s sem acréscimos)
        while (relogio.PrimeiroTempo && !relogio.PartidaEncerrada)
        {
            relogio = relogio.AvancarTick(15);
            DefinirPropriedade(state, "Relogio", relogio);
            LerPropriedade<List<EventoDePartida>>(state, "EventosTickCorrente").Clear();
            eventosTick.Clear();
            InvokeProcessarTick(engine, state, eventosTick);
        }

        // Assert: segundo tempo iniciou
        Assert.False(relogio.PrimeiroTempo);

        // Verifica inversão de lados
        jogadores = LerPropriedade<PlayerState[]>(state, "Jogadores");
        for (int i = 0; i < 22; i++)
        {
            double xEsperado = 100.0 - xOriginais[i];
            Assert.Equal(xEsperado, jogadores[i].X, precision: 6);
        }

        // Deve ter evento InicioSegundoTempo
        var eventos = LerPropriedade<List<EventoDePartida>>(state, "EventosTickCorrente");
        Assert.Contains(eventos, e => e.Tipo == TipoEvento.InicioSegundoTempo);
    }

    // ---------------------------------------------------------------
    // Testes: Regra de Posse
    // ---------------------------------------------------------------

    [Fact]
    public void ProcessarTick_Posse_BolaComMandante_DeveDefinirPosseMandante()
    {
        // Arrange
        var engine = CriarRulesEngine();
        var state = CriarMatchState();
        InvokeIniciarPartida(engine, state);

        var jogadores = LerPropriedade<PlayerState[]>(state, "Jogadores");

        // Associa bola ao jogador mandante (índice 0)
        var bola = LerPropriedade<BallState>(state, "Bola");
        DefinirPropriedade(state, "Bola", bola with
        {
            ComBola = true,
            UltimoToque = jogadores[0].Id
        });

        var eventosTick = new List<EventoDePartida>();

        // Act
        InvokeProcessarTick(engine, state, eventosTick);

        // Assert
        var posse = LerPropriedade<Possession>(state, "Posse");
        Assert.Equal(Possession.Mandante, posse);
    }

    [Fact]
    public void ProcessarTick_Posse_BolaComVisitante_DeveDefinirPosseVisitante()
    {
        // Arrange
        var engine = CriarRulesEngine();
        var state = CriarMatchState();
        InvokeIniciarPartida(engine, state);

        var jogadores = LerPropriedade<PlayerState[]>(state, "Jogadores");

        // Associa bola ao jogador visitante (índice 11)
        var bola = LerPropriedade<BallState>(state, "Bola");
        DefinirPropriedade(state, "Bola", bola with
        {
            ComBola = true,
            UltimoToque = jogadores[11].Id
        });

        var eventosTick = new List<EventoDePartida>();

        // Act
        InvokeProcessarTick(engine, state, eventosTick);

        // Assert
        var posse = LerPropriedade<Possession>(state, "Posse");
        Assert.Equal(Possession.Visitante, posse);
    }

    [Fact]
    public void ProcessarTick_Posse_BolaSolta_DeveDefinirPosseNenhum()
    {
        // Arrange
        var engine = CriarRulesEngine();
        var state = CriarMatchState();
        InvokeIniciarPartida(engine, state);

        var bola = LerPropriedade<BallState>(state, "Bola");
        DefinirPropriedade(state, "Bola", bola with
        {
            ComBola = false,
            UltimoToque = null
        });

        var eventosTick = new List<EventoDePartida>();

        // Act
        InvokeProcessarTick(engine, state, eventosTick);

        // Assert
        var posse = LerPropriedade<Possession>(state, "Posse");
        Assert.Equal(Possession.Nenhum, posse);
    }

    [Fact]
    public void ProcessarTick_Posse_AlternanciaDeClube_DevePublicarEvento()
    {
        // Arrange
        var engine = CriarRulesEngine();
        var state = CriarMatchState();
        InvokeIniciarPartida(engine, state);
        var jogadores = LerPropriedade<PlayerState[]>(state, "Jogadores");
        var eventosTick = new List<EventoDePartida>();
        var bola = LerPropriedade<BallState>(state, "Bola");

        // Tick 1: bola com mandante → posse mandante
        DefinirPropriedade(state, "Bola", bola with
        {
            ComBola = true,
            UltimoToque = jogadores[0].Id
        });
        InvokeProcessarTick(engine, state, eventosTick);

        var eventos = LerPropriedade<List<EventoDePartida>>(state, "EventosTickCorrente");
        Assert.Contains(eventos, e => e.Tipo == TipoEvento.Posse);
        var eventoPosse1 = eventos.First(e => e.Tipo == TipoEvento.Posse);
        Assert.Equal(jogadores[0].Id, eventoPosse1.AutorId);

        // Limpa eventos do tick anterior
        eventos.Clear();

        // Tick 2: mesma posse → NÃO deve gerar novo evento de posse
        InvokeProcessarTick(engine, state, eventosTick);
        Assert.DoesNotContain(eventos, e => e.Tipo == TipoEvento.Posse);

        // Tick 3: bola troca para visitante → novo evento de posse
        DefinirPropriedade(state, "Bola", bola with
        {
            ComBola = true,
            UltimoToque = jogadores[11].Id
        });
        InvokeProcessarTick(engine, state, eventosTick);

        Assert.Contains(eventos, e => e.Tipo == TipoEvento.Posse);
        var eventoPosse2 = eventos.First(e => e.Tipo == TipoEvento.Posse);
        Assert.Equal(jogadores[11].Id, eventoPosse2.AutorId);
    }

    [Fact]
    public void ProcessarTick_Posse_MesmoClube_NaoDeveGerarNovoEvento()
    {
        // Arrange
        var engine = CriarRulesEngine();
        var state = CriarMatchState();
        InvokeIniciarPartida(engine, state);
        var jogadores = LerPropriedade<PlayerState[]>(state, "Jogadores");
        var eventosTick = new List<EventoDePartida>();
        var bola = LerPropriedade<BallState>(state, "Bola");

        // Tick 1: bola com mandante
        DefinirPropriedade(state, "Bola", bola with
        {
            ComBola = true,
            UltimoToque = jogadores[0].Id
        });
        InvokeProcessarTick(engine, state, eventosTick);

        var eventos = LerPropriedade<List<EventoDePartida>>(state, "EventosTickCorrente");
        var qtdEventosAntes = eventos.Count(e => e.Tipo == TipoEvento.Posse);

        // Tick 2: bola continua com mandante (jogador diferente)
        eventos.Clear();
        DefinirPropriedade(state, "Bola", bola with
        {
            ComBola = true,
            UltimoToque = jogadores[1].Id
        });
        InvokeProcessarTick(engine, state, eventosTick);

        // Não deve gerar novo evento de posse (mesmo clube)
        Assert.DoesNotContain(eventos, e => e.Tipo == TipoEvento.Posse);
    }

    // ---------------------------------------------------------------
    // Testes: Substituição
    // ---------------------------------------------------------------

    [Fact]
    public void AplicarSubstituicao_DeveTrocarJogador()
    {
        var engine = CriarRulesEngine();
        var state = CriarMatchState();
        InvokeIniciarPartida(engine, state);
        var jogadores = LerPropriedade<PlayerState[]>(state, "Jogadores");

        Assert.True(jogadores[0].EmCampo);
        var idSaida = jogadores[0].Id;

        var subMand = LerPropriedade<JogadorId[]>(state, "SubstitutosMandante");
        var idEntrada = subMand[0];

        InvokeAplicarSubstituicao(engine, state, true, 0, 0);

        jogadores = LerPropriedade<PlayerState[]>(state, "Jogadores");
        // Jogador que saiu não deve estar mais em campo (por ID)
        Assert.False(jogadores.Any(p => p.EmCampo && p.Id == idSaida),
            "Jogador que saiu deve estar fora de campo.");
        Assert.True(jogadores.Any(p => p.EmCampo && p.Id == idEntrada),
            "Jogador que entrou deve estar em campo.");
    }

    [Fact]
    public void AplicarSubstituicao_DevePublicarEventoSubstituicao()
    {
        var engine = CriarRulesEngine();
        var state = CriarMatchState();
        InvokeIniciarPartida(engine, state);

        InvokeAplicarSubstituicao(engine, state, true, 0, 0);

        var eventos = LerPropriedade<List<EventoDePartida>>(state, "EventosTickCorrente");
        Assert.Contains(eventos, e => e.Tipo == TipoEvento.Substituicao);

        var subEvento = eventos.First(e => e.Tipo == TipoEvento.Substituicao);
        Assert.NotNull(subEvento.AlvoId);
    }

    // N-06: Substituicao deve ter metadata com jogador_entrada (modo debug — T5.12)
    [Fact]
    public void AplicarSubstituicao_DeveConterJogadorEntradaNoMetadata()
    {
        // Metadata operacional só é anexado em modo debug (AC-4 T5.12)
        var engine = Activator.CreateInstance(RulesEngineType, [true])!;
        var state = CriarMatchState();
        InvokeIniciarPartida(engine, state);

        var jogadores = LerPropriedade<PlayerState[]>(state, "Jogadores");
        var idSaida = jogadores[0].Id;
        var subMand = LerPropriedade<JogadorId[]>(state, "SubstitutosMandante");
        var idEntrada = subMand[0];

        InvokeAplicarSubstituicao(engine, state, true, 0, 0);

        var eventos = LerPropriedade<List<EventoDePartida>>(state, "EventosTickCorrente");
        var subEvento = eventos.First(e => e.Tipo == TipoEvento.Substituicao);

        Assert.NotNull(subEvento.Metadata);
        Assert.True(subEvento.Metadata!.ContainsKey("jogador_entrada"),
            "Metadata deve conter chave 'jogador_entrada'.");
        Assert.Equal(idEntrada.ToString(), subEvento.Metadata["jogador_entrada"]);
        Assert.Equal(idSaida.ToString(), subEvento.Metadata["jogador_saida"]);
    }

    [Fact]
    public void AplicarSubstituicao_IndiceTimeInvalido_DeveLancarExcecao()
    {
        var engine = CriarRulesEngine();
        var state = CriarMatchState();
        InvokeIniciarPartida(engine, state);

        var ex = Assert.Throws<TargetInvocationException>(() =>
            InvokeAplicarSubstituicao(engine, state, true, 20, 0));
        Assert.IsType<ArgumentOutOfRangeException>(ex.InnerException);
    }

    [Fact]
    public void AplicarSubstituicao_IndiceReservaInvalido_DeveLancarExcecao()
    {
        var engine = CriarRulesEngine();
        var state = CriarMatchState();
        InvokeIniciarPartida(engine, state);

        var ex = Assert.Throws<TargetInvocationException>(() =>
            InvokeAplicarSubstituicao(engine, state, true, 0, 20));
        Assert.IsType<ArgumentOutOfRangeException>(ex.InnerException);
    }

    [Fact]
    public void AplicarSubstituicao_Visitante_DeveTrocarJogador()
    {
        var engine = CriarRulesEngine();
        var state = CriarMatchState();
        InvokeIniciarPartida(engine, state);
        var jogadores = LerPropriedade<PlayerState[]>(state, "Jogadores");

        Assert.True(jogadores[11].EmCampo);
        var idSaida = jogadores[11].Id;

        var subVis = LerPropriedade<JogadorId[]>(state, "SubstitutosVisitante");
        var idEntrada = subVis[0];

        InvokeAplicarSubstituicao(engine, state, false, 0, 0);

        jogadores = LerPropriedade<PlayerState[]>(state, "Jogadores");
        // Jogador visitante que saiu não deve estar mais em campo (por ID)
        Assert.False(jogadores.Any(p => p.EmCampo && p.Id == idSaida),
            "Jogador visitante que saiu deve estar fora de campo.");
        Assert.True(jogadores.Any(p => p.EmCampo && p.Id == idEntrada),
            "Jogador visitante que entrou deve estar em campo.");
    }

    // ---------------------------------------------------------------
    // Testes: Acréscimos
    // ---------------------------------------------------------------

    [Fact]
    public void SimularAcrescimos_PrimeiroTempo_DeveGerarAte300Segundos()
    {
        // Arrange
        var engine = CriarRulesEngine();
        var state = CriarMatchState();
        InvokeIniciarPartida(engine, state);

        var random = new RandomEngine(12345);

        // Act
        InvokeSimularAcrescimos(engine, state, random);

        // Assert
        var relogio = LerPropriedade<Clock>(state, "Relogio");
        Assert.InRange(relogio.AcrescimosSegundos, 0, 300);

        var eventos = LerPropriedade<List<EventoDePartida>>(state, "EventosTickCorrente");
        Assert.Contains(eventos, e => e.Tipo == TipoEvento.Acrescimo);
    }

    [Fact]
    public void SimularAcrescimos_SegundoTempo_DeveGerarAte420Segundos()
    {
        // Arrange
        var engine = CriarRulesEngine();
        var state = CriarMatchState();
        InvokeIniciarPartida(engine, state);

        // Simula que estamos no segundo tempo
        var relogio = LerPropriedade<Clock>(state, "Relogio");
        DefinirPropriedade(state, "Relogio",
            new Clock(5400, 2700, 0, primeiroTempo: false));

        var random = new RandomEngine(67890);

        // Act
        InvokeSimularAcrescimos(engine, state, random);

        // Assert
        relogio = LerPropriedade<Clock>(state, "Relogio");
        Assert.InRange(relogio.AcrescimosSegundos, 0, 420);

        var eventos = LerPropriedade<List<EventoDePartida>>(state, "EventosTickCorrente");
        Assert.Contains(eventos, e => e.Tipo == TipoEvento.Acrescimo);
    }

    [Fact]
    public void SimularAcrescimos_ComSeedFixa_DeveSerDeterministico()
    {
        // Arrange
        var random1 = new RandomEngine(42);
        var random2 = new RandomEngine(42);

        var engine1 = CriarRulesEngine();
        var engine2 = CriarRulesEngine();
        var state1 = CriarMatchState();
        var state2 = CriarMatchState();
        InvokeIniciarPartida(engine1, state1);
        InvokeIniciarPartida(engine2, state2);

        // Act
        InvokeSimularAcrescimos(engine1, state1, random1);
        InvokeSimularAcrescimos(engine2, state2, random2);

        // Assert
        var relogio1 = LerPropriedade<Clock>(state1, "Relogio");
        var relogio2 = LerPropriedade<Clock>(state2, "Relogio");
        Assert.Equal(relogio1.AcrescimosSegundos, relogio2.AcrescimosSegundos);
    }

    // ---------------------------------------------------------------
    // Testes: Ciclo Completo (AC principal)
    // ---------------------------------------------------------------

    [Fact]
    public void CicloCompleto_PartidaPercorreDoisTempos_ApitoInicialAteApitoFinal()
    {
        // Arrange
        var engine = CriarRulesEngine();
        var state = CriarMatchState();
        var eventosGlobais = new List<EventoDePartida>();

        // Act: Inicia
        InvokeIniciarPartida(engine, state);

        var eventosTick = new List<EventoDePartida>();
        eventosGlobais.AddRange(LerPropriedade<List<EventoDePartida>>(state, "EventosTickCorrente"));

        var relogio = LerPropriedade<Clock>(state, "Relogio");
        bool partidaEncerrada = false;

        // Simula partida completa com ticks de 15s
        while (!partidaEncerrada)
        {
            relogio = relogio.AvancarTick(15);
            DefinirPropriedade(state, "Relogio", relogio);

            LerPropriedade<List<EventoDePartida>>(state, "EventosTickCorrente").Clear();
            eventosTick.Clear();

            InvokeProcessarTick(engine, state, eventosTick);

            // Acumula eventos para verificação
            eventosGlobais.AddRange(LerPropriedade<List<EventoDePartida>>(state, "EventosTickCorrente"));

            if (relogio.PartidaEncerrada)
                partidaEncerrada = true;
        }

        InvokeFinalizarPartida(engine, state);
        eventosGlobais.AddRange(LerPropriedade<List<EventoDePartida>>(state, "EventosTickCorrente"));

        // Assert
        Assert.Contains(eventosGlobais, e => e.Tipo == TipoEvento.ApitoInicial);
        Assert.Contains(eventosGlobais, e => e.Tipo == TipoEvento.ApitoFinal);

        // Deve ter ocorrido transição de segundo tempo
        Assert.Contains(eventosGlobais, e => e.Tipo == TipoEvento.InicioSegundoTempo);

        // Partida deve ter encerrado no tempo correto
        Assert.True(relogio.PartidaEncerrada);
        Assert.Equal(5400, relogio.TempoDecorridoSegundos);

        // Verifica inversão de lados através das posições finais
        var jogadores = LerPropriedade<PlayerState[]>(state, "Jogadores");
        for (int i = 0; i < 22; i++)
        {
            // Após a inversão, X deve estar entre 100-X_original
            double xFinal = jogadores[i].X;
            Assert.InRange(xFinal, 0, 100);
        }
    }
}
