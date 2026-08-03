using System.Reflection;
using FutSimulator.Core;
using FutSimulator.MatchEngine;
using FutSimulator.Season;
using FutSimulator.World;

namespace FutSimulator.Tests.MatchEngine;

/// <summary>
/// Testes de regressão do Bug Fixes — Bug Finder Round 2 (Sprint 5).
///
/// RF-18 (IFAB Leis 16/17): último toque do ATACANTE na linha de fundo do
/// ataque → TIRO DE META para o defensor; último toque do DEFENSOR →
/// ESCANTEIO para o atacante da linha. Inclui o espelhamento do 2º tempo
/// (tiro de meta é cobrado da linha de fundo onde a bola saiu).
///
/// Tipos internos do MatchEngine são acessados apenas via reflexão (RN-06).
/// Todos os cenários usam seeds/valores fixos — a suíte é determinística (RN-30).
/// </summary>
public class BugFixesRound2Tests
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

    private static readonly MethodInfo ResolverComDebugMethod =
        SetPieceResolverType.GetMethod("Resolver",
            BindingFlags.Instance | BindingFlags.Public,
            new[] {
                typeof(PlayerState[]), typeof(BallState), typeof(Clock), typeof(long), typeof(bool), typeof(ulong)
            })
        ?? throw new InvalidOperationException("SetPieceResolver.Resolver(6-arg) not found");

    private static readonly MethodInfo CriarMatchStateMethod =
        MatchStateType.GetMethod("Criar",
            BindingFlags.Static | BindingFlags.NonPublic,
            new[] { typeof(MatchSetupRequest), typeof(Formacao), typeof(Formacao), typeof(IRandomEngine) })
        ?? throw new InvalidOperationException("MatchState.Criar not found");

    private static readonly MethodInfo ProcessarSetPiecesMethod =
        RulesEngineType.GetMethod("ProcessarSetPieces",
            BindingFlags.Instance | BindingFlags.NonPublic,
            new[] { MatchStateType })
        ?? throw new InvalidOperationException("RulesEngine.ProcessarSetPieces not found");

    private static readonly PropertyInfo MatchStateBolaProp = MatchStateType.GetProperty("Bola")!;
    private static readonly PropertyInfo MatchStatePosseProp = MatchStateType.GetProperty("Posse")!;
    private static readonly PropertyInfo MatchStateEventosProp = MatchStateType.GetProperty("EventosTickCorrente")!;

    private static readonly object EscanteioEnum = Enum.Parse(SetPieceTipoType, "Escanteio");
    private static readonly object TiroDeMetaEnum = Enum.Parse(SetPieceTipoType, "TiroDeMeta");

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
        var result = ResolverMethod.Invoke(resolver, [jogadores, bola, relogio, timestamp])!;

        var tupleType = result.GetType();
        return (
            tupleType.GetField("Item1")!.GetValue(result)!,
            (BallState)tupleType.GetField("Item2")!.GetValue(result)!,
            (Possession)tupleType.GetField("Item3")!.GetValue(result)!,
            (List<EventoDePartida>)tupleType.GetField("Item4")!.GetValue(result)!);
    }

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

    // ================================================================
    // RF-18 — Regra oficial: atacante toca → tiro de meta (2º tempo)
    // ================================================================

    [Fact]
    public void SetPiece_FundoEsquerdo_SegundoTempo_AtacanteMandanteTocou_TiroDeMetaVisitante()
    {
        // 2º tempo: mandante ataca à esquerda (X=0). Atacante (mand_0) tocou
        // por último e a bola saiu em X=0 → Tiro de Meta para o visitante
        // (defensor da linha), cobrado na pequena área esquerda (X=5).
        var jogadores = CriarJogadoresPadrao();
        var relogio = new Clock(5400, 5401, 5401, primeiroTempo: false);
        var bola = new BallState(-2, 34, 0, 0, false, JogadorId.From("mand_0"));

        var (tipo, novaBola, posse, eventos) = InvokeResolver(jogadores, bola, relogio, 60000L);

        Assert.Equal(TiroDeMetaEnum, tipo);
        Assert.Equal(5.0, novaBola.X);
        Assert.Equal(34.0, novaBola.Y);
        Assert.Equal(Possession.Visitante, posse);
        Assert.Contains(eventos, e => e.Tipo == TipoEvento.TiroDeMeta);
    }

    // ================================================================
    // RF-18 — Integração RulesEngine (fluxo real)
    // ================================================================

    [Fact]
    public void RulesEngine_PrimeiroTempo_AtacanteTocouPorUltimo_GeraTiroDeMeta()
    {
        // Bola sai em X=100 no 1º tempo com o MANDANTE (atacante da linha)
        // tocando por último → TIRO DE META para o visitante em X=95.
        var rulesEngine = Activator.CreateInstance(RulesEngineType)!;
        var matchState = CriarMatchState();

        MatchStateBolaProp.SetValue(matchState,
            new BallState(102, 34, 0, 0, false, JogadorId.From("mand_t_0")));

        ProcessarSetPiecesMethod.Invoke(rulesEngine, [matchState]);

        var bola = (BallState)MatchStateBolaProp.GetValue(matchState)!;
        var posse = (Possession)MatchStatePosseProp.GetValue(matchState)!;
        var eventos = (List<EventoDePartida>)MatchStateEventosProp.GetValue(matchState)!;

        Assert.Equal(95.0, bola.X);
        Assert.Equal(34.0, bola.Y);
        Assert.Equal(Possession.Visitante, posse);
        Assert.Contains(eventos, e => e.Tipo == TipoEvento.TiroDeMeta);
    }

    [Fact]
    public void RulesEngine_PrimeiroTempo_DefensorTocouPorUltimo_GeraEscanteio()
    {
        // Bola sai em X=100 no 1º tempo com o VISITANTE (defensor da linha)
        // tocando por último → ESCANTEIO para o mandante em X=100.
        var rulesEngine = Activator.CreateInstance(RulesEngineType)!;
        var matchState = CriarMatchState();

        MatchStateBolaProp.SetValue(matchState,
            new BallState(102, 34, 0, 0, false, JogadorId.From("vis_t_0")));

        ProcessarSetPiecesMethod.Invoke(rulesEngine, [matchState]);

        var bola = (BallState)MatchStateBolaProp.GetValue(matchState)!;
        var posse = (Possession)MatchStatePosseProp.GetValue(matchState)!;
        var eventos = (List<EventoDePartida>)MatchStateEventosProp.GetValue(matchState)!;

        Assert.Equal(100.0, bola.X);
        Assert.Equal(68.0, bola.Y);
        Assert.Equal(Possession.Mandante, posse);
        Assert.Contains(eventos, e => e.Tipo == TipoEvento.Escanteio);
    }

    [Fact]
    public void SetPiece_ModoDebug_TiroDeMeta_ContemTipoReinicio()
    {
        // O evento gerado pelo fluxo corrigido carrega o metadata de debug
        // com tipo_reinicio = "tiro_de_meta" (T5.12).
        var jogadores = CriarJogadoresPadrao();
        var relogio = new Clock(5400, 60, 60, primeiroTempo: true);
        var bola = new BallState(102, 34, 0, 0, false, JogadorId.From("mand_0"));

        var resolver = Activator.CreateInstance(SetPieceResolverType)!;
        var result = ResolverComDebugMethod.Invoke(resolver, [jogadores, bola, relogio, 60000L, true, 0UL])!;
        var eventos = (List<EventoDePartida>)result.GetType().GetField("Item4")!.GetValue(result)!;

        var tdmEv = eventos.First(e => e.Tipo == TipoEvento.TiroDeMeta);
        Assert.NotNull(tdmEv.Metadata);
        Assert.Equal("tiro_de_meta", tdmEv.Metadata!["tipo_reinicio"]);
        Assert.Equal("visitante", tdmEv.Metadata!["time_cobra"]);
    }
}
