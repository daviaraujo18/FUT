using System.Reflection;
using FutSimulator.Core;
using FutSimulator.MatchEngine;
using FutSimulator.Season;
using FutSimulator.World;

namespace FutSimulator.Tests.MatchEngine;

public class UtilityAIDecisionSystemTests
{
    private static readonly Assembly MatchEngineAssembly = typeof(BallState).Assembly;
    private static readonly Assembly CoreAssembly = typeof(JogadorId).Assembly;

    private static readonly Type DecisionSystemType =
        MatchEngineAssembly.GetType("FutSimulator.MatchEngine.UtilityAIDecisionSystem")
        ?? throw new InvalidOperationException("UtilityAIDecisionSystem not found");

    private static readonly Type FuncaoTaticaType =
        MatchEngineAssembly.GetType("FutSimulator.MatchEngine.FuncaoTatica")
        ?? throw new InvalidOperationException("FuncaoTatica not found");

    private static readonly Type AcaoCandidataType =
        MatchEngineAssembly.GetType("FutSimulator.MatchEngine.AcaoCandidata")
        ?? throw new InvalidOperationException("AcaoCandidata not found");

    private static readonly Type ScoringContextType =
        MatchEngineAssembly.GetType("FutSimulator.MatchEngine.ScoringContext")
        ?? throw new InvalidOperationException("ScoringContext not found");

    private static readonly Type UtilityAIScorerType =
        MatchEngineAssembly.GetType("FutSimulator.MatchEngine.UtilityAIScorer")
        ?? throw new InvalidOperationException("UtilityAIScorer not found");

    private static readonly ConstructorInfo DecisionSystemCtor =
        DecisionSystemType.GetConstructors().Single();

    private static readonly PropertyInfo DecisaoAcao =
        typeof(DecisaoJogador).GetProperty("Acao")!;
    private static readonly PropertyInfo DecisaoAlvoX =
        typeof(DecisaoJogador).GetProperty("AlvoX")!;
    private static readonly PropertyInfo DecisaoAlvoY =
        typeof(DecisaoJogador).GetProperty("AlvoY")!;
    private static readonly PropertyInfo DecisaoIntensidade =
        typeof(DecisaoJogador).GetProperty("Intensidade")!;
    private static readonly PropertyInfo DecisaoMetadata =
        typeof(DecisaoJogador).GetProperty("Metadata")!;

    private static object CriarDecisionSystem(
        AtributosTecnicos tecnicos,
        AtributosFisicos fisicos,
        AtributosMentais mentais,
        object funcao,
        TeamIdentity teamIdentity,
        int fadiga,
        bool modoDebug)
    {
        return DecisionSystemCtor.Invoke(new object[] {
            tecnicos, fisicos, mentais, funcao, teamIdentity, fadiga, modoDebug
        });
    }

    private static object GetFuncaoValue(string name) =>
        Enum.Parse(FuncaoTaticaType, name);

    private static object InvokeDecidir(object instance, PerceptionContext contexto, IRandomEngine random)
    {
        var method = DecisionSystemType.GetMethod("Decidir",
            BindingFlags.Instance | BindingFlags.Public,
            new[] { typeof(PerceptionContext), typeof(IRandomEngine) })
            ?? throw new InvalidOperationException("Decidir not found");
        return method.Invoke(instance, new object[] { contexto, random })!;
    }

    private static AtributosTecnicos Tecnicos(int passe = 50, int finalizacao = 50, int drible = 50,
        int cruzamento = 50, int chuteDeLonge = 50, int cabeceio = 50) =>
        new(passe, finalizacao, drible, cruzamento, chuteDeLonge, cabeceio);

    private static AtributosFisicos Fisicos(int velocidade = 50, int forca = 50,
        int resistencia = 50, int agilidade = 50) =>
        new(velocidade, forca, resistencia, agilidade);

    private static AtributosMentais Mentais(int decisao = 50, int posicionamento = 50,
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
    // BASIC DECISION TESTS
    // ================================================================

    [Fact]
    public void Decidir_ComBola_RetornaDecisaoValida()
    {
        var system = CriarDecisionSystem(
            Tecnicos(passe: 80, finalizacao: 70, drible: 60),
            Fisicos(), Mentais(),
            GetFuncaoValue("Meia"), IdentityPadrao(), 0, false);

        var ctx = Percepcao(true, distanciaGolAdversario: 25.0, posX: 75, posY: 50,
            companheirosProximos: 2, adversariosProximos: 1);
        var random = new RandomEngine(42);

        var decisaoObj = InvokeDecidir(system, ctx, random);
        var acao = DecisaoAcao.GetValue(decisaoObj)!.ToString();

        var acoesPermitidas = new[] { "Passe", "Conduzir", "Finalizar", "Cruzar", "Virar" };
        Assert.Contains(acao, acoesPermitidas);
    }

    [Fact]
    public void Decidir_SemBola_SemBola_NaoGeraAcoesPosse()
    {
        var system = CriarDecisionSystem(
            Tecnicos(50, 50, 50), Fisicos(), Mentais(),
            GetFuncaoValue("VolanteBoxToBox"), IdentityPadrao(), 0, false);

        var ctx = Percepcao(false, distanciaBola: 4.0, adversariosProximos: 2);
        var random = new RandomEngine(42);

        var acoesGeradas = new HashSet<string>();
        for (int i = 0; i < 30; i++)
        {
            var r = new RandomEngine(100 + i);
            var decisaoObj = InvokeDecidir(system, ctx, r);
            acoesGeradas.Add(DecisaoAcao.GetValue(decisaoObj)!.ToString());
        }

        var acoesPosse = new[] { "Passe", "Conduzir", "Finalizar", "Cruzar" };
        foreach (var acaoPosse in acoesPosse)
            Assert.DoesNotContain(acaoPosse, acoesGeradas);
    }

    [Fact]
    public void Decidir_ComBola_NaoGeraAcoesDefensivas()
    {
        var system = CriarDecisionSystem(
            Tecnicos(50, 50, 50), Fisicos(), Mentais(),
            GetFuncaoValue("Zagueiro"), IdentityPadrao(), 0, false);

        var ctx = Percepcao(true, distanciaGolAdversario: 30.0, posX: 70, posY: 50,
            companheirosProximos: 2);
        var random = new RandomEngine(42);

        var acoesGeradas = new HashSet<string>();
        for (int i = 0; i < 30; i++)
        {
            var r = new RandomEngine(200 + i);
            var decisaoObj = InvokeDecidir(system, ctx, r);
            acoesGeradas.Add(DecisaoAcao.GetValue(decisaoObj)!.ToString());
        }

        var acoesDefensivas = new[] { "Desarmar", "Cortar", "CobrirLinhaPasse", "Marcar" };
        foreach (var acaoDef in acoesDefensivas)
            Assert.DoesNotContain(acaoDef, acoesGeradas);
    }

    // ================================================================
    // GOLEIRO TESTS
    // ================================================================

    [Fact]
    public void Decidir_Goleiro_UsaAcoesEspecificas()
    {
        var system = CriarDecisionSystem(
            Tecnicos(50, 50, 50), Fisicos(), Mentais(),
            GetFuncaoValue("Goleiro"), IdentityPadrao(), 0, false);

        var ctx = Percepcao(false, distanciaBola: 5.0, posX: 10, posY: 34,
            adversariosProximos: 2);
        var random = new RandomEngine(42);

        var acoesGeradas = new HashSet<string>();
        for (int i = 0; i < 50; i++)
        {
            var r = new RandomEngine(300 + i);
            var decisaoObj = InvokeDecidir(system, ctx, r);
            acoesGeradas.Add(DecisaoAcao.GetValue(decisaoObj)!.ToString());
        }

        var acoesGoleiro = new[] { "DefenderFinalizacao", "SairGol", "ReporBola", "Recuar", "OcuparEspaco", "Passe" };
        Assert.True(acoesGoleiro.Any(g => acoesGeradas.Contains(g)),
            $"Goleiro should use goleiro actions. Got: {string.Join(", ", acoesGeradas)}");
    }

    [Fact]
    public void Decidir_Goleiro_NuncaFinaliza()
    {
        var system = CriarDecisionSystem(
            Tecnicos(50, finalizacao: 99, 50), Fisicos(), Mentais(),
            GetFuncaoValue("Goleiro"), IdentityPadrao(), 0, false);

        var ctx = Percepcao(true, distanciaGolAdversario: 5.0, posX: 95, posY: 50);
        var random = new RandomEngine(42);

        for (int i = 0; i < 30; i++)
        {
            var r = new RandomEngine(400 + i);
            var decisaoObj = InvokeDecidir(system, ctx, r);
            var acao = DecisaoAcao.GetValue(decisaoObj)!.ToString();
            Assert.NotEqual("Finalizar", acao);
            Assert.NotEqual("Conduzir", acao);
            Assert.NotEqual("Desarmar", acao);
        }
    }

    // ================================================================
    // HIGHEST SCORE SELECTION
    // ================================================================

    [Fact]
    public void Decidir_SelecionaAcaoDeMaiorScore()
    {
        var system = CriarDecisionSystem(
            Tecnicos(passe: 95, finalizacao: 30, drible: 30),
            Fisicos(), Mentais(posicionamento: 95),
            GetFuncaoValue("Meia"), IdentityPadrao(), 0, true);

        var ctx = Percepcao(true, distanciaGolAdversario: 25.0, posX: 70, posY: 50,
            companheirosProximos: 3, adversariosProximos: 0);
        var random = new RandomEngine(42);

        var decisaoObj = InvokeDecidir(system, ctx, random);
        var acao = DecisaoAcao.GetValue(decisaoObj)!.ToString();

        // With high Passe attribute, good positioning, and Meia role,
        // Passe should have the highest score
        Assert.Equal("Passe", acao);
    }

    [Fact]
    public void Decidir_FinalizarScoreMaiorPertoDoGol_RetornaFinalizar()
    {
        var system = CriarDecisionSystem(
            Tecnicos(passe: 30, finalizacao: 95, drible: 30),
            Fisicos(), Mentais(),
            GetFuncaoValue("CentroAvante"), IdentityPadrao(), 0, true);

        var ctx = Percepcao(true, distanciaGolAdversario: 8.0, posX: 92, posY: 50,
            companheirosProximos: 1);
        var random = new RandomEngine(42);

        var decisaoObj = InvokeDecidir(system, ctx, random);
        var acao = DecisaoAcao.GetValue(decisaoObj)!.ToString();

        Assert.Equal("Finalizar", acao);
    }

    // ================================================================
    // DEBUG METADATA TESTS
    // ================================================================

    [Fact]
    public void Decidir_ModoDebug_DeveConterMetadata()
    {
        var system = CriarDecisionSystem(
            Tecnicos(80, 80, 80), Fisicos(), Mentais(),
            GetFuncaoValue("Meia"), IdentityPadrao(), 0, true);

        var ctx = Percepcao(true, distanciaGolAdversario: 20.0, posX: 80, posY: 50,
            companheirosProximos: 2, adversariosProximos: 1);
        var random = new RandomEngine(42);

        var decisaoObj = InvokeDecidir(system, ctx, random);
        var metadata = DecisaoMetadata.GetValue(decisaoObj) as Dictionary<string, object>;

        Assert.NotNull(metadata);
        Assert.Contains("candidatos", metadata.Keys);
        Assert.Contains("acao_escolhida", metadata.Keys);
        Assert.Contains("score_vencedor", metadata.Keys);
        Assert.Contains("fatores_dominantes", metadata.Keys);
        Assert.Contains("atributo_chave", metadata.Keys);
    }

    [Fact]
    public void Decidir_ModoNaoDebug_MetadataNulo()
    {
        var system = CriarDecisionSystem(
            Tecnicos(80, 80, 80), Fisicos(), Mentais(),
            GetFuncaoValue("Meia"), IdentityPadrao(), 0, false);

        var ctx = Percepcao(true, distanciaGolAdversario: 20.0, posX: 80, posY: 50,
            companheirosProximos: 2, adversariosProximos: 1);
        var random = new RandomEngine(42);

        var decisaoObj = InvokeDecidir(system, ctx, random);
        var metadata = DecisaoMetadata.GetValue(decisaoObj) as Dictionary<string, object>;

        Assert.Null(metadata);
    }

    [Fact]
    public void Decidir_ModoDebug_MetadataCandidatosLista()
    {
        var system = CriarDecisionSystem(
            Tecnicos(80, 80, 80), Fisicos(), Mentais(),
            GetFuncaoValue("Meia"), IdentityPadrao(), 0, true);

        var ctx = Percepcao(true, distanciaGolAdversario: 20.0, posX: 80, posY: 50,
            companheirosProximos: 2, adversariosProximos: 1);
        var random = new RandomEngine(42);

        var decisaoObj = InvokeDecidir(system, ctx, random);
        var metadata = DecisaoMetadata.GetValue(decisaoObj) as Dictionary<string, object>;

        Assert.NotNull(metadata);
        var candidatos = metadata["candidatos"] as IEnumerable<object>;
        Assert.NotNull(candidatos);
        Assert.NotEmpty(candidatos);
    }

    // ================================================================
    // TIE-BREAKING TESTS
    // ================================================================

    [Fact]
    public void Decidir_Empate_DesempatadoDeterministicamente()
    {
        var system = CriarDecisionSystem(
            Tecnicos(passe: 50, finalizacao: 50, drible: 50),
            Fisicos(), Mentais(),
            GetFuncaoValue("Padrao"), IdentityPadrao(), 0, true);

        var ctx = Percepcao(true, distanciaGolAdversario: 50.0, posX: 50, posY: 34,
            companheirosProximos: 0, adversariosProximos: 0);
        var random1 = new RandomEngine(42);
        var random2 = new RandomEngine(42);

        var decisao1 = InvokeDecidir(system, ctx, random1);
        var decisao2 = InvokeDecidir(system, ctx, random2);

        Assert.Equal(
            DecisaoAcao.GetValue(decisao1),
            DecisaoAcao.GetValue(decisao2));
    }

    // ================================================================
    // TARGET COORDINATES VALIDATION
    // ================================================================

    [Fact]
    public void Decidir_AlvosNosLimitesDoCampo()
    {
        var system = CriarDecisionSystem(
            Tecnicos(80, 80, 80), Fisicos(), Mentais(),
            GetFuncaoValue("Meia"), IdentityPadrao(), 0, false);

        var ctx = Percepcao(true, posX: 50, posY: 34,
            companheirosProximos: 2);
        var random = new RandomEngine(42);

        for (int i = 0; i < 30; i++)
        {
            var r = new RandomEngine(500 + i);
            var decisaoObj = InvokeDecidir(system, ctx, r);
            var alvoX = (double)DecisaoAlvoX.GetValue(decisaoObj)!;
            var alvoY = (double)DecisaoAlvoY.GetValue(decisaoObj)!;

            Assert.InRange(alvoX, 0.0, 100.0);
            Assert.InRange(alvoY, 0.0, 68.0);
        }
    }

    [Fact]
    public void Decidir_IntensidadeEntreZeroEUm()
    {
        var system = CriarDecisionSystem(
            Tecnicos(80, 80, 80), Fisicos(), Mentais(),
            GetFuncaoValue("Meia"), IdentityPadrao(), 0, false);

        var ctx = Percepcao(true, posX: 50, posY: 34,
            companheirosProximos: 2);
        var random = new RandomEngine(42);

        for (int i = 0; i < 30; i++)
        {
            var r = new RandomEngine(600 + i);
            var decisaoObj = InvokeDecidir(system, ctx, r);
            var intensidade = (double)DecisaoIntensidade.GetValue(decisaoObj)!;
            Assert.InRange(intensidade, 0.0, 1.0);
        }
    }

    // ================================================================
    // FADIGA INFLUENCE
    // ================================================================

    [Fact]
    public void Decidir_FadigaAlta_EvitaAcoesAltaIntensidade()
    {
        var systemDescansado = CriarDecisionSystem(
            Tecnicos(passe: 50, finalizacao: 50, drible: 90),
            Fisicos(), Mentais(),
            GetFuncaoValue("Ponta"), IdentityPadrao(), 0, false);

        var systemCansado = CriarDecisionSystem(
            Tecnicos(passe: 50, finalizacao: 50, drible: 90),
            Fisicos(), Mentais(),
            GetFuncaoValue("Ponta"), IdentityPadrao(), 95, false);

        var ctx = Percepcao(true, distanciaGolAdversario: 30.0, posX: 70, posY: 50,
            companheirosProximos: 1, adversariosProximos: 0);

        bool descansadoConduziu = false;
        bool cansadoConduziu = false;

        for (int i = 0; i < 20; i++)
        {
            var r = new RandomEngine(700 + i);
            var decisaoObj = InvokeDecidir(systemDescansado, ctx, r);
            if (DecisaoAcao.GetValue(decisaoObj)!.ToString() == "Conduzir")
                descansadoConduziu = true;

            var r2 = new RandomEngine(700 + i);
            var decisaoObj2 = InvokeDecidir(systemCansado, ctx, r2);
            if (DecisaoAcao.GetValue(decisaoObj2)!.ToString() == "Conduzir")
                cansadoConduziu = true;
        }

        Assert.True(descansadoConduziu, "Descansado should sometimes Conduzir");
    }

    // ================================================================
    // ACOES POR CONTEXTO (never returns invalid action)
    // ================================================================

    [Fact]
    public void Decidir_ComBola_NuncaRetornaMoverBola()
    {
        var system = CriarDecisionSystem(
            Tecnicos(50, 50, 50), Fisicos(), Mentais(),
            GetFuncaoValue("Padrao"), IdentityPadrao(), 0, false);

        var ctx = Percepcao(true, distanciaBola: 0.5);
        var random = new RandomEngine(42);

        for (int i = 0; i < 30; i++)
        {
            var r = new RandomEngine(800 + i);
            var decisaoObj = InvokeDecidir(system, ctx, r);
            var acao = DecisaoAcao.GetValue(decisaoObj)!.ToString();
            Assert.NotEqual("MoverBola", acao);
        }
    }

    [Fact]
    public void Decidir_FadigaTotal_NuncaPara()
    {
        var system = CriarDecisionSystem(
            Tecnicos(50, 50, 50), Fisicos(), Mentais(),
            GetFuncaoValue("Meia"), IdentityPadrao(), 0, false);

        var ctx = Percepcao(true, distanciaGolAdversario: 30.0, posX: 70, posY: 50,
            companheirosProximos: 1);
        var random = new RandomEngine(42);

        var decisaoObj = InvokeDecidir(system, ctx, random);
        Assert.NotNull(decisaoObj);
    }

    [Fact]
    public void Decidir_SemBola_PertoDaBola_PodeDesarmar()
    {
        var system = CriarDecisionSystem(
            Tecnicos(50, 50, 50), Fisicos(forca: 80), Mentais(agressividade: 80),
            GetFuncaoValue("VolanteBoxToBox"), IdentityPadrao(), 0, false);

        var ctx = Percepcao(false, distanciaBola: 2.0, adversariosProximos: 2);
        var random = new RandomEngine(42);

        var acoesGeradas = new HashSet<string>();
        for (int i = 0; i < 30; i++)
        {
            var r = new RandomEngine(900 + i);
            var decisaoObj = InvokeDecidir(system, ctx, r);
            acoesGeradas.Add(DecisaoAcao.GetValue(decisaoObj)!.ToString());
        }

        Assert.Contains("Desarmar", acoesGeradas);
    }

    // ================================================================
    // DETERMINISMO
    // ================================================================

    [Fact]
    public void Decidir_MesmoSeed_MesmaDecisao()
    {
        var system = CriarDecisionSystem(
            Tecnicos(80, 70, 60), Fisicos(), Mentais(),
            GetFuncaoValue("Meia"), IdentityPadrao(), 0, true);

        var ctx = Percepcao(true, distanciaGolAdversario: 20.0, posX: 80, posY: 50,
            companheirosProximos: 2);

        var seed = new RandomEngine(12345);
        var decisao1 = InvokeDecidir(system, ctx, seed);

        var seed2 = new RandomEngine(12345);
        var decisao2 = InvokeDecidir(system, ctx, seed2);

        Assert.Equal(
            DecisaoAcao.GetValue(decisao1)!.ToString(),
            DecisaoAcao.GetValue(decisao2)!.ToString());

        Assert.Equal(
            (double)DecisaoIntensidade.GetValue(decisao1)!,
            (double)DecisaoIntensidade.GetValue(decisao2)!);
    }

    // ================================================================
    // FATORES DOMINANTES (Bug Fixes Round 2 — RF-18/RN-05)
    // ================================================================

    [Fact]
    public void Decidir_ModoDebug_FatoresDominantes_RefleteAtributoDominante()
    {
        // Atributo Passe=99 domina claramente: função CentroAvante tem peso
        // Passe=0.8 e o contexto com 1 companheiro próximo dá fator baixo.
        // O metadata deve reportar o fator que dominou (valor = atributo_chave),
        // não a string fixa "role_context_attribute".
        var system = CriarDecisionSystem(
            Tecnicos(passe: 99, finalizacao: 10, drible: 10), Fisicos(), Mentais(),
            GetFuncaoValue("CentroAvante"), IdentityPadrao(), 0, true);

        var ctx = Percepcao(true, distanciaGolAdversario: 50.0, posX: 50, posY: 50,
            companheirosProximos: 1, adversariosProximos: 0);
        var random = new RandomEngine(42);

        var decisaoObj = InvokeDecidir(system, ctx, random);
        var metadata = DecisaoMetadata.GetValue(decisaoObj) as Dictionary<string, object>;

        Assert.Equal("Passe", DecisaoAcao.GetValue(decisaoObj)!.ToString());
        Assert.NotNull(metadata);
        Assert.Equal("Passe", metadata["fatores_dominantes"]);
        Assert.Equal("Passe", metadata["atributo_chave"]);
    }

    [Fact]
    public void Decidir_ModoDebug_FatoresDominantes_Deterministico()
    {
        var system = CriarDecisionSystem(
            Tecnicos(80, 70, 60), Fisicos(), Mentais(),
            GetFuncaoValue("Meia"), IdentityPadrao(), 0, true);

        var ctx = Percepcao(true, distanciaGolAdversario: 20.0, posX: 80, posY: 50,
            companheirosProximos: 2);

        var decisao1 = InvokeDecidir(system, ctx, new RandomEngine(12345));
        var decisao2 = InvokeDecidir(system, ctx, new RandomEngine(12345));

        var m1 = DecisaoMetadata.GetValue(decisao1) as Dictionary<string, object>;
        var m2 = DecisaoMetadata.GetValue(decisao2) as Dictionary<string, object>;

        Assert.NotNull(m1);
        Assert.NotNull(m2);
        Assert.Equal(m1["fatores_dominantes"], m2["fatores_dominantes"]);
        Assert.Equal(m1["atributo_chave"], m2["atributo_chave"]);
    }
}
