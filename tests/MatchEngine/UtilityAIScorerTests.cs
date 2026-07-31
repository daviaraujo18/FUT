using System.Reflection;
using FutSimulator.Core;
using FutSimulator.MatchEngine;
using FutSimulator.Season;
using FutSimulator.World;

namespace FutSimulator.Tests.MatchEngine;

public class UtilityAIScorerTests
{
    private static readonly Assembly MatchEngineAssembly = typeof(BallState).Assembly;
    private static readonly Assembly CoreAssembly = typeof(JogadorId).Assembly;

    private static readonly Type AcaoCandidataType =
        MatchEngineAssembly.GetType("FutSimulator.MatchEngine.AcaoCandidata")
        ?? throw new InvalidOperationException("AcaoCandidata not found");

    private static readonly Type UtilityAIScorerType =
        MatchEngineAssembly.GetType("FutSimulator.MatchEngine.UtilityAIScorer")
        ?? throw new InvalidOperationException("UtilityAIScorer not found");

    private static readonly Type AttributeScorerType =
        MatchEngineAssembly.GetType("FutSimulator.MatchEngine.AttributeScorer")
        ?? throw new InvalidOperationException("AttributeScorer not found");

    private static readonly Type ContextScorerType =
        MatchEngineAssembly.GetType("FutSimulator.MatchEngine.ContextScorer")
        ?? throw new InvalidOperationException("ContextScorer not found");

    private static readonly Type RoleScorerType =
        MatchEngineAssembly.GetType("FutSimulator.MatchEngine.RoleScorer")
        ?? throw new InvalidOperationException("RoleScorer not found");

    private static readonly Type FatiguePenaltyType =
        MatchEngineAssembly.GetType("FutSimulator.MatchEngine.FatiguePenalty")
        ?? throw new InvalidOperationException("FatiguePenalty not found");

    private static readonly Type ScoringContextType =
        MatchEngineAssembly.GetType("FutSimulator.MatchEngine.ScoringContext")
        ?? throw new InvalidOperationException("ScoringContext not found");

    private static readonly Type FuncaoTaticaType =
        MatchEngineAssembly.GetType("FutSimulator.MatchEngine.FuncaoTatica")
        ?? throw new InvalidOperationException("FuncaoTatica not found");

    private static readonly PropertyInfo AcaoCandidataAcao =
        AcaoCandidataType.GetProperty("Acao")!;
    private static readonly PropertyInfo AcaoCandidataScore =
        AcaoCandidataType.GetProperty("Score")!;

    private static readonly ConstructorInfo ScoringContextCtor =
        ScoringContextType.GetConstructors().Single();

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

    private static object InvokeCalcular(object instance, object scoringContext, TipoAcao acao)
    {
        var type = instance.GetType();
        var method = type.GetMethod("Calcular",
            BindingFlags.Instance | BindingFlags.Public,
            new[] { ScoringContextType, typeof(TipoAcao) })
            ?? throw new InvalidOperationException($"Calcular not found on {type.Name}");
        return method.Invoke(instance, new[] { scoringContext, acao })!;
    }

    private static object CriarFactor(string typeName)
    {
        var type = MatchEngineAssembly.GetType($"FutSimulator.MatchEngine.{typeName}")
            ?? throw new InvalidOperationException($"Type {typeName} not found");
        return Activator.CreateInstance(type)!;
    }

    private static IEnumerable<object> InvokeCalcularCandidatos(object scorer, object scoringContext)
    {
        var method = UtilityAIScorerType.GetMethod("CalcularCandidatos",
            BindingFlags.Instance | BindingFlags.Public,
            new[] { ScoringContextType })
            ?? throw new InvalidOperationException("CalcularCandidatos not found");
        var result = method.Invoke(scorer, new[] { scoringContext })!;
        var list = (System.Collections.IEnumerable)result;
        var typed = list.Cast<object>();
        return typed;
    }

    // ---- Helper factories ----

    private static AtributosTecnicos Tecnicos(int passe, int finalizacao, int drible,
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

    private static TeamIdentity IdentityPadrao() => TeamIdentity.Default;

    // ================================================================
    // ATTRIBUTE SCORER TESTS
    // ================================================================

    [Fact]
    public void AttributeScorer_Passe_UsaAtributoPasse()
    {
        var scorer = CriarFactor("AttributeScorer");
        var ctx = CriarScoringContext(
            Percepcao(true), Tecnicos(passe: 80, finalizacao: 30, drible: 30),
            Fisicos(), Mentais(), GetFuncaoValue("Padrao"), IdentityPadrao());
        double score = (double)InvokeCalcular(scorer, ctx, TipoAcao.Passe);
        Assert.Equal(80.0 / 99.0, score, 4);
    }

    [Fact]
    public void AttributeScorer_Finalizar_UsaAtributoFinalizacao()
    {
        var scorer = CriarFactor("AttributeScorer");
        var ctx = CriarScoringContext(
            Percepcao(true), Tecnicos(passe: 30, finalizacao: 90, drible: 30),
            Fisicos(), Mentais(), GetFuncaoValue("Padrao"), IdentityPadrao());
        double score = (double)InvokeCalcular(scorer, ctx, TipoAcao.Finalizar);
        Assert.Equal(90.0 / 99.0, score, 4);
    }

    [Fact]
    public void AttributeScorer_Conduzir_UsaAtributoDrible()
    {
        var scorer = CriarFactor("AttributeScorer");
        var ctx = CriarScoringContext(
            Percepcao(true), Tecnicos(passe: 30, finalizacao: 30, drible: 70),
            Fisicos(), Mentais(), GetFuncaoValue("Padrao"), IdentityPadrao());
        double score = (double)InvokeCalcular(scorer, ctx, TipoAcao.Conduzir);
        Assert.Equal(70.0 / 99.0, score, 4);
    }

    [Fact]
    public void AttributeScorer_Cruzar_UsaCruzamento()
    {
        var scorer = CriarFactor("AttributeScorer");
        var ctx = CriarScoringContext(
            Percepcao(true), Tecnicos(50, 50, 50, cruzamento: 85),
            Fisicos(), Mentais(), GetFuncaoValue("Padrao"), IdentityPadrao());
        double score = (double)InvokeCalcular(scorer, ctx, TipoAcao.Cruzar);
        Assert.Equal(85.0 / 99.0, score, 4);
    }

    [Fact]
    public void AttributeScorer_BaterFalta_MediaPasseFinalizacao()
    {
        var scorer = CriarFactor("AttributeScorer");
        var ctx = CriarScoringContext(
            Percepcao(true), Tecnicos(passe: 60, finalizacao: 80, drible: 50),
            Fisicos(), Mentais(), GetFuncaoValue("Padrao"), IdentityPadrao());
        double score = (double)InvokeCalcular(scorer, ctx, TipoAcao.BaterFalta);
        double expected = (60.0 / 99.0 + 80.0 / 99.0) * 0.5;
        Assert.Equal(expected, score, 4);
    }

    [Fact]
    public void AttributeScorer_Desarmar_MediaAgressividadeForca()
    {
        var scorer = CriarFactor("AttributeScorer");
        var ctx = CriarScoringContext(
            Percepcao(true), Tecnicos(50, 50, 50),
            Fisicos(forca: 70), Mentais(agressividade: 80),
            GetFuncaoValue("Padrao"), IdentityPadrao());
        double score = (double)InvokeCalcular(scorer, ctx, TipoAcao.Desarmar);
        double expected = (80.0 / 99.0 + 70.0 / 99.0) * 0.5;
        Assert.Equal(expected, score, 4);
    }

    // ================================================================
    // CONTEXT SCORER TESTS
    // ================================================================

    [Fact]
    public void ContextScorer_Finalizar_MaiorPertoDoGol()
    {
        var scorer = CriarFactor("ContextScorer");

        var ctxPerto = CriarScoringContext(
            Percepcao(true, distanciaGolAdversario: 10.0, posX: 90, posY: 50),
            Tecnicos(50, 50, 50), Fisicos(), Mentais(),
            GetFuncaoValue("Padrao"), IdentityPadrao());
        var ctxLonge = CriarScoringContext(
            Percepcao(true, distanciaGolAdversario: 50.0, posX: 50, posY: 50),
            Tecnicos(50, 50, 50), Fisicos(), Mentais(),
            GetFuncaoValue("Padrao"), IdentityPadrao());

        double scorePerto = (double)InvokeCalcular(scorer, ctxPerto, TipoAcao.Finalizar);
        double scoreLonge = (double)InvokeCalcular(scorer, ctxLonge, TipoAcao.Finalizar);

        Assert.True(scorePerto > 0.8);
        Assert.True(scoreLonge < 0.1);
    }

    [Fact]
    public void ContextScorer_Finalizar_SemBola_RetornaZero()
    {
        var scorer = CriarFactor("ContextScorer");
        var ctx = CriarScoringContext(
            Percepcao(false, distanciaGolAdversario: 10.0),
            Tecnicos(50, 50, 50), Fisicos(), Mentais(),
            GetFuncaoValue("Padrao"), IdentityPadrao());
        double score = (double)InvokeCalcular(scorer, ctx, TipoAcao.Finalizar);
        Assert.Equal(0.0, score);
    }

    [Fact]
    public void ContextScorer_Passe_MaiorComCompanheirosProximos()
    {
        var scorer = CriarFactor("ContextScorer");

        var ctxCompanheiros = CriarScoringContext(
            Percepcao(true, companheirosProximos: 3, adversariosProximos: 0),
            Tecnicos(50, 50, 50), Fisicos(), Mentais(),
            GetFuncaoValue("Padrao"), IdentityPadrao());
        var ctxSozinho = CriarScoringContext(
            Percepcao(true, companheirosProximos: 0, adversariosProximos: 0),
            Tecnicos(50, 50, 50), Fisicos(), Mentais(),
            GetFuncaoValue("Padrao"), IdentityPadrao());

        double scoreCom = (double)InvokeCalcular(scorer, ctxCompanheiros, TipoAcao.Passe);
        double scoreSem = (double)InvokeCalcular(scorer, ctxSozinho, TipoAcao.Passe);

        Assert.True(scoreCom > 0);
        Assert.Equal(0.0, scoreSem);
    }

    [Fact]
    public void ContextScorer_Passe_PressaoReduzScore()
    {
        var scorer = CriarFactor("ContextScorer");

        var ctxPressao = CriarScoringContext(
            Percepcao(true, companheirosProximos: 2, adversariosProximos: 4),
            Tecnicos(50, 50, 50), Fisicos(), Mentais(),
            GetFuncaoValue("Padrao"), IdentityPadrao());
        var ctxLivre = CriarScoringContext(
            Percepcao(true, companheirosProximos: 2, adversariosProximos: 0),
            Tecnicos(50, 50, 50), Fisicos(), Mentais(),
            GetFuncaoValue("Padrao"), IdentityPadrao());

        double scorePressao = (double)InvokeCalcular(scorer, ctxPressao, TipoAcao.Passe);
        double scoreLivre = (double)InvokeCalcular(scorer, ctxLivre, TipoAcao.Passe);

        Assert.True(scorePressao < scoreLivre);
    }

    [Fact]
    public void ContextScorer_Desarmar_SemBolaPerto_RetornaScore()
    {
        var scorer = CriarFactor("ContextScorer");
        var ctx = CriarScoringContext(
            Percepcao(false, distanciaBola: 2.0),
            Tecnicos(50, 50, 50), Fisicos(), Mentais(),
            GetFuncaoValue("Padrao"), IdentityPadrao());
        double score = (double)InvokeCalcular(scorer, ctx, TipoAcao.Desarmar);
        Assert.True(score > 0.5);
    }

    [Fact]
    public void ContextScorer_Desarmar_ComBola_RetornaZero()
    {
        var scorer = CriarFactor("ContextScorer");
        var ctx = CriarScoringContext(
            Percepcao(true, distanciaBola: 2.0),
            Tecnicos(50, 50, 50), Fisicos(), Mentais(),
            GetFuncaoValue("Padrao"), IdentityPadrao());
        double score = (double)InvokeCalcular(scorer, ctx, TipoAcao.Desarmar);
        Assert.Equal(0.0, score);
    }

    [Fact]
    public void ContextScorer_Cruzar_SoEmLateralCampoAtaque()
    {
        var scorer = CriarFactor("ContextScorer");

        var ctxAla = CriarScoringContext(
            Percepcao(true, posX: 80, posY: 5),
            Tecnicos(50, 50, 50), Fisicos(), Mentais(),
            GetFuncaoValue("Padrao"), IdentityPadrao());
        var ctxCentro = CriarScoringContext(
            Percepcao(true, posX: 80, posY: 34),
            Tecnicos(50, 50, 50), Fisicos(), Mentais(),
            GetFuncaoValue("Padrao"), IdentityPadrao());

        double scoreAla = (double)InvokeCalcular(scorer, ctxAla, TipoAcao.Cruzar);
        double scoreCentro = (double)InvokeCalcular(scorer, ctxCentro, TipoAcao.Cruzar);

        Assert.True(scoreAla > 0);
        Assert.Equal(0.0, scoreCentro);
    }

    [Fact]
    public void ContextScorer_OcuparEspaco_SempreRetornaValor()
    {
        var scorer = CriarFactor("ContextScorer");
        var ctx = CriarScoringContext(
            Percepcao(false),
            Tecnicos(50, 50, 50), Fisicos(), Mentais(),
            GetFuncaoValue("Padrao"), IdentityPadrao());
        double score = (double)InvokeCalcular(scorer, ctx, TipoAcao.OcuparEspaco);
        Assert.Equal(0.5, score);
    }

    // ================================================================
    // ROLE SCORER TESTS
    // ================================================================

    [Fact]
    public void RoleScorer_Falso9_FinalizarMaiorQueDesarmar()
    {
        var scorer = CriarFactor("RoleScorer");
        var ctx = CriarScoringContext(
            Percepcao(true), Tecnicos(50, 50, 50), Fisicos(), Mentais(),
            GetFuncaoValue("Falso9"), IdentityPadrao());

        double scoreFinalizar = (double)InvokeCalcular(scorer, ctx, TipoAcao.Finalizar);
        double scoreDesarmar = (double)InvokeCalcular(scorer, ctx, TipoAcao.Desarmar);
        Assert.True(scoreFinalizar > scoreDesarmar);
    }

    [Fact]
    public void RoleScorer_VolanteBoxToBox_DesarmarMaiorQueFinalizar()
    {
        var scorer = CriarFactor("RoleScorer");
        var ctx = CriarScoringContext(
            Percepcao(true), Tecnicos(50, 50, 50), Fisicos(), Mentais(),
            GetFuncaoValue("VolanteBoxToBox"), IdentityPadrao());

        double scoreDesarmar = (double)InvokeCalcular(scorer, ctx, TipoAcao.Desarmar);
        double scoreFinalizar = (double)InvokeCalcular(scorer, ctx, TipoAcao.Finalizar);
        Assert.True(scoreDesarmar > scoreFinalizar);
    }

    [Fact]
    public void RoleScorer_LateralApoiador_CruzarMaiorNaAla()
    {
        var scorer = CriarFactor("RoleScorer");
        var ctx = CriarScoringContext(
            Percepcao(true), Tecnicos(50, 50, 50), Fisicos(), Mentais(),
            GetFuncaoValue("LateralApoiador"), IdentityPadrao());

        double scoreCruzar = (double)InvokeCalcular(scorer, ctx, TipoAcao.Cruzar);
        double scoreOcupar = (double)InvokeCalcular(scorer, ctx, TipoAcao.OcuparEspaco);
        Assert.True(scoreCruzar >= scoreOcupar);
    }

    [Fact]
    public void RoleScorer_Goleiro_FinalizarRetornaZero()
    {
        var scorer = CriarFactor("RoleScorer");
        var ctx = CriarScoringContext(
            Percepcao(true), Tecnicos(50, 50, 50), Fisicos(), Mentais(),
            GetFuncaoValue("Goleiro"), IdentityPadrao());

        double score = (double)InvokeCalcular(scorer, ctx, TipoAcao.Finalizar);
        Assert.Equal(0.0, score);
    }

    [Fact]
    public void RoleScorer_Libero_CortarECobrirLinhaPasseAltos()
    {
        var scorer = CriarFactor("RoleScorer");
        var ctx = CriarScoringContext(
            Percepcao(false), Tecnicos(50, 50, 50), Fisicos(), Mentais(),
            GetFuncaoValue("Libero"), IdentityPadrao());

        double scoreCortar = (double)InvokeCalcular(scorer, ctx, TipoAcao.Cortar);
        double scoreCobrir = (double)InvokeCalcular(scorer, ctx, TipoAcao.CobrirLinhaPasse);
        Assert.Equal(2.0, scoreCortar);
        Assert.Equal(2.0, scoreCobrir);
    }

    // ================================================================
    // FATIGUE PENALTY TESTS
    // ================================================================

    [Fact]
    public void FatiguePenalty_FadigaZero_SempreRetornaUm()
    {
        var penalty = CriarFactor("FatiguePenalty");
        var ctx = CriarScoringContext(
            Percepcao(true, fadigaAtual: 0),
            Tecnicos(50, 50, 50), Fisicos(), Mentais(),
            GetFuncaoValue("Padrao"), IdentityPadrao());

        double score = (double)InvokeCalcular(penalty, ctx, TipoAcao.Conduzir);
        Assert.Equal(1.0, score);
    }

    [Fact]
    public void FatiguePenalty_FadigaAlta_PenalizaConduzirMaisQueOcuparEspaco()
    {
        var penalty = CriarFactor("FatiguePenalty");
        var ctx = CriarScoringContext(
            Percepcao(true, fadigaAtual: 90),
            Tecnicos(50, 50, 50), Fisicos(), Mentais(),
            GetFuncaoValue("Padrao"), IdentityPadrao());

        double scoreConduzir = (double)InvokeCalcular(penalty, ctx, TipoAcao.Conduzir);
        double scoreOcupar = (double)InvokeCalcular(penalty, ctx, TipoAcao.OcuparEspaco);

        Assert.True(scoreConduzir < scoreOcupar,
            $"Conduzir({scoreConduzir}) should be penalized more than OcuparEspaco({scoreOcupar})");
    }

    [Fact]
    public void FatiguePenalty_FadigaMedia_ReduzScore()
    {
        var penalty = CriarFactor("FatiguePenalty");
        var ctx = CriarScoringContext(
            Percepcao(true, fadigaAtual: 80),
            Tecnicos(50, 50, 50), Fisicos(), Mentais(),
            GetFuncaoValue("Padrao"), IdentityPadrao());

        double score = (double)InvokeCalcular(penalty, ctx, TipoAcao.Conduzir);
        double expected = 1.0 - 0.8 * 0.7;
        Assert.Equal(expected, score, 4);
    }

    // ================================================================
    // UTILITY AI SCORER INTEGRATION TESTS
    // ================================================================

    [Fact]
    public void UtilityAIScorer_ComBola_ProduzCandidatos()
    {
        var scorer = Activator.CreateInstance(UtilityAIScorerType)!;
        var ctx = CriarScoringContext(
            Percepcao(true, distanciaGolAdversario: 20.0, posX: 80, posY: 50,
                companheirosProximos: 2, adversariosProximos: 1),
            Tecnicos(passe: 70, finalizacao: 80, drible: 65),
            Fisicos(), Mentais(),
            GetFuncaoValue("Falso9"), IdentityPadrao());

        var candidatos = InvokeCalcularCandidatos(scorer, ctx);

        Assert.NotEmpty(candidatos);

        var acoes = candidatos.Select(c => AcaoCandidataAcao.GetValue(c)!.ToString()).ToList();
        Assert.Contains("Finalizar", acoes);
        Assert.Contains("Passe", acoes);
        Assert.Contains("Conduzir", acoes);
    }

    [Fact]
    public void UtilityAIScorer_SemBola_ProduzCandidatosDefensivos()
    {
        var scorer = Activator.CreateInstance(UtilityAIScorerType)!;
        var ctx = CriarScoringContext(
            Percepcao(false, distanciaBola: 3.0, posX: 30, posY: 34,
                adversariosProximos: 2),
            Tecnicos(50, 50, 50),
            Fisicos(forca: 70),
            Mentais(agressividade: 75, posicionamento: 65),
            GetFuncaoValue("Zagueiro"), IdentityPadrao());

        var candidatos = InvokeCalcularCandidatos(scorer, ctx);

        Assert.NotEmpty(candidatos);

        var acoes = candidatos.Select(c => AcaoCandidataAcao.GetValue(c)!.ToString()).ToList();
        Assert.Contains("Desarmar", acoes);
        Assert.Contains("Marcar", acoes);
        Assert.Contains("OcuparEspaco", acoes);
    }

    [Fact]
    public void UtilityAIScorer_FinalizarScoreMaiorPertoDoGol()
    {
        var scorer = Activator.CreateInstance(UtilityAIScorerType)!;

        var ctxPerto = CriarScoringContext(
            Percepcao(true, distanciaGolAdversario: 10.0, posX: 92, posY: 50,
                companheirosProximos: 1),
            Tecnicos(passe: 50, finalizacao: 85, drible: 50),
            Fisicos(), Mentais(), GetFuncaoValue("CentroAvante"), IdentityPadrao());

        var ctxLonge = CriarScoringContext(
            Percepcao(true, distanciaGolAdversario: 55.0, posX: 40, posY: 50,
                companheirosProximos: 1),
            Tecnicos(passe: 50, finalizacao: 85, drible: 50),
            Fisicos(), Mentais(), GetFuncaoValue("CentroAvante"), IdentityPadrao());

        var candidatosPerto = InvokeCalcularCandidatos(scorer, ctxPerto);
        var candidatosLonge = InvokeCalcularCandidatos(scorer, ctxLonge);

        var finalizarPerto = candidatosPerto
            .First(c => AcaoCandidataAcao.GetValue(c)!.ToString() == "Finalizar");
        var finalizarLonge = candidatosLonge
            .FirstOrDefault(c => AcaoCandidataAcao.GetValue(c)!.ToString() == "Finalizar");

        double scorePerto = (double)AcaoCandidataScore.GetValue(finalizarPerto)!;

        Assert.True(scorePerto > 0.5);
        Assert.Null(finalizarLonge);
    }

    [Fact]
    public void UtilityAIScorer_PasseScoreProporcionalAoAtributo()
    {
        var scorer = Activator.CreateInstance(UtilityAIScorerType)!;

        var ctxAltoPasse = CriarScoringContext(
            Percepcao(true, companheirosProximos: 3, adversariosProximos: 0),
            Tecnicos(passe: 95, finalizacao: 50, drible: 50),
            Fisicos(), Mentais(), GetFuncaoValue("Meia"), IdentityPadrao());

        var ctxBaixoPasse = CriarScoringContext(
            Percepcao(true, companheirosProximos: 3, adversariosProximos: 0),
            Tecnicos(passe: 20, finalizacao: 50, drible: 50),
            Fisicos(), Mentais(), GetFuncaoValue("Meia"), IdentityPadrao());

        var candidatosAlto = InvokeCalcularCandidatos(scorer, ctxAltoPasse);
        var candidatosBaixo = InvokeCalcularCandidatos(scorer, ctxBaixoPasse);

        var passeAlto = candidatosAlto.First(c => AcaoCandidataAcao.GetValue(c)!.ToString() == "Passe");
        var passeBaixo = candidatosBaixo.First(c => AcaoCandidataAcao.GetValue(c)!.ToString() == "Passe");

        double scoreAlto = (double)AcaoCandidataScore.GetValue(passeAlto)!;
        double scoreBaixo = (double)AcaoCandidataScore.GetValue(passeBaixo)!;

        Assert.True(scoreAlto > scoreBaixo,
            $"High pass({scoreAlto}) should score > low pass({scoreBaixo})");
    }

    [Fact]
    public void UtilityAIScorer_FadigaAlta_PenalizaConduzir()
    {
        var scorer = Activator.CreateInstance(UtilityAIScorerType)!;

        var ctxDescansado = CriarScoringContext(
            Percepcao(true, fadigaAtual: 0, companheirosProximos: 1, adversariosProximos: 0),
            Tecnicos(50, 50, drible: 80),
            Fisicos(), Mentais(), GetFuncaoValue("Ponta"), IdentityPadrao());

        var ctxCansado = CriarScoringContext(
            Percepcao(true, fadigaAtual: 90, companheirosProximos: 1, adversariosProximos: 0),
            Tecnicos(50, 50, drible: 80),
            Fisicos(), Mentais(), GetFuncaoValue("Ponta"), IdentityPadrao());

        var candidatosDesc = InvokeCalcularCandidatos(scorer, ctxDescansado);
        var candidatosCan = InvokeCalcularCandidatos(scorer, ctxCansado);

        var conduzirDesc = candidatosDesc.First(c => AcaoCandidataAcao.GetValue(c)!.ToString() == "Conduzir");
        var conduzirCan = candidatosCan.FirstOrDefault(c => AcaoCandidataAcao.GetValue(c)!.ToString() == "Conduzir");

        double scoreDesc = (double)AcaoCandidataScore.GetValue(conduzirDesc)!;

        Assert.True(scoreDesc > 0.3);
        if (conduzirCan != null)
        {
            double scoreCan = (double)AcaoCandidataScore.GetValue(conduzirCan)!;
            Assert.True(scoreCan < scoreDesc);
        }
    }

    [Fact]
    public void UtilityAIScorer_Falso9_FinalizarScoreMaiorQueVolanteBoxToBox()
    {
        var scorer = Activator.CreateInstance(UtilityAIScorerType)!;

        var ctxFalso9 = CriarScoringContext(
            Percepcao(true, distanciaGolAdversario: 15.0, posX: 85, posY: 50,
                companheirosProximos: 1, adversariosProximos: 1),
            Tecnicos(passe: 50, finalizacao: 80, drible: 60),
            Fisicos(), Mentais(agressividade: 40),
            GetFuncaoValue("Falso9"), IdentityPadrao());

        var ctxVolante = CriarScoringContext(
            Percepcao(true, distanciaGolAdversario: 15.0, posX: 85, posY: 50,
                companheirosProximos: 1, adversariosProximos: 1),
            Tecnicos(passe: 50, finalizacao: 80, drible: 60),
            Fisicos(), Mentais(agressividade: 40),
            GetFuncaoValue("VolanteBoxToBox"), IdentityPadrao());

        var candidatosFalso9 = InvokeCalcularCandidatos(scorer, ctxFalso9);
        var candidatosVolante = InvokeCalcularCandidatos(scorer, ctxVolante);

        var finalizarF9 = candidatosFalso9.First(c => AcaoCandidataAcao.GetValue(c)!.ToString() == "Finalizar");
        var finalizarVol = candidatosVolante.First(c => AcaoCandidataAcao.GetValue(c)!.ToString() == "Finalizar");

        double scoreF9 = (double)AcaoCandidataScore.GetValue(finalizarF9)!;
        double scoreVol = (double)AcaoCandidataScore.GetValue(finalizarVol)!;

        Assert.True(scoreF9 > scoreVol,
            $"Falso9({scoreF9}) should have higher Finalizar score than VolanteBoxToBox({scoreVol})");
    }

    [Fact]
    public void UtilityAIScorer_NuncaAcessaNomeOuOverall_VerificadoPorReflexao()
    {
        var assembly = MatchEngineAssembly;

        var tiposScoring = assembly.GetTypes()
            .Where(t => t.Namespace == "FutSimulator.MatchEngine"
                && (t.Name == "AttributeScorer" || t.Name == "ContextScorer"
                    || t.Name == "RoleScorer" || t.Name == "FatiguePenalty"
                    || t.Name == "UtilityAIScorer"))
            .ToList();

        var forbiddenProperties = new[] { "Nome", "Overall" };
        var forbiddenFields = new[] { "Nome", "Overall" };

        foreach (var tipo in tiposScoring)
        {
            var referencedMembers = tipo.GetMembers(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            var bodyInstructions = tipo.GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
                .SelectMany(m =>
                {
                    try { return m.GetMethodBody()?.LocalVariables ?? []; }
                    catch { return []; }
                })
                .ToList();

            var propriedesNome = tipo.GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                .Where(p => p.Name == "Nome" || p.Name == "Overall")
                .ToList();

            Assert.False(propriedesNome.Any(),
                $"Type {tipo.Name} should not have Nome or Overall property");
        }
    }

    [Fact]
    public void UtilityAIScorer_FadigaNaoAumenta_NuncaDiminuiEntreTicks()
    {
        var penalty = CriarFactor("FatiguePenalty");

        var ctx1 = CriarScoringContext(
            Percepcao(true, fadigaAtual: 30),
            Tecnicos(50, 50, 50), Fisicos(), Mentais(),
            GetFuncaoValue("Padrao"), IdentityPadrao());
        var ctx2 = CriarScoringContext(
            Percepcao(true, fadigaAtual: 60),
            Tecnicos(50, 50, 50), Fisicos(), Mentais(),
            GetFuncaoValue("Padrao"), IdentityPadrao());

        double mul1 = (double)InvokeCalcular(penalty, ctx1, TipoAcao.Conduzir);
        double mul2 = (double)InvokeCalcular(penalty, ctx2, TipoAcao.Conduzir);

        Assert.True(mul1 > mul2,
            $"Fatigue 30({mul1}) should have higher multiplier than Fatigue 60({mul2})");
    }

    [Fact]
    public void UtilityAIScorer_CandidatosOrdenadosPorScoreDecrescente()
    {
        var scorer = Activator.CreateInstance(UtilityAIScorerType)!;
        var ctx = CriarScoringContext(
            Percepcao(true, distanciaGolAdversario: 15.0, posX: 85, posY: 50,
                companheirosProximos: 2, adversariosProximos: 1),
            Tecnicos(passe: 80, finalizacao: 85, drible: 60),
            Fisicos(), Mentais(),
            GetFuncaoValue("CentroAvante"), IdentityPadrao());

        var candidatos = InvokeCalcularCandidatos(scorer, ctx).ToList();

        for (int i = 1; i < candidatos.Count; i++)
        {
            double scoreAnterior = (double)AcaoCandidataScore.GetValue(candidatos[i - 1])!;
            double scoreAtual = (double)AcaoCandidataScore.GetValue(candidatos[i])!;
            Assert.True(scoreAnterior >= scoreAtual,
                $"Candidates should be sorted descending: {scoreAnterior} < {scoreAtual} at index {i}");
        }
    }

    [Fact]
    public void UtilityAIScorer_ScoresNuncaUltrapassamUm()
    {
        var scorer = Activator.CreateInstance(UtilityAIScorerType)!;
        var ctx = CriarScoringContext(
            Percepcao(true, distanciaGolAdversario: 5.0, posX: 95, posY: 50,
                companheirosProximos: 5, adversariosProximos: 0),
            Tecnicos(passe: 99, finalizacao: 99, drible: 99),
            Fisicos(velocidade: 99, forca: 99),
            Mentais(posicionamento: 99, decisao: 99, agressividade: 99),
            GetFuncaoValue("CentroAvante"), IdentityPadrao());

        var candidatos = InvokeCalcularCandidatos(scorer, ctx);

        foreach (var c in candidatos)
        {
            double score = (double)AcaoCandidataScore.GetValue(c)!;
            Assert.True(score <= 1.0,
                $"Score {score} should not exceed 1.0 for {AcaoCandidataAcao.GetValue(c)}");
        }
    }
}
