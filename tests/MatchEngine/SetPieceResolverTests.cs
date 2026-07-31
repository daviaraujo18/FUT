using System.Reflection;
using FutSimulator.Core;
using FutSimulator.MatchEngine;
using FutSimulator.Season;
using FutSimulator.World;

namespace FutSimulator.Tests.MatchEngine;

public class SetPieceResolverTests
{
    private static readonly Assembly MatchEngineAssembly = typeof(BallState).Assembly;

    private static readonly Type SetPieceResolverType =
        MatchEngineAssembly.GetType("FutSimulator.MatchEngine.SetPieceResolver")
        ?? throw new InvalidOperationException("SetPieceResolver not found");

    private static readonly Type SetPieceTipoType =
        MatchEngineAssembly.GetType("FutSimulator.MatchEngine.SetPieceTipo")
        ?? throw new InvalidOperationException("SetPieceTipo not found");

    private static readonly Type RulesEngineType =
        MatchEngineAssembly.GetType("FutSimulator.MatchEngine.RulesEngine")
        ?? throw new InvalidOperationException("RulesEngine not found");

    private static readonly Type MatchStateType =
        MatchEngineAssembly.GetType("FutSimulator.MatchEngine.MatchState")
        ?? throw new InvalidOperationException("MatchState not found");

    private static readonly MethodInfo ResolverMethod =
        SetPieceResolverType.GetMethod("Resolver",
            BindingFlags.Instance | BindingFlags.Public,
            new[] {
                typeof(PlayerState[]), typeof(BallState), typeof(Clock), typeof(long)
            })
        ?? throw new InvalidOperationException("SetPieceResolver.Resolver not found");

    private static readonly PropertyInfo MatchStateJogadoresProp =
        MatchStateType.GetProperty("Jogadores")!;
    private static readonly PropertyInfo MatchStateBolaProp =
        MatchStateType.GetProperty("Bola")!;
    private static readonly PropertyInfo MatchStateEventosProp =
        MatchStateType.GetProperty("EventosTickCorrente")!;
    private static readonly PropertyInfo MatchStatePosseProp =
        MatchStateType.GetProperty("Posse")!;

    private static readonly MethodInfo CriarMatchStateMethod =
        MatchStateType.GetMethod("Criar",
            BindingFlags.Static | BindingFlags.NonPublic,
            new[] { typeof(MatchSetupRequest), typeof(Formacao), typeof(Formacao), typeof(IRandomEngine) })
        ?? throw new InvalidOperationException("MatchState.Criar not found");

    private static readonly object EscanteioEnum;
    private static readonly object LateralEnum;
    private static readonly object TiroDeMetaEnum;
    private static readonly object NenhumEnum;

    static SetPieceResolverTests()
    {
        EscanteioEnum = Enum.Parse(SetPieceTipoType, "Escanteio");
        LateralEnum = Enum.Parse(SetPieceTipoType, "Lateral");
        TiroDeMetaEnum = Enum.Parse(SetPieceTipoType, "TiroDeMeta");
        NenhumEnum = Enum.Parse(SetPieceTipoType, "Nenhum");
    }

    private static PlayerState[] CriarJogadoresPadrao()
    {
        var jogadores = new PlayerState[22];
        for (int i = 0; i < 22; i++)
        {
            jogadores[i] = new PlayerState(
                JogadorId.From(i < 11 ? $"mand_{i}" : $"vis_{i - 11}"),
                30 + (i * 3) % 40, 34, 0, 0, 0, true, false);
        }
        return jogadores;
    }

    private static (object tipo, BallState novaBola, Possession novaPosse,
                    List<EventoDePartida> eventos) InvokeResolver(
        PlayerState[] jogadores, BallState bola, Clock relogio, long timestamp)
    {
        var resolver = Activator.CreateInstance(SetPieceResolverType)!;

        // Resolver returns ValueTuple<(SetPieceTipo, BallState, Possession, List<EventoDePartida>)>
        // Reflection unwraps it
        var result = ResolverMethod.Invoke(resolver, [jogadores, bola, relogio, timestamp])!;

        var tupleType = result.GetType();
        var tipo = tupleType.GetField("Item1")!.GetValue(result)!;
        var novaBola = (BallState)tupleType.GetField("Item2")!.GetValue(result)!;
        var novaPosse = (Possession)tupleType.GetField("Item3")!.GetValue(result)!;
        var eventos = (List<EventoDePartida>)tupleType.GetField("Item4")!.GetValue(result)!;

        return (tipo, novaBola, novaPosse, eventos);
    }

    // ================================================================
    // Escanteio tests
    // ================================================================

    [Fact]
    public void Escanteio_FundoDireito_PrimeiroTempo_VisitanteTocouPorUltimo()
    {
        var jogadores = CriarJogadoresPadrao();
        // 1º tempo: Mandante ataca direita (X=100 é o ataque mandante) e o
        // Visitante é o defensor da linha. Defensor tocou por último e a bola
        // saiu em X=100 → Escanteio para o Mandante (atacante da linha).
        var relogio = new Clock(5400, 60, 60, primeiroTempo: true);
        var bola = new BallState(102, 34, 0, 0, false, JogadorId.From("vis_0"));

        var (tipo, novaBola, posse, eventos) = InvokeResolver(jogadores, bola, relogio, 60000L);

        Assert.Equal(EscanteioEnum, tipo);
        Assert.Equal(100.0, novaBola.X);
        Assert.Equal(68.0, novaBola.Y);
        Assert.Equal(Possession.Mandante, posse);
        Assert.Contains(eventos, e => e.Tipo == TipoEvento.Escanteio);
    }

    [Fact]
    public void Escanteio_FundoDireito_SegundoTempo_MandanteTocouPorUltimo_Defensor()
    {
        var jogadores = CriarJogadoresPadrao();
        // 2º tempo: Visitante ataca direita (X=100) e o Mandante é o defensor
        // da linha. Defensor (mandante) tocou por último e a bola saiu em X=100
        // → Escanteio para o Visitante (atacante da linha).
        var relogio = new Clock(5400, 5401, 5401, primeiroTempo: false);
        var bola = new BallState(102, 34, 0, 0, false, JogadorId.From("mand_0"));

        var (tipo, novaBola, posse, eventos) = InvokeResolver(jogadores, bola, relogio, 60000L);

        Assert.Equal(EscanteioEnum, tipo);
        Assert.Equal(100.0, novaBola.X);
        Assert.Equal(68.0, novaBola.Y);
        Assert.Equal(Possession.Visitante, posse);
        Assert.Contains(eventos, e => e.Tipo == TipoEvento.Escanteio);
    }

    [Fact]
    public void TiroDeMeta_FundoDireito_SegundoTempo_VisitanteTocouPorUltimo()
    {
        var jogadores = CriarJogadoresPadrao();
        // 2º tempo: Visitante ataca direita (X=100) e o Mandante defende a linha.
        // Atacante (visitante) tocou por último e a bola saiu em X=100 →
        // Tiro de Meta para o Mandante, cobrado na própria linha (X=95).
        var relogio = new Clock(5400, 5401, 5401, primeiroTempo: false);
        var bola = new BallState(102, 34, 0, 0, false, JogadorId.From("vis_0"));

        var (tipo, novaBola, posse, eventos) = InvokeResolver(jogadores, bola, relogio, 60000L);

        Assert.Equal(TiroDeMetaEnum, tipo);
        Assert.Equal(95.0, novaBola.X);
        Assert.Equal(34.0, novaBola.Y);
        Assert.Equal(Possession.Mandante, posse);
        Assert.Contains(eventos, e => e.Tipo == TipoEvento.TiroDeMeta);
    }

    // ================================================================
    // Tiro de Meta tests
    // ================================================================

    [Fact]
    public void TiroDeMeta_FundoDireito_VisitanteDefende()
    {
        var jogadores = CriarJogadoresPadrao();
        // 1º tempo: Visitante defende X=100, Mandante ataca X=100
        // Mandante tocou por último e bola saiu em X=100 → Tiro de Meta para Visitante
        var relogio = new Clock(5400, 60, 60, primeiroTempo: true);
        var bola = new BallState(102, 34, 0, 0, false, JogadorId.From("mand_0"));

        var (tipo, novaBola, posse, eventos) = InvokeResolver(jogadores, bola, relogio, 60000L);

        Assert.Equal(TiroDeMetaEnum, tipo);
        Assert.Equal(95.0, novaBola.X);
        Assert.Equal(34.0, novaBola.Y);
        Assert.Equal(Possession.Visitante, posse);
        Assert.Contains(eventos, e => e.Tipo == TipoEvento.TiroDeMeta);
    }

    [Fact]
    public void TiroDeMeta_FundoEsquerdo_MandanteDefende()
    {
        var jogadores = CriarJogadoresPadrao();
        // 1º tempo: Mandante defende X=0, Visitante ataca X=0
        // Visitante tocou por último e bola saiu em X=0 → Tiro de Meta para Mandante
        var relogio = new Clock(5400, 60, 60, primeiroTempo: true);
        var bola = new BallState(-2, 34, 0, 0, false, JogadorId.From("vis_0"));

        var (tipo, novaBola, posse, eventos) = InvokeResolver(jogadores, bola, relogio, 60000L);

        Assert.Equal(TiroDeMetaEnum, tipo);
        Assert.Equal(5.0, novaBola.X);
        Assert.Equal(34.0, novaBola.Y);
        Assert.Equal(Possession.Mandante, posse);
        Assert.Contains(eventos, e => e.Tipo == TipoEvento.TiroDeMeta);
    }

    // ================================================================
    // Lateral tests
    // ================================================================

    [Fact]
    public void Lateral_LinhaSuperior_TimeQueNaoTocouCobra()
    {
        var jogadores = CriarJogadoresPadrao();
        var relogio = new Clock(5400, 60, 60, primeiroTempo: true);
        // Mandante tocou por último → Visitante cobra lateral
        var bola = new BallState(50, 70, 0, 0, false, JogadorId.From("mand_0"));

        var (tipo, novaBola, posse, eventos) = InvokeResolver(jogadores, bola, relogio, 60000L);

        Assert.Equal(LateralEnum, tipo);
        Assert.Equal(50.0, novaBola.X);
        Assert.Equal(68.0, novaBola.Y);
        Assert.Equal(Possession.Visitante, posse);
        Assert.Contains(eventos, e => e.Tipo == TipoEvento.Lateral);
    }

    [Fact]
    public void Lateral_LinhaInferior_VisitanteTocou_CobraMandante()
    {
        var jogadores = CriarJogadoresPadrao();
        var relogio = new Clock(5400, 60, 60, primeiroTempo: true);
        // Visitante tocou por último → Mandante cobra lateral
        var bola = new BallState(50, -5, 0, 0, false, JogadorId.From("vis_0"));

        var (tipo, novaBola, posse, eventos) = InvokeResolver(jogadores, bola, relogio, 60000L);

        Assert.Equal(LateralEnum, tipo);
        Assert.Equal(50.0, novaBola.X);
        Assert.Equal(0.0, novaBola.Y);
        Assert.Equal(Possession.Mandante, posse);
        Assert.Contains(eventos, e => e.Tipo == TipoEvento.Lateral);
    }

    // ================================================================
    // Bola dentro de campo
    // ================================================================

    [Fact]
    public void BolaDentroDeCampo_NenhumSetPiece()
    {
        var jogadores = CriarJogadoresPadrao();
        var relogio = new Clock(5400, 60, 60, primeiroTempo: true);
        var bola = new BallState(50, 34, 0, 0, false, JogadorId.From("mand_0"));

        var (tipo, _, _, _) = InvokeResolver(jogadores, bola, relogio, 60000L);

        Assert.Equal(NenhumEnum, tipo); // Bola dentro → SetPieceTipo.Nenhum
    }

    // ================================================================
    // RulesEngine integration tests
    // ================================================================

    private static object CriarMatchState()
    {
        var (request, formM, formV, random) = CriarSetupBasico();
        return CriarMatchStateMethod.Invoke(null, [request, formM, formV, random])!;
    }

    private static (MatchSetupRequest, Formacao, Formacao, IRandomEngine) CriarSetupBasico()
    {
        var formMand = Formacao.Criar("4-4-2").Value;
        var formVis = Formacao.Criar("4-4-2").Value;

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
            MatchSeed: 12345UL,
            PartidaIndex: 0);

        var random = new RandomEngine(42);
        return (request, formMand, formVis, random);
    }

    [Fact]
    public void RulesEngine_Escanteio_AtualizaEstado()
    {
        var rulesEngine = Activator.CreateInstance(RulesEngineType)!;
        var matchState = CriarMatchState();

        // Force ball out at X=100 with VISITANTE (defensor da linha, 1st half)
        // last touch → Escanteio para o Mandante (atacante da linha)
        MatchStateBolaProp.SetValue(matchState,
            new BallState(102, 34, 0, 0, false, JogadorId.From("vis_t_0")));

        var processarMethod = RulesEngineType.GetMethod("ProcessarSetPieces",
            BindingFlags.Instance | BindingFlags.NonPublic,
            new[] { MatchStateType })!;

        var result = processarMethod.Invoke(rulesEngine, [matchState]);

        var bola = (BallState)MatchStateBolaProp.GetValue(matchState)!;
        var posse = (Possession)MatchStatePosseProp.GetValue(matchState)!;
        var eventos = (List<EventoDePartida>)MatchStateEventosProp.GetValue(matchState)!;

        // Result should be nullable SetPieceTipo; we check the state was updated
        Assert.NotNull(result);
        Assert.Equal(100.0, bola.X);
        Assert.Equal(68.0, bola.Y);
        Assert.Equal(Possession.Mandante, posse);
        Assert.Contains(eventos, e => e.Tipo == TipoEvento.Escanteio);
    }

    [Fact]
    public void RulesEngine_BolaEmJogo_RetornaNull()
    {
        var rulesEngine = Activator.CreateInstance(RulesEngineType)!;
        var matchState = CriarMatchState();

        // Ball inside field
        MatchStateBolaProp.SetValue(matchState, new BallState(50, 34, 0, 0, false, null));

        var processarMethod = RulesEngineType.GetMethod("ProcessarSetPieces",
            BindingFlags.Instance | BindingFlags.NonPublic,
            new[] { MatchStateType })!;

        var result = processarMethod.Invoke(rulesEngine, [matchState]);

        Assert.Null(result);
    }
}
