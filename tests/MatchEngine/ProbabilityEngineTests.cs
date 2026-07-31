using System.Reflection;
using FutSimulator.Core;
using FutSimulator.MatchEngine;
using FutSimulator.World;

namespace FutSimulator.Tests.MatchEngine;

public class ProbabilityEngineTests
{
    private static readonly Assembly MatchEngineAssembly = typeof(BallState).Assembly;

    private static readonly Type ProbabilityEngineType =
        MatchEngineAssembly.GetType("FutSimulator.MatchEngine.ProbabilityEngine")
        ?? throw new InvalidOperationException("ProbabilityEngine not found");

    private static readonly Type ResultadoAcaoType =
        MatchEngineAssembly.GetType("FutSimulator.MatchEngine.ResultadoAcao")
        ?? throw new InvalidOperationException("ResultadoAcao not found");

    private static readonly Type ResultadoTipoType =
        MatchEngineAssembly.GetType("FutSimulator.MatchEngine.ResultadoTipo")
        ?? throw new InvalidOperationException("ResultadoTipo not found");

    private static readonly MethodInfo ResolverMethod =
        ProbabilityEngineType.GetMethod("Resolver",
            BindingFlags.Instance | BindingFlags.Public,
            new[] {
                typeof(TipoAcao),
                typeof(PerceptionContext),
                typeof(AtributosTecnicos),
                typeof(AtributosFisicos),
                typeof(AtributosMentais),
                typeof(IRandomEngine),
                typeof(bool)
            })
        ?? throw new InvalidOperationException("Resolver not found");

    private static readonly PropertyInfo ResultadoTipoProp =
        ResultadoAcaoType.GetProperty("Tipo")!;
    private static readonly PropertyInfo ResultadoProbBaseProp =
        ResultadoAcaoType.GetProperty("ProbabilidadeBase")!;
    private static readonly PropertyInfo ResultadoRollProp =
        ResultadoAcaoType.GetProperty("RandomRoll")!;
    private static readonly PropertyInfo ResultadoMetadataProp =
        ResultadoAcaoType.GetProperty("Metadados")!;

    private static object InvokeResolver(
        object engine, TipoAcao acao, PerceptionContext ctx,
        AtributosTecnicos tec, AtributosFisicos fis, AtributosMentais men,
        IRandomEngine rng, bool modoDebug)
    {
        return ResolverMethod.Invoke(engine, new object[] {
            acao, ctx, tec, fis, men, rng, modoDebug
        })!;
    }

    private static string GetResultadoTipo(object resultado)
    {
        var tipoObj = ResultadoTipoProp.GetValue(resultado)!;
        return tipoObj.ToString()!;
    }

    private static double GetProbBase(object resultado)
    {
        return (double)ResultadoProbBaseProp.GetValue(resultado)!;
    }

    private static double GetRoll(object resultado)
    {
        return (double)ResultadoRollProp.GetValue(resultado)!;
    }

    private static Dictionary<string, object>? GetMetadata(object resultado)
    {
        return (Dictionary<string, object>?)ResultadoMetadataProp.GetValue(resultado);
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
        int fadigaAtual = 0) =>
        new(distanciaBola, 0.0, distanciaGolAdversario, distanciaGolProprio,
            companheirosProximos, adversariosProximos, bolaPropriaPosse,
            posX, posY, fadigaAtual, false, true);

    private static IRandomEngine CriarRandom(int seed = 42) => new RandomEngine(seed);

    private static object CriarEngine() => Activator.CreateInstance(ProbabilityEngineType)!;

    [Fact]
    public void Determinismo_MesmoSeed_MesmoResultado()
    {
        var engine = CriarEngine();
        var ctx = Percepcao(true, distanciaBola: 15.0, adversariosProximos: 2);
        var tec = Tecnicos(passe: 80, finalizacao: 70, drible: 75);
        var fis = Fisicos();
        var men = Mentais();

        var rng1 = CriarRandom(12345);
        var rng2 = CriarRandom(12345);

        var res1 = InvokeResolver(engine, TipoAcao.Passe, ctx, tec, fis, men, rng1, false);
        var res2 = InvokeResolver(engine, TipoAcao.Passe, ctx, tec, fis, men, rng2, false);

        Assert.Equal(GetResultadoTipo(res1), GetResultadoTipo(res2));
        Assert.Equal(GetProbBase(res1), GetProbBase(res2), 6);
        Assert.Equal(GetRoll(res1), GetRoll(res2), 6);
    }

    [Fact]
    public void SeedsDiferentes_ResultadosDiferentes()
    {
        var engine = CriarEngine();
        var ctx = Percepcao(true, distanciaBola: 30.0, adversariosProximos: 1);
        var tec = Tecnicos(passe: 50);
        var fis = Fisicos();
        var men = Mentais();

        var resultados = new HashSet<string>();
        for (int seed = 0; seed < 50; seed++)
        {
            var rng = CriarRandom(seed);
            var res = InvokeResolver(engine, TipoAcao.Passe, ctx, tec, fis, men, rng, false);
            resultados.Add(GetResultadoTipo(res));
        }

        Assert.True(resultados.Count >= 2,
            $"Esperava Sucesso e Falha entre 50 seeds, obteve: {string.Join(", ", resultados)}");
    }

    [Fact]
    public void Passe_Longo_MaisFalhaQueCurto()
    {
        var engine = CriarEngine();
        var tec = Tecnicos(passe: 60);
        var fis = Fisicos();
        var men = Mentais();

        const int trials = 200;

        int sucessoCurto = 0, sucessoLongo = 0;
        for (int seed = 0; seed < trials; seed++)
        {
            var rngCurto = CriarRandom(seed);
            var rngLongo = CriarRandom(seed);

            var ctxCurto = Percepcao(true, distanciaBola: 5.0, adversariosProximos: 0);
            var ctxLongo = Percepcao(true, distanciaBola: 80.0, adversariosProximos: 0);

            var resCurto = InvokeResolver(engine, TipoAcao.Passe, ctxCurto, tec, fis, men, rngCurto, false);
            var resLongo = InvokeResolver(engine, TipoAcao.Passe, ctxLongo, tec, fis, men, rngLongo, false);

            if (GetResultadoTipo(resCurto) == "Sucesso") sucessoCurto++;
            if (GetResultadoTipo(resLongo) == "Sucesso") sucessoLongo++;
        }

        Assert.True(sucessoCurto > sucessoLongo,
            $"Passes curtos({sucessoCurto}) deveriam ser mais sucesso que longos({sucessoLongo})");
    }

    [Fact]
    public void Passe_PressaoAlta_ReduzChance()
    {
        var engine = CriarEngine();
        var tec = Tecnicos(passe: 50);
        var fis = Fisicos();
        var men = Mentais();

        const int trials = 500;
        int sucessoSemPressao = 0, sucessoComPressao = 0;

        for (int seed = 0; seed < trials; seed++)
        {
            var rngSem = CriarRandom(seed);
            var rngCom = CriarRandom(seed);

            var ctxSem = Percepcao(true, distanciaBola: 20.0, adversariosProximos: 0);
            var ctxCom = Percepcao(true, distanciaBola: 20.0, adversariosProximos: 4);

            var resSem = InvokeResolver(engine, TipoAcao.Passe, ctxSem, tec, fis, men, rngSem, false);
            var resCom = InvokeResolver(engine, TipoAcao.Passe, ctxCom, tec, fis, men, rngCom, false);

            if (GetResultadoTipo(resSem) == "Sucesso") sucessoSemPressao++;
            if (GetResultadoTipo(resCom) == "Sucesso") sucessoComPressao++;
        }

        Assert.True(sucessoSemPressao > sucessoComPressao,
            $"Sem pressao({sucessoSemPressao}) > Com pressao({sucessoComPressao})");
    }

    [Fact]
    public void Finalizar_CurtaDistancia_MaisAcertoQueLonga()
    {
        var engine = CriarEngine();
        var tec = Tecnicos(finalizacao: 70, chuteDeLonge: 60);
        var fis = Fisicos();
        var men = Mentais();

        const int trials = 300;
        int acertoCurto = 0, acertoLongo = 0;

        for (int seed = 0; seed < trials; seed++)
        {
            var rngCurto = CriarRandom(seed);
            var rngLongo = CriarRandom(seed);

            var ctxCurto = Percepcao(true, distanciaGolAdversario: 5.0, adversariosProximos: 1);
            var ctxLongo = Percepcao(true, distanciaGolAdversario: 70.0, adversariosProximos: 1);

            var resCurto = InvokeResolver(engine, TipoAcao.Finalizar, ctxCurto, tec, fis, men, rngCurto, false);
            var resLongo = InvokeResolver(engine, TipoAcao.Finalizar, ctxLongo, tec, fis, men, rngLongo, false);

            if (GetResultadoTipo(resCurto) != "Falha") acertoCurto++;
            if (GetResultadoTipo(resLongo) != "Falha") acertoLongo++;
        }

        Assert.True(acertoCurto > acertoLongo,
            $"Curta({acertoCurto}) > Longa({acertoLongo}) acertos ao gol");
    }

    [Fact]
    public void Conduzir_DribleAlto_MaisSucessoQueBaixo()
    {
        var engine = CriarEngine();
        var fis = Fisicos(agilidade: 50);
        var men = Mentais(decisao: 50);

        const int trials = 300;
        int sucessoAlto = 0, sucessoBaixo = 0;

        for (int seed = 0; seed < trials; seed++)
        {
            var rngAlto = CriarRandom(seed);
            var rngBaixo = CriarRandom(seed);

            var ctx = Percepcao(true, adversariosProximos: 1);

            var tecAlto = Tecnicos(drible: 90);
            var tecBaixo = Tecnicos(drible: 20);

            var resAlto = InvokeResolver(engine, TipoAcao.Conduzir, ctx, tecAlto, fis, men, rngAlto, false);
            var resBaixo = InvokeResolver(engine, TipoAcao.Conduzir, ctx, tecBaixo, fis, men, rngBaixo, false);

            if (GetResultadoTipo(resAlto) == "Sucesso") sucessoAlto++;
            if (GetResultadoTipo(resBaixo) == "Sucesso") sucessoBaixo++;
        }

        Assert.True(sucessoAlto > sucessoBaixo,
            $"Drible alto({sucessoAlto}) > Drible baixo({sucessoBaixo})");
    }

    [Fact]
    public void Desarmar_ForcaAlta_MaisSucessoQueBaixa()
    {
        var engine = CriarEngine();
        var tec = Tecnicos();
        var menAltos = Mentais(agressividade: 90, posicionamento: 90);
        var menBaixos = Mentais(agressividade: 10, posicionamento: 10);

        const int trials = 300;
        int sucessoAlto = 0, sucessoBaixo = 0;

        for (int seed = 0; seed < trials; seed++)
        {
            var rngAlto = CriarRandom(seed);
            var rngBaixo = CriarRandom(seed);
            var ctx = Percepcao(false, adversariosProximos: 1);

            var fisAlto = Fisicos(forca: 90);
            var fisBaixo = Fisicos(forca: 10);

            var resAlto = InvokeResolver(engine, TipoAcao.Desarmar, ctx, tec, fisAlto, menAltos, rngAlto, false);
            var resBaixo = InvokeResolver(engine, TipoAcao.Desarmar, ctx, tec, fisBaixo, menBaixos, rngBaixo, false);

            if (GetResultadoTipo(resAlto) == "Sucesso") sucessoAlto++;
            if (GetResultadoTipo(resBaixo) == "Sucesso") sucessoBaixo++;
        }

        Assert.True(sucessoAlto > sucessoBaixo,
            $"Forca/Agr alta({sucessoAlto}) > baixa({sucessoBaixo})");
    }

    [Fact]
    public void Cruzar_CruzamentoAlto_MaisSucessoQueBaixo()
    {
        var engine = CriarEngine();
        var fis = Fisicos();
        var men = Mentais();

        const int trials = 300;
        int sucessoAlto = 0, sucessoBaixo = 0;

        for (int seed = 0; seed < trials; seed++)
        {
            var rngAlto = CriarRandom(seed);
            var rngBaixo = CriarRandom(seed);
            var ctx = Percepcao(true, adversariosProximos: 1, distanciaBola: 20.0);

            var tecAlto = Tecnicos(cruzamento: 90);
            var tecBaixo = Tecnicos(cruzamento: 10);

            var resAlto = InvokeResolver(engine, TipoAcao.Cruzar, ctx, tecAlto, fis, men, rngAlto, false);
            var resBaixo = InvokeResolver(engine, TipoAcao.Cruzar, ctx, tecBaixo, fis, men, rngBaixo, false);

            if (GetResultadoTipo(resAlto) == "Sucesso") sucessoAlto++;
            if (GetResultadoTipo(resBaixo) == "Sucesso") sucessoBaixo++;
        }

        Assert.True(sucessoAlto > sucessoBaixo,
            $"Cruzamento alto({sucessoAlto}) > baixo({sucessoBaixo})");
    }

    [Fact]
    public void Cortar_CabeceioAlto_MaisSucessoQueBaixo()
    {
        var engine = CriarEngine();
        var fis = Fisicos(forca: 50);
        var men = Mentais();

        const int trials = 300;
        int sucessoAlto = 0, sucessoBaixo = 0;

        for (int seed = 0; seed < trials; seed++)
        {
            var rngAlto = CriarRandom(seed);
            var rngBaixo = CriarRandom(seed);
            var ctx = Percepcao(false);

            var tecAlto = Tecnicos(cabeceio: 90);
            var tecBaixo = Tecnicos(cabeceio: 10);

            var resAlto = InvokeResolver(engine, TipoAcao.Cortar, ctx, tecAlto, fis, men, rngAlto, false);
            var resBaixo = InvokeResolver(engine, TipoAcao.Cortar, ctx, tecBaixo, fis, men, rngBaixo, false);

            if (GetResultadoTipo(resAlto) == "Sucesso") sucessoAlto++;
            if (GetResultadoTipo(resBaixo) == "Sucesso") sucessoBaixo++;
        }

        Assert.True(sucessoAlto > sucessoBaixo,
            $"Cabeceio alto({sucessoAlto}) > baixo({sucessoBaixo})");
    }

    [Fact]
    public void DefenderFinalizacao_AgilidadeAlta_MaisSucessoQueBaixa()
    {
        var engine = CriarEngine();
        var tec = Tecnicos();
        var menAltos = Mentais(decisao: 90);
        var menBaixos = Mentais(decisao: 10);

        const int trials = 300;
        int sucessoAlto = 0, sucessoBaixo = 0;

        for (int seed = 0; seed < trials; seed++)
        {
            var rngAlto = CriarRandom(seed);
            var rngBaixo = CriarRandom(seed);
            var ctx = Percepcao(false);

            var fisAlto = Fisicos(agilidade: 90);
            var fisBaixo = Fisicos(agilidade: 10);

            var resAlto = InvokeResolver(engine, TipoAcao.DefenderFinalizacao, ctx, tec, fisAlto, menAltos, rngAlto, false);
            var resBaixo = InvokeResolver(engine, TipoAcao.DefenderFinalizacao, ctx, tec, fisBaixo, menBaixos, rngBaixo, false);

            if (GetResultadoTipo(resAlto) == "Sucesso") sucessoAlto++;
            if (GetResultadoTipo(resBaixo) == "Sucesso") sucessoBaixo++;
        }

        Assert.True(sucessoAlto > sucessoBaixo,
            $"Agilidade/Dec alta({sucessoAlto}) > baixa({sucessoBaixo})");
    }

    [Fact]
    public void Probabilidade_Base_SempreEntreZeroEUm()
    {
        var engine = CriarEngine();
        var fis = Fisicos();
        var men = Mentais();

        foreach (TipoAcao acao in Enum.GetValues<TipoAcao>())
        {
            for (int seed = 0; seed < 20; seed++)
            {
                var rng = CriarRandom(seed);
                var tec = Tecnicos(
                    passe: seed * 5 + 1,
                    finalizacao: seed * 5 + 1,
                    drible: seed * 5 + 1,
                    cruzamento: seed * 5 + 1,
                    chuteDeLonge: seed * 5 + 1,
                    cabeceio: seed * 5 + 1);
                var ctx = Percepcao(true, distanciaBola: seed * 5, distanciaGolAdversario: seed * 5,
                    adversariosProximos: seed % 5);

                var res = InvokeResolver(engine, acao, ctx, tec, fis, men, rng, false);
                double prob = GetProbBase(res);

                Assert.True(prob >= 0.0 && prob <= 1.0,
                    $"Probabilidade {prob} fora de [0,1] para {acao} com seed {seed}");
            }
        }
    }

    [Fact]
    public void ModoDebug_IncluiMetadados()
    {
        var engine = CriarEngine();
        var ctx = Percepcao(true, distanciaBola: 15.0, adversariosProximos: 2);
        var tec = Tecnicos(passe: 75);
        var fis = Fisicos();
        var men = Mentais();
        var rng = CriarRandom(42);

        var res = InvokeResolver(engine, TipoAcao.Passe, ctx, tec, fis, men, rng, true);
        var metadata = GetMetadata(res);

        Assert.NotNull(metadata);
        Assert.True(metadata!.ContainsKey("probabilidade_base"));
        Assert.True(metadata.ContainsKey("rolagem_random"));
        Assert.True(metadata.ContainsKey("resultado_probabilidade"));
        Assert.True(metadata.ContainsKey("fatores_contexto"));
    }

    [Fact]
    public void ModoDebugFalse_MetadadosNulo()
    {
        var engine = CriarEngine();
        var ctx = Percepcao(true);
        var tec = Tecnicos();
        var fis = Fisicos();
        var men = Mentais();
        var rng = CriarRandom(42);

        var res = InvokeResolver(engine, TipoAcao.Passe, ctx, tec, fis, men, rng, false);
        var metadata = GetMetadata(res);

        Assert.Null(metadata);
    }

    [Fact]
    public void AcoesAutomaticas_SempreSucesso()
    {
        var engine = CriarEngine();
        var tec = Tecnicos(1, 1, 1, 1, 1, 1);
        var fis = Fisicos(1, 1, 1, 1);
        var men = Mentais(1, 1, 1, 1);

        var acoesAuto = new[]
        {
            TipoAcao.OcuparEspaco, TipoAcao.Marcar, TipoAcao.Recuar,
            TipoAcao.CobrirLinhaPasse, TipoAcao.MoverBola, TipoAcao.Virar,
            TipoAcao.SairGol, TipoAcao.ReporBola
        };

        foreach (var acao in acoesAuto)
        {
            for (int seed = 0; seed < 10; seed++)
            {
                var rng = CriarRandom(seed);
                var ctx = Percepcao(true);
                var res = InvokeResolver(engine, acao, ctx, tec, fis, men, rng, false);

                Assert.Equal("Sucesso", GetResultadoTipo(res));
                Assert.Equal(1.0, GetProbBase(res));
            }
        }
    }

    [Fact]
    public void Finalizar_PodeSerSucessoParcial()
    {
        var engine = CriarEngine();
        var tec = Tecnicos(finalizacao: 99, chuteDeLonge: 5);
        var fis = Fisicos();
        var men = Mentais();

        bool viuParcial = false;
        for (int seed = 0; seed < 100; seed++)
        {
            var rng = CriarRandom(seed);
            var ctx = Percepcao(true, distanciaGolAdversario: 5.0, adversariosProximos: 0, posY: 34.0);
            var res = InvokeResolver(engine, TipoAcao.Finalizar, ctx, tec, fis, men, rng, false);

            if (GetResultadoTipo(res) == "SucessoParcial")
            {
                viuParcial = true;
                break;
            }
        }

        Assert.True(viuParcial,
            "Finalizar com alta Finalizacao e baixo ChuteDeLonge deveria produzir SucessoParcial");
    }

    [Fact]
    public void BaterEscanteio_UsaLogicaCruzar()
    {
        var engine = CriarEngine();
        var tecAlto = Tecnicos(cruzamento: 90);
        var tecBaixo = Tecnicos(cruzamento: 10);
        var fis = Fisicos();
        var men = Mentais();
        var ctx = Percepcao(true, distanciaBola: 30.0, adversariosProximos: 1);

        const int trials = 200;
        int sucessoAlto = 0, sucessoBaixo = 0;

        for (int seed = 0; seed < trials; seed++)
        {
            var rngAlto = CriarRandom(seed);
            var rngBaixo = CriarRandom(seed);

            var resAlto = InvokeResolver(engine, TipoAcao.BaterEscanteio, ctx, tecAlto, fis, men, rngAlto, false);
            var resBaixo = InvokeResolver(engine, TipoAcao.BaterEscanteio, ctx, tecBaixo, fis, men, rngBaixo, false);

            if (GetResultadoTipo(resAlto) == "Sucesso") sucessoAlto++;
            if (GetResultadoTipo(resBaixo) == "Sucesso") sucessoBaixo++;
        }

        Assert.True(sucessoAlto > sucessoBaixo,
            $"Escanteio cruzamento alto({sucessoAlto}) > baixo({sucessoBaixo})");
    }

    [Fact]
    public void BaterFalta_UsaLogicaPasse()
    {
        var engine = CriarEngine();
        var tecAlto = Tecnicos(passe: 90);
        var tecBaixo = Tecnicos(passe: 10);
        var fis = Fisicos();
        var men = Mentais();
        var ctx = Percepcao(true, distanciaBola: 25.0, adversariosProximos: 2);

        const int trials = 200;
        int sucessoAlto = 0, sucessoBaixo = 0;

        for (int seed = 0; seed < trials; seed++)
        {
            var rngAlto = CriarRandom(seed);
            var rngBaixo = CriarRandom(seed);

            var resAlto = InvokeResolver(engine, TipoAcao.BaterFalta, ctx, tecAlto, fis, men, rngAlto, false);
            var resBaixo = InvokeResolver(engine, TipoAcao.BaterFalta, ctx, tecBaixo, fis, men, rngBaixo, false);

            if (GetResultadoTipo(resAlto) == "Sucesso") sucessoAlto++;
            if (GetResultadoTipo(resBaixo) == "Sucesso") sucessoBaixo++;
        }

        Assert.True(sucessoAlto > sucessoBaixo,
            $"Falta passe alto({sucessoAlto}) > baixo({sucessoBaixo})");
    }
}
