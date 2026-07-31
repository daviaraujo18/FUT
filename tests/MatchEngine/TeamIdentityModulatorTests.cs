using System.Reflection;
using FutSimulator.Core;
using FutSimulator.MatchEngine;
using FutSimulator.Season;
using FutSimulator.World;

namespace FutSimulator.Tests.MatchEngine;

public class TeamIdentityModulatorTests
{
    private static readonly Assembly MatchEngineAssembly = typeof(BallState).Assembly;

    private static readonly Type FuncaoTaticaModulatorType =
        MatchEngineAssembly.GetType("FutSimulator.MatchEngine.FuncaoTaticaModulator")
        ?? throw new InvalidOperationException("FuncaoTaticaModulator not found");

    private static readonly Type TeamIdentityModulatorType =
        MatchEngineAssembly.GetType("FutSimulator.MatchEngine.TeamIdentityModulator")
        ?? throw new InvalidOperationException("TeamIdentityModulator not found");

    private static readonly Type RoleScorerType =
        MatchEngineAssembly.GetType("FutSimulator.MatchEngine.RoleScorer")
        ?? throw new InvalidOperationException("RoleScorer not found");

    private static readonly Type ScoringContextType =
        MatchEngineAssembly.GetType("FutSimulator.MatchEngine.ScoringContext")
        ?? throw new InvalidOperationException("ScoringContext not found");

    private static readonly Type FuncaoTaticaType =
        MatchEngineAssembly.GetType("FutSimulator.MatchEngine.FuncaoTatica")
        ?? throw new InvalidOperationException("FuncaoTatica not found");

    private static readonly ConstructorInfo ScoringContextCtor =
        ScoringContextType.GetConstructors().Single();

    private static readonly MethodInfo FuncaoTaticaModCalcular =
        FuncaoTaticaModulatorType.GetMethod("Calcular",
            BindingFlags.Instance | BindingFlags.Public,
            new[] { FuncaoTaticaType, typeof(TipoAcao) })
        ?? throw new InvalidOperationException("Calcular not found on FuncaoTaticaModulator");

    private static readonly MethodInfo TeamIdentityModCalcular =
        TeamIdentityModulatorType.GetMethod("Calcular",
            BindingFlags.Instance | BindingFlags.Public,
            new[] { typeof(TeamIdentity), typeof(TipoAcao) })
        ?? throw new InvalidOperationException("Calcular not found on TeamIdentityModulator");

    private static object CriarScoringContext(
        PerceptionContext perception,
        AtributosTecnicos tecnicos,
        AtributosFisicos fisicos,
        AtributosMentais mentais,
        object funcao,
        TeamIdentity teamIdentity)
    {
        return ScoringContextCtor.Invoke(new[] { perception, tecnicos, fisicos, mentais, funcao, teamIdentity });
    }

    private static object GetFuncaoValue(string name)
    {
        return Enum.Parse(FuncaoTaticaType, name);
    }

    private static object InvokeCalcularRoleScorer(object scorer, object scoringContext, TipoAcao acao)
    {
        var method = RoleScorerType.GetMethod("Calcular",
            BindingFlags.Instance | BindingFlags.Public,
            new[] { ScoringContextType, typeof(TipoAcao) })
            ?? throw new InvalidOperationException("Calcular not found on RoleScorer");
        return method.Invoke(scorer, new[] { scoringContext, acao })!;
    }

    private static AtributosTecnicos Tecnicos(int passe = 50, int finalizacao = 50, int drible = 50,
        int cruzamento = 50, int chuteDeLonge = 50, int cabeceio = 50) =>
        new(passe, finalizacao, drible, cruzamento, chuteDeLonge, cabeceio);

    private static AtributosFisicos Fisicos(int velocidade = 50, int forca = 50,
        int resistencia = 50, int agilidade = 50) =>
        new(velocidade, forca, resistencia, agilidade);

    private static AtributosMentais Mentais(int posicionamento = 50, int decisao = 50,
        int lideranca = 50, int agressividade = 50) =>
        new(decisao, posicionamento, lideranca, agressividade);

    private static PerceptionContext Percepcao(
        bool bolaPropriaPosse,
        double distanciaBola = 10.0,
        double distanciaGolAdversario = 50.0,
        double distanciaGolProprio = 50.0,
        int companheirosProximos = 2,
        int adversariosProximos = 1,
        double posX = 50.0,
        double posY = 34.0,
        int fadigaAtual = 0,
        bool isMandante = false,
        bool atacaDireita = true) =>
        new(distanciaBola, 0.0, distanciaGolAdversario, distanciaGolProprio,
            companheirosProximos, adversariosProximos, bolaPropriaPosse,
            posX, posY, fadigaAtual, isMandante, atacaDireita);

    private static TeamIdentity Identity(int pressao = 50, int linhaDefensiva = 50,
        int amplitude = 50, int ritmo = 50,
        VisaoTatica visao = VisaoTatica.Equilibrada,
        Construcao construcao = Construcao.Mista,
        Transicao transicao = Transicao.Equilibrada) =>
        TeamIdentity.Criar(visao, pressao, linhaDefensiva, amplitude, ritmo, construcao, transicao);

    // ================================================================
    // FUNCAO TATICA MODULATOR TESTS
    // ================================================================

    [Fact]
    public void FuncaoTaticaModulator_Falso9_FinalizarMaiorQueDesarmar()
    {
        var mod = Activator.CreateInstance(FuncaoTaticaModulatorType)!;
        object funcao = GetFuncaoValue("Falso9");

        double scoreFinalizar = (double)FuncaoTaticaModCalcular.Invoke(mod, [funcao, TipoAcao.Finalizar])!;
        double scoreDesarmar = (double)FuncaoTaticaModCalcular.Invoke(mod, [funcao, TipoAcao.Desarmar])!;

        Assert.True(scoreFinalizar > scoreDesarmar);
    }

    [Fact]
    public void FuncaoTaticaModulator_Goleiro_FinalizarRetornaZero()
    {
        var mod = Activator.CreateInstance(FuncaoTaticaModulatorType)!;
        object funcao = GetFuncaoValue("Goleiro");

        double score = (double)FuncaoTaticaModCalcular.Invoke(mod, [funcao, TipoAcao.Finalizar])!;

        Assert.Equal(0.0, score);
    }

    [Fact]
    public void FuncaoTaticaModulator_Libero_CortarECobrirLinhaPasseAltos()
    {
        var mod = Activator.CreateInstance(FuncaoTaticaModulatorType)!;
        object funcao = GetFuncaoValue("Libero");

        double scoreCortar = (double)FuncaoTaticaModCalcular.Invoke(mod, [funcao, TipoAcao.Cortar])!;
        double scoreCobrir = (double)FuncaoTaticaModCalcular.Invoke(mod, [funcao, TipoAcao.CobrirLinhaPasse])!;

        Assert.Equal(2.0, scoreCortar);
        Assert.Equal(2.0, scoreCobrir);
    }

    // ================================================================
    // TEAM IDENTITY MODULATOR TESTS
    // ================================================================

    [Fact]
    public void TeamIdentityModulator_DefaultIdentity_RetornaUmParaTodasAcoes()
    {
        var mod = Activator.CreateInstance(TeamIdentityModulatorType)!;
        var identity = Identity();

        foreach (TipoAcao acao in Enum.GetValues<TipoAcao>())
        {
            double score = (double)TeamIdentityModCalcular.Invoke(mod, [identity, acao])!;
            Assert.Equal(1.0, score, 4);
        }
    }

    [Fact]
    public void TeamIdentityModulator_PosseBola_PasseMaiorQueContraAtaque()
    {
        var mod = Activator.CreateInstance(TeamIdentityModulatorType)!;
        var posse = Identity(visao: VisaoTatica.PosseBola);
        var contra = Identity(visao: VisaoTatica.ContraAtaque);

        double scorePosse = (double)TeamIdentityModCalcular.Invoke(mod, [posse, TipoAcao.Passe])!;
        double scoreContra = (double)TeamIdentityModCalcular.Invoke(mod, [contra, TipoAcao.Passe])!;

        Assert.True(scorePosse > scoreContra,
            $"Posse({scorePosse}) should be > Contra({scoreContra}) for Passe");
    }

    [Fact]
    public void TeamIdentityModulator_ContraAtaque_ConduzirMaiorQuePosse()
    {
        var mod = Activator.CreateInstance(TeamIdentityModulatorType)!;
        var contra = Identity(visao: VisaoTatica.ContraAtaque);
        var posse = Identity(visao: VisaoTatica.PosseBola);

        double scoreContra = (double)TeamIdentityModCalcular.Invoke(mod, [contra, TipoAcao.Conduzir])!;
        double scorePosse = (double)TeamIdentityModCalcular.Invoke(mod, [posse, TipoAcao.Conduzir])!;

        Assert.True(scoreContra > scorePosse,
            $"Contra({scoreContra}) should be > Posse({scorePosse}) for Conduzir");
    }

    [Fact]
    public void TeamIdentityModulator_PressaoAlta_MarcarMaiorQueBaixa()
    {
        var mod = Activator.CreateInstance(TeamIdentityModulatorType)!;
        var alta = Identity(pressao: 80);
        var baixa = Identity(pressao: 20);

        double scoreAlta = (double)TeamIdentityModCalcular.Invoke(mod, [alta, TipoAcao.Marcar])!;
        double scoreBaixa = (double)TeamIdentityModCalcular.Invoke(mod, [baixa, TipoAcao.Marcar])!;

        Assert.True(scoreAlta > scoreBaixa,
            $"Pressao alta({scoreAlta}) should be > baixa({scoreBaixa}) for Marcar");
    }

    [Fact]
    public void TeamIdentityModulator_PressaoBaixa_RecuarMaiorQueAlta()
    {
        var mod = Activator.CreateInstance(TeamIdentityModulatorType)!;
        var baixa = Identity(pressao: 20);
        var alta = Identity(pressao: 80);

        double scoreBaixa = (double)TeamIdentityModCalcular.Invoke(mod, [baixa, TipoAcao.Recuar])!;
        double scoreAlta = (double)TeamIdentityModCalcular.Invoke(mod, [alta, TipoAcao.Recuar])!;

        Assert.True(scoreBaixa > scoreAlta,
            $"Pressao baixa({scoreBaixa}) should be > alta({scoreAlta}) for Recuar");
    }

    [Fact]
    public void TeamIdentityModulator_LinhaDefensivaAlta_CobrirLinhaPasseMaiorQueBaixa()
    {
        var mod = Activator.CreateInstance(TeamIdentityModulatorType)!;
        var alta = Identity(linhaDefensiva: 80);
        var baixa = Identity(linhaDefensiva: 20);

        double scoreAlta = (double)TeamIdentityModCalcular.Invoke(mod, [alta, TipoAcao.CobrirLinhaPasse])!;
        double scoreBaixa = (double)TeamIdentityModCalcular.Invoke(mod, [baixa, TipoAcao.CobrirLinhaPasse])!;

        Assert.True(scoreAlta > scoreBaixa,
            $"Linha alta({scoreAlta}) should be > baixa({scoreBaixa}) for CobrirLinhaPasse");
    }

    [Fact]
    public void TeamIdentityModulator_AmplitudeAlta_CruzarMaiorQueBaixa()
    {
        var mod = Activator.CreateInstance(TeamIdentityModulatorType)!;
        var alta = Identity(amplitude: 80);
        var baixa = Identity(amplitude: 20);

        double scoreAlta = (double)TeamIdentityModCalcular.Invoke(mod, [alta, TipoAcao.Cruzar])!;
        double scoreBaixa = (double)TeamIdentityModCalcular.Invoke(mod, [baixa, TipoAcao.Cruzar])!;

        Assert.True(scoreAlta > scoreBaixa,
            $"Amplitude alta({scoreAlta}) should be > baixa({scoreBaixa}) for Cruzar");
    }

    [Fact]
    public void TeamIdentityModulator_RitmoAlto_ConduzirMaiorQueBaixo()
    {
        var mod = Activator.CreateInstance(TeamIdentityModulatorType)!;
        var alto = Identity(ritmo: 80);
        var baixo = Identity(ritmo: 20);

        double scoreAlto = (double)TeamIdentityModCalcular.Invoke(mod, [alto, TipoAcao.Conduzir])!;
        double scoreBaixo = (double)TeamIdentityModCalcular.Invoke(mod, [baixo, TipoAcao.Conduzir])!;

        Assert.True(scoreAlto > scoreBaixo,
            $"Ritmo alto({scoreAlto}) should be > baixo({scoreBaixo}) for Conduzir");
    }

    [Fact]
    public void TeamIdentityModulator_ConstrucaoCurta_PasseMaiorQueLonga()
    {
        var mod = Activator.CreateInstance(TeamIdentityModulatorType)!;
        var curta = Identity(construcao: Construcao.Curta);
        var longa = Identity(construcao: Construcao.Longa);

        double scoreCurta = (double)TeamIdentityModCalcular.Invoke(mod, [curta, TipoAcao.Passe])!;
        double scoreLonga = (double)TeamIdentityModCalcular.Invoke(mod, [longa, TipoAcao.Passe])!;

        Assert.True(scoreCurta > scoreLonga,
            $"Construcao curta({scoreCurta}) should be > longa({scoreLonga}) for Passe");
    }

    [Fact]
    public void TeamIdentityModulator_TransicaoRapida_ConduzirMaiorQueControlada()
    {
        var mod = Activator.CreateInstance(TeamIdentityModulatorType)!;
        var rapida = Identity(transicao: Transicao.Rapida);
        var controlada = Identity(transicao: Transicao.Controlada);

        double scoreRapida = (double)TeamIdentityModCalcular.Invoke(mod, [rapida, TipoAcao.Conduzir])!;
        double scoreControlada = (double)TeamIdentityModCalcular.Invoke(mod, [controlada, TipoAcao.Conduzir])!;

        Assert.True(scoreRapida > scoreControlada,
            $"Transicao rapida({scoreRapida}) should be > controlada({scoreControlada}) for Conduzir");
    }

    [Fact]
    public void TeamIdentityModulator_TransicaoControlada_OcuparEspacoMaiorQueRapida()
    {
        var mod = Activator.CreateInstance(TeamIdentityModulatorType)!;
        var controlada = Identity(transicao: Transicao.Controlada);
        var rapida = Identity(transicao: Transicao.Rapida);

        double scoreControlada = (double)TeamIdentityModCalcular.Invoke(mod, [controlada, TipoAcao.OcuparEspaco])!;
        double scoreRapida = (double)TeamIdentityModCalcular.Invoke(mod, [rapida, TipoAcao.OcuparEspaco])!;

        Assert.True(scoreControlada > scoreRapida,
            $"Controlada({scoreControlada}) should be > Rapida({scoreRapida}) for OcuparEspaco");
    }

    // ================================================================
    // ROLE SCORER + TEAM IDENTITY INTEGRATION TESTS
    // ================================================================

    [Fact]
    public void RoleScorerComTeamIdentity_PosseBolaFalso9_PasseBoostado()
    {
        var scorer = Activator.CreateInstance(RoleScorerType)!;
        var posse = Identity(visao: VisaoTatica.PosseBola);
        var contra = Identity(visao: VisaoTatica.ContraAtaque);

        object funcao = GetFuncaoValue("Falso9");

        var ctxPosse = CriarScoringContext(
            Percepcao(true), Tecnicos(50, 50, 50), Fisicos(), Mentais(), funcao, posse);
        var ctxContra = CriarScoringContext(
            Percepcao(true), Tecnicos(50, 50, 50), Fisicos(), Mentais(), funcao, contra);

        double scorePosse = (double)InvokeCalcularRoleScorer(scorer, ctxPosse, TipoAcao.Passe)!;
        double scoreContra = (double)InvokeCalcularRoleScorer(scorer, ctxContra, TipoAcao.Passe)!;

        Assert.True(scorePosse > scoreContra,
            $"Posse({scorePosse}) should be > Contra({scoreContra}) for Falso9 Passe with TeamIdentity");
    }

    [Fact]
    public void RoleScorerComTeamIdentity_Falso9FinalizarMaiorQueVolanteBoxToBox()
    {
        var scorer = Activator.CreateInstance(RoleScorerType)!;
        var identity = Identity(visao: VisaoTatica.Ofensiva);

        object funcaoFalso9 = GetFuncaoValue("Falso9");
        object funcaoVolante = GetFuncaoValue("VolanteBoxToBox");

        var ctxFalso9 = CriarScoringContext(
            Percepcao(true), Tecnicos(50, 50, 50), Fisicos(), Mentais(), funcaoFalso9, identity);
        var ctxVolante = CriarScoringContext(
            Percepcao(true), Tecnicos(50, 50, 50), Fisicos(), Mentais(), funcaoVolante, identity);

        double scoreFalso9 = (double)InvokeCalcularRoleScorer(scorer, ctxFalso9, TipoAcao.Finalizar)!;
        double scoreVolante = (double)InvokeCalcularRoleScorer(scorer, ctxVolante, TipoAcao.Finalizar)!;

        Assert.True(scoreFalso9 > scoreVolante,
            $"Falso9({scoreFalso9}) should be > Volante({scoreVolante}) for Finalizar");
    }

    [Fact]
    public void RoleScorerComTeamIdentity_Goleiro_FinalizarRetornaZero()
    {
        var scorer = Activator.CreateInstance(RoleScorerType)!;
        var identity = Identity(visao: VisaoTatica.PosseBola, pressao: 80);

        object funcao = GetFuncaoValue("Goleiro");
        var ctx = CriarScoringContext(
            Percepcao(false), Tecnicos(50, 50, 50), Fisicos(), Mentais(), funcao, identity);

        double score = (double)InvokeCalcularRoleScorer(scorer, ctx, TipoAcao.Finalizar)!;

        Assert.Equal(0.0, score);
    }

    [Fact]
    public void RoleScorerComTeamIdentity_IdentityPadrao_ResultadosIguaisT5_1()
    {
        var scorer = Activator.CreateInstance(RoleScorerType)!;
        var identity = TeamIdentity.Default;

        object funcao = GetFuncaoValue("LateralApoiador");
        var ctx = CriarScoringContext(
            Percepcao(true), Tecnicos(50, 50, 50), Fisicos(), Mentais(), funcao, identity);

        double scoreCruzar = (double)InvokeCalcularRoleScorer(scorer, ctx, TipoAcao.Cruzar)!;
        double scoreOcupar = (double)InvokeCalcularRoleScorer(scorer, ctx, TipoAcao.OcuparEspaco)!;

        // LateralApoiador: Cruzar=2.0, OcuparEspaco=1.0 → multiplied by 1.0 from TeamIdentity
        Assert.True(scoreCruzar >= scoreOcupar);
        Assert.Equal(2.0, scoreCruzar, 4);
        Assert.Equal(1.0, scoreOcupar, 4);
    }

    [Fact]
    public void RoleScorerComTeamIdentity_ConstrucaoCurta_PasseMaiorQueLancamentoDireto()
    {
        var scorer = Activator.CreateInstance(RoleScorerType)!;
        var curta = Identity(construcao: Construcao.Curta);
        var lancamento = Identity(construcao: Construcao.LancamentoDireto);

        object funcao = GetFuncaoValue("Padrao");
        var ctxCurta = CriarScoringContext(
            Percepcao(true), Tecnicos(50, 50, 50), Fisicos(), Mentais(), funcao, curta);
        var ctxLancamento = CriarScoringContext(
            Percepcao(true), Tecnicos(50, 50, 50), Fisicos(), Mentais(), funcao, lancamento);

        double scoreCurta = (double)InvokeCalcularRoleScorer(scorer, ctxCurta, TipoAcao.Passe)!;
        double scoreLancamento = (double)InvokeCalcularRoleScorer(scorer, ctxLancamento, TipoAcao.Passe)!;

        Assert.True(scoreCurta > scoreLancamento,
            $"Curta({scoreCurta}) should be > LancamentoDireto({scoreLancamento}) for Padrao Passe");
    }

    [Fact]
    public void TeamIdentityModulator_Ofensiva_RecuarReduzido()
    {
        var mod = Activator.CreateInstance(TeamIdentityModulatorType)!;
        var ofensiva = Identity(visao: VisaoTatica.Ofensiva);
        var defensiva = Identity(visao: VisaoTatica.Defensiva);

        double scoreOfensiva = (double)TeamIdentityModCalcular.Invoke(mod, [ofensiva, TipoAcao.Recuar])!;
        double scoreDefensiva = (double)TeamIdentityModCalcular.Invoke(mod, [defensiva, TipoAcao.Recuar])!;

        Assert.True(scoreDefensiva > scoreOfensiva,
            $"Defensiva({scoreDefensiva}) should be > Ofensiva({scoreOfensiva}) for Recuar");
        Assert.True(scoreOfensiva < 1.0, $"Ofensiva Recuar({scoreOfensiva}) should be < 1.0");
        Assert.True(scoreDefensiva > 1.0, $"Defensiva Recuar({scoreDefensiva}) should be > 1.0");
    }

    [Fact]
    public void TeamIdentityModulator_Clamping_RespeitaLimites()
    {
        var mod = Activator.CreateInstance(TeamIdentityModulatorType)!;

        // All components pushing against Finalizar → should be clamped to at least 0.5
        var defensiva = Identity(
            visao: VisaoTatica.Defensiva,
            pressao: 20,
            linhaDefensiva: 20,
            amplitude: 20,
            ritmo: 20,
            construcao: Construcao.Curta,
            transicao: Transicao.Controlada);

        double scoreFinalizar = (double)TeamIdentityModCalcular.Invoke(mod, [defensiva, TipoAcao.Finalizar])!;
        Assert.True(scoreFinalizar >= 0.5, $"Score {scoreFinalizar} should be >= 0.5");

        // All components pushing for Passe → should be clamped to at most 2.0
        var posseBola = Identity(
            visao: VisaoTatica.PosseBola,
            pressao: 50,
            linhaDefensiva: 50,
            amplitude: 50,
            ritmo: 50,
            construcao: Construcao.Curta,
            transicao: Transicao.Equilibrada);

        double scorePasse = (double)TeamIdentityModCalcular.Invoke(mod, [posseBola, TipoAcao.Passe])!;
        Assert.True(scorePasse <= 2.0, $"Score {scorePasse} should be <= 2.0");
        Assert.True(scorePasse >= 0.5, $"Score {scorePasse} should be >= 0.5");
    }
}
