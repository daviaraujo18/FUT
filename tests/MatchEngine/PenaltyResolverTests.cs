using System.Linq;
using System.Reflection;
using FutSimulator.Core;
using FutSimulator.MatchEngine;
using FutSimulator.Season;
using FutSimulator.World;

namespace FutSimulator.Tests.MatchEngine;

public class PenaltyResolverTests
{
    private static readonly Assembly MatchEngineAssembly = typeof(BallState).Assembly;

    private static readonly Type FoulDetectorType =
        MatchEngineAssembly.GetType("FutSimulator.MatchEngine.FoulDetector")
        ?? throw new InvalidOperationException("FoulDetector not found");

    private static readonly Type PenaltyResolverType =
        MatchEngineAssembly.GetType("FutSimulator.MatchEngine.PenaltyResolver")
        ?? throw new InvalidOperationException("PenaltyResolver not found");

    private static readonly Type ResultadoPenaltiType =
        MatchEngineAssembly.GetType("FutSimulator.MatchEngine.ResultadoPenalti")
        ?? throw new InvalidOperationException("ResultadoPenalti not found");

    private static readonly Type RulesEngineType =
        MatchEngineAssembly.GetType("FutSimulator.MatchEngine.RulesEngine")
        ?? throw new InvalidOperationException("RulesEngine not found");

    private static readonly Type MatchStateType =
        MatchEngineAssembly.GetType("FutSimulator.MatchEngine.MatchState")
        ?? throw new InvalidOperationException("MatchState not found");

    private static readonly MethodInfo EstaNaAreaMethod =
        FoulDetectorType.GetMethod("EstaNaArea",
            BindingFlags.Static | BindingFlags.Public,
            new[] { typeof(double), typeof(double), typeof(bool) })
        ?? throw new InvalidOperationException("FoulDetector.EstaNaArea not found");

    private static readonly MethodInfo ExecutarCobrancaMethod =
        PenaltyResolverType.GetMethod("ExecutarCobranca",
            BindingFlags.Instance | BindingFlags.Public,
            new[] {
                typeof(int), typeof(int),
                typeof(AtributosTecnicos), typeof(AtributosMentais),
                typeof(AtributosFisicos), typeof(AtributosMentais),
                typeof(IRandomEngine), typeof(bool)
            })
        ?? throw new InvalidOperationException("PenaltyResolver.ExecutarCobranca not found");

    private static readonly PropertyInfo ResultadoGolProp =
        ResultadoPenaltiType.GetProperty("Gol")!;
    private static readonly PropertyInfo ResultadoDescricaoProp =
        ResultadoPenaltiType.GetProperty("Descricao")!;
    private static readonly PropertyInfo ResultadoResultadoProp =
        ResultadoPenaltiType.GetProperty("Resultado")!;

    private static readonly PropertyInfo MatchStateBolaProp =
        MatchStateType.GetProperty("Bola")!;
    private static readonly PropertyInfo MatchStateJogadoresProp =
        MatchStateType.GetProperty("Jogadores")!;
    private static readonly PropertyInfo MatchStateEventosProp =
        MatchStateType.GetProperty("EventosTickCorrente")!;
    private static readonly PropertyInfo MatchStatePlacarProp =
        MatchStateType.GetProperty("Placar")!;
    private static readonly PropertyInfo MatchStateRelogioProp =
        MatchStateType.GetProperty("Relogio")!;
    private static readonly PropertyInfo MatchStatePosseProp =
        MatchStateType.GetProperty("Posse")!;

    private static readonly MethodInfo CriarMatchStateMethod =
        MatchStateType.GetMethod("Criar",
            BindingFlags.Static | BindingFlags.NonPublic,
            new[] { typeof(MatchSetupRequest), typeof(Formacao), typeof(Formacao), typeof(IRandomEngine) })
        ?? throw new InvalidOperationException("MatchState.Criar not found");

    // ================================================================
    // FoulDetector.EstaNaArea tests
    // ================================================================

    [Fact]
    public void EstaNaArea_Dentro_Mandante()
    {
        // Mandante defende a área esquerda (X~0) quando defensorDefendeDireita=false.
        bool dentro = (bool)EstaNaAreaMethod.Invoke(null, [10.0, 34.0, false])!;
        Assert.True(dentro, "X=10 Y=34 para mandante está dentro da área");
    }

    [Fact]
    public void EstaNaArea_Fora_Mandante()
    {
        bool dentro = (bool)EstaNaAreaMethod.Invoke(null, [30.0, 34.0, true])!;
        Assert.False(dentro, "X=30 Y=34 para mandante está fora da área");
    }

    [Fact]
    public void EstaNaArea_Dentro_Visitante()
    {
        // Visitante defende a área direita (X~100) quando defensorDefendeDireita=true.
        bool dentro = (bool)EstaNaAreaMethod.Invoke(null, [90.0, 34.0, true])!;
        Assert.True(dentro, "X=90 Y=34 para visitante está dentro da área");
    }

    [Fact]
    public void EstaNaArea_Fora_Visitante()
    {
        bool dentro = (bool)EstaNaAreaMethod.Invoke(null, [60.0, 34.0, false])!;
        Assert.False(dentro, "X=60 Y=34 para visitante está fora da área");
    }

    [Fact]
    public void EstaNaArea_LimiteY_Fora()
    {
        bool dentro = (bool)EstaNaAreaMethod.Invoke(null, [10.0, 55.0, false])!;
        Assert.False(dentro, "Y=55 está fora da área (Y>51)");
    }

    // ================================================================
    // PenaltyResolver.ExecutarCobranca tests
    // ================================================================

    private static object InvokeExecutarCobranca(
        object resolver,
        int indiceCobrador, int indiceGoleiro,
        AtributosTecnicos tecCob, AtributosMentais menCob,
        AtributosFisicos fisGol, AtributosMentais menGol,
        bool atacaDireita, IRandomEngine random, bool debug)
    {
        // Nota (Tarefa 6.13): o parâmetro `atacaDireita` foi removido de
        // `ExecutarCobranca` por ser inerte (código morto, achado do Bug Finder
        // Round 5 da Sprint 5) — mantido aqui apenas para não quebrar a
        // assinatura dos chamadores deste helper de teste; não é mais repassado.
        return ExecutarCobrancaMethod.Invoke(resolver,
            [indiceCobrador, indiceGoleiro, tecCob, menCob, fisGol, menGol, random, debug])!;
    }

    [Fact]
    public void Penalty_Determinismo_MesmoSeed_MesmoResultado()
    {
        var resolver = Activator.CreateInstance(PenaltyResolverType)!;
        var tecCob = new AtributosTecnicos(80, 85, 70, 60, 75, 50);
        var menCob = new AtributosMentais(70, 60, 50, 50);
        var fisGol = new AtributosFisicos(60, 70, 60, 75);
        var menGol = new AtributosMentais(65, 70, 50, 40);

        var rng1 = new RandomEngine(12345);
        var rng2 = new RandomEngine(12345);

        var res1 = InvokeExecutarCobranca(resolver, 3, 0, tecCob, menCob, fisGol, menGol, true, rng1, false);
        var res2 = InvokeExecutarCobranca(resolver, 3, 0, tecCob, menCob, fisGol, menGol, true, rng2, false);

        Assert.Equal(ResultadoGolProp.GetValue(res1), ResultadoGolProp.GetValue(res2));
    }

    [Fact]
    public void Penalty_BomCobrador_RuimGoleiro_ChanceAlta()
    {
        var resolver = Activator.CreateInstance(PenaltyResolverType)!;
        var tecCob = new AtributosTecnicos(99, 95, 70, 60, 75, 50);
        var menCob = new AtributosMentais(90, 60, 50, 50);
        var fisGol = new AtributosFisicos(60, 70, 60, 30);
        var menGol = new AtributosMentais(30, 70, 50, 40);

        int gols = 0;
        const int trials = 100;

        for (int seed = 0; seed < trials; seed++)
        {
            var rng = new RandomEngine(seed);
            var res = InvokeExecutarCobranca(resolver, 3, 0, tecCob, menCob, fisGol, menGol, true, rng, false);
            if ((bool)ResultadoGolProp.GetValue(res)!) gols++;
        }

        Assert.True(gols >= 60, $"Bom cobrador vs ruim goleiro deveria marcar muito (>={0.6 * trials}). Gols: {gols}/{trials}");
    }

    [Fact]
    public void Penalty_RuimCobrador_BomGoleiro_ChanceBaixa()
    {
        var resolver = Activator.CreateInstance(PenaltyResolverType)!;
        var tecCob = new AtributosTecnicos(1, 10, 70, 60, 75, 50);
        var menCob = new AtributosMentais(10, 60, 50, 50);
        var fisGol = new AtributosFisicos(60, 70, 60, 95);
        var menGol = new AtributosMentais(90, 70, 50, 40);

        int gols = 0;
        const int trials = 100;

        for (int seed = 0; seed < trials; seed++)
        {
            var rng = new RandomEngine(seed);
            var res = InvokeExecutarCobranca(resolver, 3, 0, tecCob, menCob, fisGol, menGol, true, rng, false);
            if ((bool)ResultadoGolProp.GetValue(res)!) gols++;
        }

        Assert.True(gols <= 35, $"Ruim cobrador vs bom goleiro dificilmente marca. Gols: {gols}/{trials}");
    }

    [Fact]
    public void Penalty_PodeResultarEmDefesaOuGolOuFora()
    {
        var resolver = Activator.CreateInstance(PenaltyResolverType)!;
        var tecCob = new AtributosTecnicos(50, 50, 50, 50, 50, 50);
        var menCob = new AtributosMentais(50, 50, 50, 50);
        var fisGol = new AtributosFisicos(50, 50, 50, 50);
        var menGol = new AtributosMentais(50, 50, 50, 50);

        bool viuGol = false, viuDefesa = false, viuFora = false;

        for (int seed = 0; seed < 50; seed++)
        {
            var rng = new RandomEngine(seed);
            var res = InvokeExecutarCobranca(resolver, 3, 0, tecCob, menCob, fisGol, menGol, true, rng, false);
            if ((bool)ResultadoGolProp.GetValue(res)!)
                viuGol = true;
            else
            {
                var resultado = ResultadoResultadoProp.GetValue(res)!;
                var tipo = resultado.GetType().GetProperty("Tipo")!.GetValue(resultado)!;
                var falha = Enum.Parse(tipo.GetType(), "Falha");
                if (tipo.Equals(falha))
                    viuDefesa = true;
                else
                    viuFora = true;
            }
        }

        Assert.True(viuGol, "Deveria ter pelo menos 1 gol em 50 seeds");
        Assert.True(viuDefesa, "Deveria ter pelo menos 1 defesa em 50 seeds");
        Assert.True(viuFora, "Deveria ter pelo menos 1 chute para fora em 50 seeds");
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

        var escMand = Escalacao.Criar(titularesMandante, reservasMandante,
            titularesMandante[0], cobradorPenalti: titularesMandante[3]).Value;
        var escVis = Escalacao.Criar(titularesVisitante, reservasVisitante,
            titularesVisitante[0], cobradorPenalti: titularesVisitante[3]).Value;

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
    public void ProcessarFalta_DentroArea_DisparaPenalti()
    {
        var rulesEngine = Activator.CreateInstance(RulesEngineType)!;

        var processarFaltaMethod = RulesEngineType.GetMethod("ProcessarFalta",
            BindingFlags.Instance | BindingFlags.NonPublic,
            new[] {
                MatchStateType, typeof(int), typeof(int),
                typeof(AtributosTecnicos), typeof(AtributosFisicos), typeof(AtributosMentais),
                typeof(AtributosTecnicos), typeof(AtributosMentais), typeof(int), typeof(int), typeof(IRandomEngine),
                typeof(AtributosFisicos), typeof(AtributosMentais)
            })!;

        var tecDef = new AtributosTecnicos(50, 50, 50, 50, 50, 50);
        var fisDef = new AtributosFisicos(50, 50, 50, 50);
        var menDef = new AtributosMentais(50, 50, 50, 95);
        var tecAtac = new AtributosTecnicos(50, 50, 50, 50, 50, 50);
        var menAtac = new AtributosMentais(50, 50, 50, 50);
        var fisGol = new AtributosFisicos(50, 50, 50, 50);
        var menGol = new AtributosMentais(50, 50, 50, 50);

        // Nota (Tarefa 6.10c): perto da própria área a falta é intencionalmente
        // menos provável (RN-04), mesmo com agressividade alta — por isso
        // iteramos alguns seeds (mesmo padrão já usado em
        // `ProcessarFalta_PenaltiGol_IncrementaPlacar` e
        // `ProcessarFalta_SegundoTempo_MandanteFaltaNaAreaDireita_DisparaPenalti`)
        // em vez de depender de um único seed fixo.
        bool viuPenalti = false;
        for (int seed = 0; seed < 30 && !viuPenalti; seed++)
        {
            var matchState = CriarMatchState();
            var jogadores = (PlayerState[])MatchStateJogadoresProp.GetValue(matchState)!;
            jogadores[0] = jogadores[0] with { X = 10, Y = 34 }; // Dentro da área mandante
            jogadores[7] = jogadores[7] with { X = 50, Y = 34 }; // atacante

            var random = new RandomEngine(seed);
            processarFaltaMethod.Invoke(rulesEngine, [
                matchState, 0, 7, tecDef, fisDef, menDef, tecAtac, menAtac, 50, 0, random, fisGol, menGol
            ]);

            var eventos = (List<EventoDePartida>)MatchStateEventosProp.GetValue(matchState)!;
            if (eventos.Any(e => e.Tipo == TipoEvento.Penalti))
                viuPenalti = true;
        }

        Assert.True(viuPenalti, "Deveria marcar falta/penalti em ao menos 1 dos 30 seeds");
    }

    [Fact]
    public void ProcessarFalta_ForaArea_FaltaNormal()
    {
        var rulesEngine = Activator.CreateInstance(RulesEngineType)!;

        var processarFaltaMethod = RulesEngineType.GetMethod("ProcessarFalta",
            BindingFlags.Instance | BindingFlags.NonPublic,
            new[] {
                MatchStateType, typeof(int), typeof(int),
                typeof(AtributosTecnicos), typeof(AtributosFisicos), typeof(AtributosMentais),
                typeof(AtributosTecnicos), typeof(AtributosMentais), typeof(int), typeof(int), typeof(IRandomEngine),
                typeof(AtributosFisicos), typeof(AtributosMentais)
            })!;

        var tecDef = new AtributosTecnicos(50, 50, 50, 50, 50, 50);
        var fisDef = new AtributosFisicos(50, 50, 50, 50);
        var menDef = new AtributosMentais(50, 50, 50, 95);
        var tecAtac = new AtributosTecnicos(50, 50, 50, 50, 50, 50);
        var menAtac = new AtributosMentais(50, 50, 50, 50);
        var fisGol = new AtributosFisicos(50, 50, 50, 50);
        var menGol = new AtributosMentais(50, 50, 50, 50);

        // Fora da área: a falta é bem mais provável que dentro (RN-04), mas o
        // mesmo padrão de iteração por seeds é usado por consistência/robustez.
        bool viuFalta = false;
        List<EventoDePartida>? eventosVistos = null;
        for (int seed = 0; seed < 30 && !viuFalta; seed++)
        {
            var matchState = CriarMatchState();
            var jogadores = (PlayerState[])MatchStateJogadoresProp.GetValue(matchState)!;
            jogadores[0] = jogadores[0] with { X = 40, Y = 34 }; // Fora da área
            jogadores[7] = jogadores[7] with { X = 50, Y = 34 };

            var random = new RandomEngine(seed);
            bool foul = (bool)processarFaltaMethod.Invoke(rulesEngine, [
                matchState, 0, 7, tecDef, fisDef, menDef, tecAtac, menAtac, 50, 0, random, fisGol, menGol
            ])!;

            if (foul)
            {
                viuFalta = true;
                eventosVistos = (List<EventoDePartida>)MatchStateEventosProp.GetValue(matchState)!;
            }
        }

        Assert.True(viuFalta, "Deveria marcar falta em ao menos 1 dos 30 seeds");

        var eventos = eventosVistos!;

        Assert.DoesNotContain(eventos, e => e.Tipo == TipoEvento.Penalti);
        Assert.Contains(eventos, e => e.Tipo == TipoEvento.Falta);
    }

    [Fact]
    public void ProcessarFalta_PenaltiGol_IncrementaPlacar()
    {
        var rulesEngine = Activator.CreateInstance(RulesEngineType)!;
        var matchState = CriarMatchState();

        var jogadores = (PlayerState[])MatchStateJogadoresProp.GetValue(matchState)!;
        jogadores[0] = jogadores[0] with { X = 10, Y = 34 };
        jogadores[7] = jogadores[7] with { X = 50, Y = 34 };

        var processarFaltaMethod = RulesEngineType.GetMethod("ProcessarFalta",
            BindingFlags.Instance | BindingFlags.NonPublic,
            new[] {
                MatchStateType, typeof(int), typeof(int),
                typeof(AtributosTecnicos), typeof(AtributosFisicos), typeof(AtributosMentais),
                typeof(AtributosTecnicos), typeof(AtributosMentais), typeof(int), typeof(int), typeof(IRandomEngine),
                typeof(AtributosFisicos), typeof(AtributosMentais)
            })!;

        // Excellent attacker, terrible goalkeeper — ensure goal
        var tecDef = new AtributosTecnicos(50, 50, 50, 50, 50, 50);
        var fisDef = new AtributosFisicos(50, 50, 50, 50);
        var menDef = new AtributosMentais(99, 50, 50, 99);
        var tecAtac = new AtributosTecnicos(99, 99, 99, 99, 99, 99);
        var menAtac = new AtributosMentais(99, 50, 50, 50);
        var fisGol = new AtributosFisicos(50, 50, 50, 1);
        var menGol = new AtributosMentais(1, 50, 50, 50);

        bool viuGol = false;
        for (int seed = 0; seed < 30; seed++)
        {
            var ms = CriarMatchState();
            var jog = (PlayerState[])MatchStateJogadoresProp.GetValue(ms)!;
            jog[0] = jog[0] with { X = 10, Y = 34 };
            jog[7] = jog[7] with { X = 50, Y = 34 };

            // Set Escalacao with cobrador as jogador 3
            // Already set in CriarSetupBasico with titularesMandante[3] as cobrador

            var random = new RandomEngine(seed);
            processarFaltaMethod.Invoke(rulesEngine, [
                ms, 0, 7, tecDef, fisDef, menDef, tecAtac, menAtac, 50, 0, random, fisGol, menGol
            ]);

            var placar = (Score)MatchStatePlacarProp.GetValue(ms)!;
            if (placar.Mandante > 0 || placar.Visitante > 0)
            {
                viuGol = true;
                break;
            }
        }

        Assert.True(viuGol, "Excelente cobrador vs goleiro ruim deveria marcar gol em 30 seeds");
    }

    [Fact]
    public void ProcessarFalta_PenaltiPerdido_SemGol()
    {
        var rulesEngine = Activator.CreateInstance(RulesEngineType)!;

        var processarFaltaMethod = RulesEngineType.GetMethod("ProcessarFalta",
            BindingFlags.Instance | BindingFlags.NonPublic,
            new[] {
                MatchStateType, typeof(int), typeof(int),
                typeof(AtributosTecnicos), typeof(AtributosFisicos), typeof(AtributosMentais),
                typeof(AtributosTecnicos), typeof(AtributosMentais), typeof(int), typeof(int), typeof(IRandomEngine),
                typeof(AtributosFisicos), typeof(AtributosMentais)
            })!;

        var tecDef = new AtributosTecnicos(50, 50, 50, 50, 50, 50);
        var fisDef = new AtributosFisicos(50, 50, 50, 50);
        var menDef = new AtributosMentais(1, 50, 50, 99);
        var tecAtac = new AtributosTecnicos(1, 1, 1, 1, 1, 1);
        var menAtac = new AtributosMentais(1, 50, 50, 50);
        var fisGol = new AtributosFisicos(50, 50, 50, 99);
        var menGol = new AtributosMentais(99, 50, 50, 50);

        // Nota (Tarefa 6.10c): a falta perto da própria área não é 100%
        // garantida em um único seed (RN-04 — atenuação por proximidade da
        // área, preservada para não regredir `T5_13GapTests` — ver
        // `iteration_6.md`). Além disso, mesmo com o pior atacante possível,
        // o goleiro excelente ainda defende/afasta a maioria das cobranças,
        // mas não 100% delas (piso mínimo de chance de gol, Tarefa 6.10c).
        // Por isso, buscamos ao menos 1 seed, entre 30, onde a falta é elevada
        // a pênalti E o pênalti não resulta em gol — mesmo padrão de robustez
        // já usado nos demais testes de integração deste arquivo.
        bool viuPenaltiSemGol = false;
        for (int seed = 0; seed < 30 && !viuPenaltiSemGol; seed++)
        {
            var ms = CriarMatchState();
            var jog = (PlayerState[])MatchStateJogadoresProp.GetValue(ms)!;
            jog[0] = jog[0] with { X = 10, Y = 34 };
            jog[7] = jog[7] with { X = 50, Y = 34 };

            var random = new RandomEngine(seed);
            processarFaltaMethod.Invoke(rulesEngine, [
                ms, 0, 7, tecDef, fisDef, menDef, tecAtac, menAtac, 50, 0, random, fisGol, menGol
            ]);

            var eventos = (List<EventoDePartida>)MatchStateEventosProp.GetValue(ms)!;
            bool temPenalti = eventos.Any(e => e.Tipo == TipoEvento.Penalti);
            bool temGol = eventos.Any(e => e.Tipo == TipoEvento.Gol);

            if (temPenalti && !temGol)
                viuPenaltiSemGol = true;
        }

        Assert.True(viuPenaltiSemGol,
            "Deveria haver ao menos 1 seed (de 30) com pênalti marcado e sem gol");
    }

    // ================================================================
    // Bug fix regression: EstaNaArea/pênalti deve considerar a troca de
    // lado no 2º tempo (mandante ataca direita no 1º tempo, esquerda no 2º
    // — logo defende esquerda no 1º tempo e direita no 2º tempo).
    // ================================================================

    private static void ForcarSegundoTempo(object matchState)
    {
        var relogioAtual = (Clock)MatchStateRelogioProp.GetValue(matchState)!;
        var novoRelogio = new Clock(
            relogioAtual.TempoTotalSegundos,
            relogioAtual.TempoDecorridoSegundos,
            relogioAtual.AcrescimosSegundos,
            primeiroTempo: false);
        MatchStateRelogioProp.SetValue(matchState, novoRelogio);
    }

    [Fact]
    public void ProcessarFalta_SegundoTempo_MandanteFaltaNaAreaDireita_DisparaPenalti()
    {
        // Nota: o FoulDetector tem uma calibração de probabilidade (fora do
        // escopo desta correção — ver disclosure da T5.5/T5.8/T5.9) que às
        // vezes não marca falta com um único seed fixo. Iteramos alguns
        // seeds — como no padrão já usado em ProcessarFalta_PenaltiGol_IncrementaPlacar
        // — apenas para obter uma falta e validar que ela é elevada a pênalti.
        var rulesEngine = Activator.CreateInstance(RulesEngineType)!;

        var processarFaltaMethod = RulesEngineType.GetMethod("ProcessarFalta",
            BindingFlags.Instance | BindingFlags.NonPublic,
            new[] {
                MatchStateType, typeof(int), typeof(int),
                typeof(AtributosTecnicos), typeof(AtributosFisicos), typeof(AtributosMentais),
                typeof(AtributosTecnicos), typeof(AtributosMentais), typeof(int), typeof(int), typeof(IRandomEngine),
                typeof(AtributosFisicos), typeof(AtributosMentais)
            })!;

        var tecDef = new AtributosTecnicos(50, 50, 50, 50, 50, 50);
        var fisDef = new AtributosFisicos(1, 50, 50, 50);
        var menDef = new AtributosMentais(50, 50, 50, 99);
        var tecAtac = new AtributosTecnicos(50, 50, 50, 50, 50, 50);
        var menAtac = new AtributosMentais(50, 50, 50, 50);
        var fisGol = new AtributosFisicos(50, 50, 50, 50);
        var menGol = new AtributosMentais(50, 50, 50, 50);

        bool viuPenalti = false;
        for (int seed = 0; seed < 30 && !viuPenalti; seed++)
        {
            var matchState = CriarMatchState();
            ForcarSegundoTempo(matchState);

            // No 2º tempo, mandante defende a área direita (X~100).
            var jogadores = (PlayerState[])MatchStateJogadoresProp.GetValue(matchState)!;
            jogadores[0] = jogadores[0] with { X = 90, Y = 34 }; // Dentro da área do mandante no 2º tempo
            jogadores[7] = jogadores[7] with { X = 50, Y = 34 }; // atacante visitante

            var random = new RandomEngine(seed);

            bool foul = (bool)processarFaltaMethod.Invoke(rulesEngine, [
                matchState, 0, 7, tecDef, fisDef, menDef, tecAtac, menAtac, 50, 0, random, fisGol, menGol
            ])!;

            if (!foul)
                continue;

            var eventos = (List<EventoDePartida>)MatchStateEventosProp.GetValue(matchState)!;
            if (eventos.Any(e => e.Tipo == TipoEvento.Penalti))
                viuPenalti = true;
        }

        Assert.True(viuPenalti,
            "No 2º tempo, falta do mandante em X=90 (sua área) deveria gerar pênalti em algum dos 30 seeds");
    }

    [Fact]
    public void ProcessarFalta_SegundoTempo_MandanteFaltaNaAreaEsquerda_NaoDisparaPenalti()
    {
        var rulesEngine = Activator.CreateInstance(RulesEngineType)!;

        var processarFaltaMethod = RulesEngineType.GetMethod("ProcessarFalta",
            BindingFlags.Instance | BindingFlags.NonPublic,
            new[] {
                MatchStateType, typeof(int), typeof(int),
                typeof(AtributosTecnicos), typeof(AtributosFisicos), typeof(AtributosMentais),
                typeof(AtributosTecnicos), typeof(AtributosMentais), typeof(int), typeof(int), typeof(IRandomEngine),
                typeof(AtributosFisicos), typeof(AtributosMentais)
            })!;

        var tecDef = new AtributosTecnicos(50, 50, 50, 50, 50, 50);
        var fisDef = new AtributosFisicos(1, 50, 50, 50);
        var menDef = new AtributosMentais(50, 50, 50, 99);
        var tecAtac = new AtributosTecnicos(50, 50, 50, 50, 50, 50);
        var menAtac = new AtributosMentais(50, 50, 50, 50);
        var fisGol = new AtributosFisicos(50, 50, 50, 50);
        var menGol = new AtributosMentais(50, 50, 50, 50);

        bool viuFalta = false;

        for (int seed = 0; seed < 30 && !viuFalta; seed++)
        {
            var matchState = CriarMatchState();
            ForcarSegundoTempo(matchState);

            // No 2º tempo, a área esquerda (X~0) já não é mais a área do mandante.
            var jogadores = (PlayerState[])MatchStateJogadoresProp.GetValue(matchState)!;
            jogadores[0] = jogadores[0] with { X = 10, Y = 34 };
            jogadores[7] = jogadores[7] with { X = 50, Y = 34 };

            var random = new RandomEngine(seed);

            bool foul = (bool)processarFaltaMethod.Invoke(rulesEngine, [
                matchState, 0, 7, tecDef, fisDef, menDef, tecAtac, menAtac, 50, 0, random, fisGol, menGol
            ])!;

            if (!foul)
                continue;

            viuFalta = true;

            var eventos = (List<EventoDePartida>)MatchStateEventosProp.GetValue(matchState)!;
            Assert.DoesNotContain(eventos, e => e.Tipo == TipoEvento.Penalti);
            Assert.Contains(eventos, e => e.Tipo == TipoEvento.Falta);
        }

        Assert.True(viuFalta,
            "No 2º tempo, falta do mandante em X=10 (não é mais sua área) deveria ao menos marcar falta em algum dos 30 seeds");
    }
}
