using System.Reflection;
using FutSimulator.Core;
using FutSimulator.MatchEngine;
using FutSimulator.Season;
using FutSimulator.World;

namespace FutSimulator.Tests.MatchEngine;

public class OffsideDetectorTests
{
    private static readonly Assembly MatchEngineAssembly = typeof(BallState).Assembly;

    private static readonly Type OffsideDetectorType =
        MatchEngineAssembly.GetType("FutSimulator.MatchEngine.OffsideDetector")
        ?? throw new InvalidOperationException("OffsideDetector not found");

    private static readonly Type RulesEngineType =
        MatchEngineAssembly.GetType("FutSimulator.MatchEngine.RulesEngine")
        ?? throw new InvalidOperationException("RulesEngine not found");

    private static readonly Type MatchStateType =
        MatchEngineAssembly.GetType("FutSimulator.MatchEngine.MatchState")
        ?? throw new InvalidOperationException("MatchState not found");

    private static readonly MethodInfo VerificarImpedimentoDetectorMethod =
        OffsideDetectorType.GetMethod("VerificarImpedimento",
            BindingFlags.Instance | BindingFlags.Public,
            new[] {
                typeof(PlayerState[]), typeof(int), typeof(double),
                typeof(bool), typeof(bool)
            })
        ?? throw new InvalidOperationException("OffsideDetector.VerificarImpedimento not found");

    private static readonly PropertyInfo MatchStateJogadoresProp =
        MatchStateType.GetProperty("Jogadores")!;
    private static readonly PropertyInfo MatchStateBolaProp =
        MatchStateType.GetProperty("Bola")!;
    private static readonly PropertyInfo MatchStateEventosProp =
        MatchStateType.GetProperty("EventosTickCorrente")!;
    private static readonly PropertyInfo MatchStatePosseProp =
        MatchStateType.GetProperty("Posse")!;

    // Resolvido sob demanda porque RulesEngine pode ter overloads conflitantes
    private static MethodInfo ResolverRulesEngineImpedimento()
    {
        return RulesEngineType.GetMethod("VerificarImpedimento",
            BindingFlags.Instance | BindingFlags.NonPublic,
            new[] { MatchStateType, typeof(int), typeof(bool) })
            ?? throw new InvalidOperationException("RulesEngine.VerificarImpedimento not found");
    }

    private static readonly MethodInfo CriarMatchStateMethod =
        MatchStateType.GetMethod("Criar",
            BindingFlags.Static | BindingFlags.NonPublic,
            new[] { typeof(MatchSetupRequest), typeof(Formacao), typeof(Formacao), typeof(IRandomEngine) })
        ?? throw new InvalidOperationException("MatchState.Criar not found");

    // ================================================================
    // Pure OffsideDetector tests (no MatchState)
    // ================================================================

    private static PlayerState[] CriarJogadoresParaOffside(
        double xDefensor1, double xDefensor2, double xAtacante, bool atacaDireita)
    {
        var jogadores = new PlayerState[22];

        // Mandante (indices 0-10) — posição neutra que não interfere na linha de
        // impedimento quando mandante é o time defensor (atacaDireita=false): o
        // gol do mandante fica em X=0, logo um "bystander" seguro (não faz parte
        // da dupla de defensores explicitamente testada) deve ficar longe do
        // próprio gol (X alto) para nunca ser confundido com o último/penúltimo
        // defensor real.
        for (int i = 0; i < 11; i++)
        {
            jogadores[i] = new PlayerState(JogadorId.From($"mand_{i}"),
                85.0, 34.0, 0, 0, 0, true, false);
        }

        // Visitante (indices 11-21) — posição neutra simétrica: o gol do
        // visitante fica em X=100, logo um "bystander" seguro deve ficar com X
        // baixo (longe do próprio gol) para não interferir quando visitante é o
        // time defensor (atacaDireita=true).
        for (int i = 0; i < 11; i++)
        {
            jogadores[11 + i] = new PlayerState(JogadorId.From($"vis_{i}"),
                15.0, 34.0, 0, 0, 0, true, false);
        }

        if (atacaDireita)
        {
            // If atacaDireita = true, the attacking team is mandante (indices 0-10)
            // Defenders: visitante (indices 11-21)
            // Receiver: mandante (index 3)
            // Move receiver to xAtacante (in opponent half)
            jogadores[3] = new PlayerState(JogadorId.From("mand_3"),
                xAtacante, 34.0, 0, 0, 0, true, false);
            // Set defenders (visitante) positions
            jogadores[11] = new PlayerState(JogadorId.From("vis_0"), // GK
                xDefensor1, 34.0, 0, 0, 0, true, false);
            jogadores[12] = new PlayerState(JogadorId.From("vis_1"), // last defender
                xDefensor2, 34.0, 0, 0, 0, true, false);
        }
        else
        {
            // If atacaDireita = false, the attacking team is visitante (indices 11-21)
            // Defenders: mandante (indices 0-10)
            // Receiver: visitante (index 14)
            jogadores[14] = new PlayerState(JogadorId.From("vis_3"),
                xAtacante, 34.0, 0, 0, 0, true, false);
            // Set defenders (mandante) positions
            jogadores[0] = new PlayerState(JogadorId.From("mand_0"), // GK
                xDefensor1, 34.0, 0, 0, 0, true, false);
            jogadores[1] = new PlayerState(JogadorId.From("mand_1"),
                xDefensor2, 34.0, 0, 0, 0, true, false);
        }

        return jogadores;
    }

    [Fact]
    public void Offside_AtacanteAtrasDaLinhaDefensiva_Impedido()
    {
        var detector = Activator.CreateInstance(OffsideDetectorType)!;

        // Ataca direita (gol do visitante em X=100): goleiro (mais recuado) em
        // X=90, penúltimo defensor (linha de impedimento) em X=50, atacante em
        // X=60 (além do penúltimo defensor).
        var jogadores = CriarJogadoresParaOffside(xDefensor1: 90, xDefensor2: 50, xAtacante: 60, atacaDireita: true);

        bool impedido = (bool)VerificarImpedimentoDetectorMethod.Invoke(detector,
            [jogadores, 3, 45.0, true, false])!;

        Assert.True(impedido, "Atacante atrás da linha defensiva deveria estar impedido");
    }

    [Fact]
    public void Offside_AtacanteNoProprioCampo_NaoImpedido()
    {
        var detector = Activator.CreateInstance(OffsideDetectorType)!;

        // Atacante na própria metade (X=45, meio=50)
        var jogadores = CriarJogadoresParaOffside(xDefensor1: 70, xDefensor2: 75, xAtacante: 45, atacaDireita: true);

        bool impedido = (bool)VerificarImpedimentoDetectorMethod.Invoke(detector,
            [jogadores, 3, 50.0, true, false])!;

        Assert.False(impedido, "Atacante no próprio campo não deveria estar impedido");
    }

    [Fact]
    public void Offside_JogadorAlinhadoComPenultimoDefensor_NaoImpedido()
    {
        var detector = Activator.CreateInstance(OffsideDetectorType)!;

        // Atacante alinhado com segundo último defensor (X=50); goleiro
        // (mais recuado) em X=90.
        var jogadores = CriarJogadoresParaOffside(xDefensor1: 90, xDefensor2: 50, xAtacante: 50, atacaDireita: true);

        bool impedido = (bool)VerificarImpedimentoDetectorMethod.Invoke(detector,
            [jogadores, 3, 45.0, true, false])!;

        Assert.False(impedido, "Atacante alinhado com penúltimo defensor não deveria estar impedido");
    }

    [Fact]
    public void Offside_ExcecaoEscanteio_NaoImpedido()
    {
        var detector = Activator.CreateInstance(OffsideDetectorType)!;

        var jogadores = CriarJogadoresParaOffside(xDefensor1: 90, xDefensor2: 50, xAtacante: 60, atacaDireita: true);

        bool impedido = (bool)VerificarImpedimentoDetectorMethod.Invoke(detector,
            [jogadores, 3, 45.0, true, true])!;

        Assert.False(impedido, "Escanteio/tiro de meta/lateral não podem gerar impedimento");
    }

    [Fact]
    public void Offside_BolaNaFrenteDoAtacante_NaoImpedido()
    {
        var detector = Activator.CreateInstance(OffsideDetectorType)!;

        // Atacante atrás da bola (X=50, bola está em X=55, atacante não está na frente da bola)
        var jogadores = CriarJogadoresParaOffside(xDefensor1: 70, xDefensor2: 75, xAtacante: 50, atacaDireita: true);

        bool impedido = (bool)VerificarImpedimentoDetectorMethod.Invoke(detector,
            [jogadores, 3, 55.0, true, false])!;

        Assert.False(impedido, "Atacante atrás da bola não deveria estar impedido");
    }

    [Fact]
    public void Offside_AtacanteVisitanteAtrasDefesaMandante_Impedido()
    {
        var detector = Activator.CreateInstance(OffsideDetectorType)!;

        // atacaDireita=false: visitante ataca esquerda (gol do mandante em X=0).
        // Goleiro (mais recuado) em X=10, penúltimo defensor (linha de
        // impedimento) em X=50, atacante visitante em X=40 (atrás da linha).
        var jogadores = CriarJogadoresParaOffside(
            xDefensor1: 10, xDefensor2: 50, xAtacante: 40, atacaDireita: false);

        bool impedido = (bool)VerificarImpedimentoDetectorMethod.Invoke(detector,
            [jogadores, 14, 55.0, false, false])!;

        Assert.True(impedido, "Visitante atrás da defesa mandante deveria estar impedido");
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
    public void RulesEngine_Impedimento_GeraEventoEAtualizaEstado()
    {
        var rulesEngine = Activator.CreateInstance(RulesEngineType)!;
        var matchState = CriarMatchState();

        // Force positions for a clear offside scenario: mandante ataca direita (1º tempo)
        var jogadores = (PlayerState[])MatchStateJogadoresProp.GetValue(matchState)!;

        // Position all mandante players back
        for (int i = 0; i < 11; i++)
            jogadores[i] = jogadores[i] with { X = 20 + i * 2 };

        // Set receiver (mand_t_3) at X=65 — in opponent half, beyond defenders
        jogadores[3] = jogadores[3] with { X = 65, Y = 34 };

        // Position visitante defenders: GK at X=90, last defender at X=50
        jogadores[11] = jogadores[11] with { X = 90, Y = 34 }; // GK
        jogadores[12] = jogadores[12] with { X = 50, Y = 34 }; // defender

        // Os demais jogadores do visitante (13-21) são criados por
        // MatchState.Criar com posições reais de formação (clamp [68,92], perto
        // do próprio gol em X=100) — precisam ser afastados da linha de gol para
        // não serem confundidos com o penúltimo defensor real (X=50) definido
        // acima. Reposiciona-os para o próprio campo ofensivo (X baixo).
        for (int i = 13; i <= 21; i++)
            jogadores[i] = jogadores[i] with { X = 15, Y = 34 };

        // Ball at X=45
        MatchStateBolaProp.SetValue(matchState, new BallState(45, 34, 10, 0, true, JogadorId.From("mand_t_0")));

        var processarMethod = ResolverRulesEngineImpedimento();

        bool impedido = (bool)processarMethod.Invoke(rulesEngine,
            [matchState, 3, false])!;

        var eventos = (List<EventoDePartida>)MatchStateEventosProp.GetValue(matchState)!;
        var bola = (BallState)MatchStateBolaProp.GetValue(matchState)!;
        var posse = (Possession)MatchStatePosseProp.GetValue(matchState)!;

        Assert.True(impedido, "Atacante em X=65 com defensores em X=50 deveria estar impedido");
        Assert.Contains(eventos, e => e.Tipo == TipoEvento.Impedimento);
        Assert.Equal(0, bola.VelocidadeX);
        Assert.Equal(0, bola.VelocidadeY);
        Assert.Equal(Possession.Nenhum, posse);
    }

    [Fact]
    public void RulesEngine_Impedimento_Excecao_SemEvento()
    {
        var rulesEngine = Activator.CreateInstance(RulesEngineType)!;
        var matchState = CriarMatchState();

        var processarMethod = ResolverRulesEngineImpedimento();

        // Escanteio = isExcecao = true → never offside
        bool impedido = (bool)processarMethod.Invoke(rulesEngine,
            [matchState, 3, true])!;

        Assert.False(impedido, "Exceção (escanteio/lateral/tiro de meta) nunca gera impedimento");
    }

    [Fact]
    public void Offside_Determinismo_MesmoEstado_MesmoResultado()
    {
        var detector = Activator.CreateInstance(OffsideDetectorType)!;

        var jogadores1 = CriarJogadoresParaOffside(xDefensor1: 90, xDefensor2: 50, xAtacante: 60, atacaDireita: true);
        var jogadores2 = CriarJogadoresParaOffside(xDefensor1: 90, xDefensor2: 50, xAtacante: 60, atacaDireita: true);

        var res1 = (bool)VerificarImpedimentoDetectorMethod.Invoke(detector,
            [jogadores1, 3, 45.0, true, false])!;
        var res2 = (bool)VerificarImpedimentoDetectorMethod.Invoke(detector,
            [jogadores2, 3, 45.0, true, false])!;

        Assert.Equal(res1, res2);
    }
}
