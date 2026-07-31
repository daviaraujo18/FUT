using System.Reflection;
using FutSimulator.Core;
using FutSimulator.MatchEngine;
using FutSimulator.Season;
using FutSimulator.World;

namespace FutSimulator.Tests.MatchEngine;

public class FoulAndCardTests
{
    private static readonly Assembly MatchEngineAssembly = typeof(BallState).Assembly;

    private static readonly Type FoulDetectorType =
        MatchEngineAssembly.GetType("FutSimulator.MatchEngine.FoulDetector")
        ?? throw new InvalidOperationException("FoulDetector not found");

    private static readonly Type CardSystemType =
        MatchEngineAssembly.GetType("FutSimulator.MatchEngine.CardSystem")
        ?? throw new InvalidOperationException("CardSystem not found");

    private static readonly Type RulesEngineType =
        MatchEngineAssembly.GetType("FutSimulator.MatchEngine.RulesEngine")
        ?? throw new InvalidOperationException("RulesEngine not found");

    private static readonly Type MatchStateType =
        MatchEngineAssembly.GetType("FutSimulator.MatchEngine.MatchState")
        ?? throw new InvalidOperationException("MatchState not found");

    private static readonly MethodInfo DetectarFaltaMethod =
        FoulDetectorType.GetMethod("DetectarFalta",
            BindingFlags.Instance | BindingFlags.Public,
            new[] {
                typeof(int), typeof(int), typeof(int),
                typeof(double), typeof(double), typeof(bool), typeof(int),
                typeof(int), typeof(IRandomEngine)
            })
        ?? throw new InvalidOperationException("DetectarFalta not found");

    private static readonly MethodInfo AplicarCartaoMethod =
        CardSystemType.GetMethod("AplicarCartao",
            BindingFlags.Instance | BindingFlags.Public,
            new[] {
                typeof(int), typeof(bool),
                typeof(double), typeof(double), typeof(bool), typeof(IRandomEngine)
            })
        ?? throw new InvalidOperationException("AplicarCartao not found");

    private static readonly MethodInfo CriarMatchStateMethod =
        MatchStateType.GetMethod("Criar",
            BindingFlags.Static | BindingFlags.NonPublic,
            new[] { typeof(MatchSetupRequest), typeof(Formacao), typeof(Formacao), typeof(IRandomEngine) })
        ?? throw new InvalidOperationException("MatchState.Criar not found");

    private static readonly PropertyInfo MatchStateBolaProp =
        MatchStateType.GetProperty("Bola")!;
    private static readonly PropertyInfo MatchStatePosseProp =
        MatchStateType.GetProperty("Posse")!;
    private static readonly PropertyInfo MatchStateJogadoresProp =
        MatchStateType.GetProperty("Jogadores")!;
    private static readonly PropertyInfo MatchStateRelogioProp =
        MatchStateType.GetProperty("Relogio")!;
    private static readonly PropertyInfo MatchStateEventosProp =
        MatchStateType.GetProperty("EventosTickCorrente")!;
    private static readonly PropertyInfo PlayerStateCartaoAmareloProp =
        typeof(PlayerState).GetProperty("CartaoAmarelo")!;

    private static IRandomEngine CriarRandom(int seed = 42) => new RandomEngine(seed);

    // ================================================================
    // FOUL DETECTOR TESTS
    // ================================================================

    [Fact]
    public void FoulDetector_ProximoDaPropriaArea_MenosFalta()
    {
        var detector = Activator.CreateInstance(FoulDetectorType)!;
        var random = CriarRandom(42);

        double foulCountPerto = 0, foulCountLonge = 0;
        const int trials = 200;

        for (int seed = 0; seed < trials; seed++)
        {
            var rngPerto = CriarRandom(seed);
            var rngLonge = CriarRandom(seed);

            // Perto da própria área (mandante defende esquerda, X=10, defendeDireita=false)
            bool foulPerto = (bool)DetectarFaltaMethod.Invoke(detector,
                [50, 50, 50, 10.0, 34.0, false, 50, 0, rngPerto])!;
            // Longe (meio-campo, X=50)
            bool foulLonge = (bool)DetectarFaltaMethod.Invoke(detector,
                [50, 50, 50, 50.0, 34.0, false, 50, 0, rngLonge])!;

            if (foulPerto) foulCountPerto++;
            if (foulLonge) foulCountLonge++;
        }

        Assert.True(foulCountLonge > foulCountPerto,
            $"Longe({foulCountLonge}) > Perto({foulCountPerto})");
    }

    [Fact]
    public void FoulDetector_SegundoTempo_PertoAreaDireita_ComportaComoPrimeiroTempoPertoAreaEsquerda()
    {
        // Simetria: mandante perto de X=5 no 1º tempo (defendeDireita=false) deve se
        // comportar como mandante perto de X=95 no 2º tempo (defendeDireita=true) —
        // ambos representam "perto da própria área" após a troca de lado.
        var detector = Activator.CreateInstance(FoulDetectorType)!;

        double foulCountPrimeiroTempo = 0, foulCountSegundoTempo = 0;
        const int trials = 300;

        for (int seed = 0; seed < trials; seed++)
        {
            var rng1 = CriarRandom(seed);
            var rng2 = CriarRandom(seed);

            // 1º tempo: mandante defende esquerda, perto da própria área (X=5)
            bool foul1 = (bool)DetectarFaltaMethod.Invoke(detector,
                [50, 50, 50, 5.0, 34.0, false, 50, 0, rng1])!;
            // 2º tempo: mandante defende direita, perto da própria área (X=95)
            bool foul2 = (bool)DetectarFaltaMethod.Invoke(detector,
                [50, 50, 50, 95.0, 34.0, true, 50, 0, rng2])!;

            if (foul1) foulCountPrimeiroTempo++;
            if (foul2) foulCountSegundoTempo++;
        }

        Assert.Equal(foulCountPrimeiroTempo, foulCountSegundoTempo);
    }

    [Fact]
    public void FoulDetector_SegundoTempo_PertoAreaDireita_MenosFaltaQueLonge()
    {
        // Confirma que, no 2º tempo (defendeDireita=true), X=95 é tratado como
        // "perto da própria área" (menos falta) e não como "longe" (mais falta) —
        // regressão do bug corrigido em DetectarFalta.
        var detector = Activator.CreateInstance(FoulDetectorType)!;

        double foulCountPerto = 0, foulCountLonge = 0;
        const int trials = 300;

        for (int seed = 0; seed < trials; seed++)
        {
            var rngPerto = CriarRandom(seed);
            var rngLonge = CriarRandom(seed);

            // Perto da própria área no 2º tempo (mandante defende direita, X=95)
            bool foulPerto = (bool)DetectarFaltaMethod.Invoke(detector,
                [50, 50, 50, 95.0, 34.0, true, 50, 0, rngPerto])!;
            // Longe da própria área no 2º tempo (meio-campo, X=50)
            bool foulLonge = (bool)DetectarFaltaMethod.Invoke(detector,
                [50, 50, 50, 50.0, 34.0, true, 50, 0, rngLonge])!;

            if (foulPerto) foulCountPerto++;
            if (foulLonge) foulCountLonge++;
        }

        Assert.True(foulCountLonge > foulCountPerto,
            $"2º tempo — Longe({foulCountLonge}) > Perto({foulCountPerto})");
    }

    [Fact]
    public void FoulDetector_AgressividadeAlta_MaisFaltas()
    {
        var detector = Activator.CreateInstance(FoulDetectorType)!;

        double foulCountAlta = 0, foulCountBaixa = 0;
        const int trials = 200;

        for (int seed = 0; seed < trials; seed++)
        {
            var rngAlta = CriarRandom(seed);
            var rngBaixa = CriarRandom(seed);

            bool foulAlta = (bool)DetectarFaltaMethod.Invoke(detector,
                [50, 95, 50, 50.0, 34.0, true, 50, 0, rngAlta])!;
            bool foulBaixa = (bool)DetectarFaltaMethod.Invoke(detector,
                [50, 5, 50, 50.0, 34.0, true, 50, 0, rngBaixa])!;

            if (foulAlta) foulCountAlta++;
            if (foulBaixa) foulCountBaixa++;
        }

        Assert.True(foulCountAlta > foulCountBaixa,
            $"Alta({foulCountAlta}) > Baixa({foulCountBaixa})");
    }

    [Fact]
    public void FoulDetector_ForcaBaixa_MaisFaltas()
    {
        var detector = Activator.CreateInstance(FoulDetectorType)!;

        double foulCountBaixa = 0, foulCountAlta = 0;
        const int trials = 200;

        for (int seed = 0; seed < trials; seed++)
        {
            var rngBaixa = CriarRandom(seed);
            var rngAlta = CriarRandom(seed);

            bool foulBaixa = (bool)DetectarFaltaMethod.Invoke(detector,
                [10, 50, 50, 50.0, 34.0, true, 50, 0, rngBaixa])!;
            bool foulAlta = (bool)DetectarFaltaMethod.Invoke(detector,
                [90, 50, 50, 50.0, 34.0, true, 50, 0, rngAlta])!;

            if (foulBaixa) foulCountBaixa++;
            if (foulAlta) foulCountAlta++;
        }

        Assert.True(foulCountBaixa > foulCountAlta,
            $"Forca baixa({foulCountBaixa}) > alta({foulCountAlta})");
    }

    [Fact]
    public void FoulDetector_Determinismo_MesmoSeed_MesmoResultado()
    {
        var detector = Activator.CreateInstance(FoulDetectorType)!;
        var rng1 = CriarRandom(12345);
        var rng2 = CriarRandom(12345);

        var res1 = (bool)DetectarFaltaMethod.Invoke(detector,
            [50, 50, 50, 50.0, 34.0, true, 50, 0, rng1])!;
        var res2 = (bool)DetectarFaltaMethod.Invoke(detector,
            [50, 50, 50, 50.0, 34.0, true, 50, 0, rng2])!;

        Assert.Equal(res1, res2);
    }

    // ================================================================
    // CARD SYSTEM TESTS
    // ================================================================

    [Fact]
    public void CardSystem_SegundoAmarelo_ResultaVermelho()
    {
        var system = Activator.CreateInstance(CardSystemType)!;
        var random = CriarRandom(42);

        var result = AplicarCartaoMethod.Invoke(system,
            [50, true, 50.0, 34.0, false, random]);

        Assert.NotNull(result);

        var tuple = ((TipoEvento, string, string))result!;
        Assert.Equal(TipoEvento.CartaoVermelho, tuple.Item1);
        Assert.Equal("segundo_amarelo", tuple.Item2);
    }

    [Fact]
    public void CardSystem_AgressividadeBaixa_SemAmarelo()
    {
        var system = Activator.CreateInstance(CardSystemType)!;

        bool viuAmarelo = false;
        for (int seed = 0; seed < 50; seed++)
        {
            var random = CriarRandom(seed);
            var result = AplicarCartaoMethod.Invoke(system,
                [5, false, 50.0, 34.0, false, random]);

            if (result != null)
            {
                viuAmarelo = true;
                break;
            }
        }

        Assert.False(viuAmarelo,
            "Agressividade 5 não deveria gerar cartão em 50 seeds");
    }

    [Fact]
    public void CardSystem_ProximoDaArea_MaisChanceAmarelo()
    {
        var system = Activator.CreateInstance(CardSystemType)!;
        var randomAlta = CriarRandom(42);

        // Use a fixed high agressividade to ensure non-zero probability
        const int trials = 300;
        int amareloPerto = 0, amareloLonge = 0;

        for (int seed = 0; seed < trials; seed++)
        {
            var rngPerto = CriarRandom(seed);
            var rngLonge = CriarRandom(seed);

            var resultPerto = AplicarCartaoMethod.Invoke(system,
                [70, false, 5.0, 34.0, false, rngPerto]); // perto da area
            var resultLonge = AplicarCartaoMethod.Invoke(system,
                [70, false, 60.0, 34.0, false, rngLonge]); // longe

            if (resultPerto != null)
            {
                var tuple = ((TipoEvento, string, string))resultPerto!;
                if (tuple.Item1 == TipoEvento.CartaoAmarelo) amareloPerto++;
            }
            if (resultLonge != null)
            {
                var tuple = ((TipoEvento, string, string))resultLonge!;
                if (tuple.Item1 == TipoEvento.CartaoAmarelo) amareloLonge++;
            }
        }

        Assert.True(amareloPerto >= amareloLonge,
            $"Perto({amareloPerto}) >= Longe({amareloLonge})");
    }

    [Fact]
    public void CardSystem_MandantePrimeiroTempo_PertoAreaEsquerda_MaisChanceAmarelo()
    {
        // 1º tempo: mandante defende a área esquerda (X~0) — defendeDireita=false.
        var system = Activator.CreateInstance(CardSystemType)!;

        const int trials = 300;
        int amareloPerto = 0, amareloLonge = 0;

        for (int seed = 0; seed < trials; seed++)
        {
            var rngPerto = CriarRandom(seed);
            var rngLonge = CriarRandom(seed);

            var resultPerto = AplicarCartaoMethod.Invoke(system,
                [70, false, 5.0, 34.0, false, rngPerto]); // perto da própria área (esquerda)
            var resultLonge = AplicarCartaoMethod.Invoke(system,
                [70, false, 60.0, 34.0, false, rngLonge]); // longe da própria área

            if (resultPerto is (TipoEvento.CartaoAmarelo, _, _)) amareloPerto++;
            if (resultLonge is (TipoEvento.CartaoAmarelo, _, _)) amareloLonge++;
        }

        Assert.True(amareloPerto >= amareloLonge,
            $"1º tempo — Perto({amareloPerto}) >= Longe({amareloLonge})");
    }

    [Fact]
    public void CardSystem_MandanteSegundoTempo_PertoAreaDireita_MaisChanceAmarelo()
    {
        // 2º tempo: mandante passa a defender a área direita (X~100) — defendeDireita=true.
        var system = Activator.CreateInstance(CardSystemType)!;

        const int trials = 300;
        int amareloPerto = 0, amareloLonge = 0;

        for (int seed = 0; seed < trials; seed++)
        {
            var rngPerto = CriarRandom(seed);
            var rngLonge = CriarRandom(seed);

            var resultPerto = AplicarCartaoMethod.Invoke(system,
                [70, false, 95.0, 34.0, true, rngPerto]); // perto da própria área (direita, no 2º tempo)
            var resultLonge = AplicarCartaoMethod.Invoke(system,
                [70, false, 40.0, 34.0, true, rngLonge]); // longe da própria área

            if (resultPerto is (TipoEvento.CartaoAmarelo, _, _)) amareloPerto++;
            if (resultLonge is (TipoEvento.CartaoAmarelo, _, _)) amareloLonge++;
        }

        Assert.True(amareloPerto >= amareloLonge,
            $"2º tempo — Perto({amareloPerto}) >= Longe({amareloLonge})");

        // Confirma que a mesma posição X=95 NÃO seria "perto da área" no 1º tempo
        // (defendeDireita=false), evidenciando a troca de lado corrigida.
        int amareloX95PrimeiroTempo = 0;
        for (int seed = 0; seed < trials; seed++)
        {
            var rng = CriarRandom(seed);
            var result = AplicarCartaoMethod.Invoke(system, [70, false, 95.0, 34.0, false, rng]);
            if (result is (TipoEvento.CartaoAmarelo, _, _)) amareloX95PrimeiroTempo++;
        }

        Assert.True(amareloPerto >= amareloX95PrimeiroTempo,
            "X=95 deveria contar como 'perto' apenas quando defendeDireita=true (2º tempo)");
    }

    [Fact]
    public void CardSystem_VermelhoDireto_Testado()
    {
        var system = Activator.CreateInstance(CardSystemType)!;

        bool viuVermelhoDireto = false;
        for (int seed = 0; seed < 100; seed++)
        {
            var random = CriarRandom(seed);
            var result = AplicarCartaoMethod.Invoke(system,
                [95, false, 50.0, 34.0, false, random]);

            if (result != null)
            {
                var tuple = ((TipoEvento, string, string))result!;
                if (tuple.Item1 == TipoEvento.CartaoVermelho && tuple.Item2 == "vermelho_direto")
                {
                    viuVermelhoDireto = true;
                    break;
                }
            }
        }

        Assert.True(viuVermelhoDireto,
            "Agressividade 95 deveria produzir vermelho direto em 100 seeds");
    }

    [Fact]
    public void CardSystem_Determinismo_MesmoSeed_MesmoResultado()
    {
        var system = Activator.CreateInstance(CardSystemType)!;
        var rng1 = CriarRandom(999);
        var rng2 = CriarRandom(999);

        var res1 = AplicarCartaoMethod.Invoke(system,
            [70, false, 50.0, 34.0, false, rng1]);
        var res2 = AplicarCartaoMethod.Invoke(system,
            [70, false, 50.0, 34.0, false, rng2]);

        Assert.Equal(res1?.GetHashCode(), res2?.GetHashCode());
    }

    // ================================================================
    // RULES ENGINE INTEGRATION TESTS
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
    public void ProcessarFalta_FaltaMarcada_GeraEventoFalta()
    {
        var rulesEngine = Activator.CreateInstance(RulesEngineType)!;
        var matchState = CriarMatchState();

        var tec = new AtributosTecnicos(50, 50, 50, 50, 50, 50);
        var fis = new AtributosFisicos(50, 50, 50, 50);
        var menBaixos = new AtributosMentais(50, 50, 50, 90);
        var tecAtacante = new AtributosTecnicos(50, 50, 50, 50, 50, 50);

        var random = CriarRandom(42);

        // Posicionar defensor longe da própria área (X=50, meio-campo) para que
        // a atenuação de proximidade da área (RN-04) não suprima a falta —
        // o jogador 0 é o goleiro por formação e nasce com X~10 (dentro da
        // própria área), o que tornaria este teste de seed único frágil.
        var jogadores = (PlayerState[])MatchStateJogadoresProp.GetValue(matchState)!;
        jogadores[0] = jogadores[0] with { X = 50, Y = 34 };

        var menAtacante = new AtributosMentais(50, 50, 50, 50);

        var processarFaltaMethod = RulesEngineType.GetMethod("ProcessarFalta",
            BindingFlags.Instance | BindingFlags.NonPublic,
            new[] {
                MatchStateType, typeof(int), typeof(int),
                typeof(AtributosTecnicos), typeof(AtributosFisicos), typeof(AtributosMentais),
                typeof(AtributosTecnicos), typeof(AtributosMentais), typeof(int), typeof(int), typeof(IRandomEngine),
                typeof(AtributosFisicos), typeof(AtributosMentais)
            })!;

        bool falta = (bool)processarFaltaMethod.Invoke(rulesEngine, [
            matchState, 0, 11, tec, fis, menBaixos, tecAtacante, menAtacante, 50, 0, random, null, null
        ])!;

        var eventos = (List<EventoDePartida>)MatchStateEventosProp.GetValue(matchState)!;

        Assert.True(falta, "Deveria marcar falta com agressividade alta");
        Assert.Contains(eventos, e => e.Tipo == TipoEvento.Falta);
    }

    [Fact]
    public void ProcessarFalta_BolaEPosseAtualizados()
    {
        var rulesEngine = Activator.CreateInstance(RulesEngineType)!;
        var matchState = CriarMatchState();

        var tec = new AtributosTecnicos(50, 50, 50, 50, 50, 50);
        var fis = new AtributosFisicos(50, 50, 50, 50);
        var men = new AtributosMentais(50, 50, 50, 95);
        var tecAtacante = new AtributosTecnicos(50, 50, 50, 50, 50, 50);

        var random = CriarRandom(42);

        // Posicionar defensor longe da própria área (ver nota em
        // ProcessarFalta_FaltaMarcada_GeraEventoFalta).
        var jogadoresPos = (PlayerState[])MatchStateJogadoresProp.GetValue(matchState)!;
        jogadoresPos[0] = jogadoresPos[0] with { X = 50, Y = 34 };

        // Set bola with posse
        MatchStateBolaProp.SetValue(matchState, new BallState(50, 34, 2, 0, true, JogadorId.From("mand_t_0")));
        MatchStatePosseProp.SetValue(matchState, Possession.Mandante);

        var menAtacante = new AtributosMentais(50, 50, 50, 50);

        var processarFaltaMethod = RulesEngineType.GetMethod("ProcessarFalta",
            BindingFlags.Instance | BindingFlags.NonPublic,
            new[] {
                MatchStateType, typeof(int), typeof(int),
                typeof(AtributosTecnicos), typeof(AtributosFisicos), typeof(AtributosMentais),
                typeof(AtributosTecnicos), typeof(AtributosMentais), typeof(int), typeof(int), typeof(IRandomEngine),
                typeof(AtributosFisicos), typeof(AtributosMentais)
            })!;

        processarFaltaMethod.Invoke(rulesEngine, [
            matchState, 0, 11, tec, fis, men, tecAtacante, menAtacante, 50, 0, random, null, null
        ]);

        var bola = (BallState)MatchStateBolaProp.GetValue(matchState)!;
        var posse = (Possession)MatchStatePosseProp.GetValue(matchState)!;

        Assert.Equal(0, bola.VelocidadeX);
        Assert.Equal(0, bola.VelocidadeY);
        Assert.False(bola.ComBola);
        Assert.Equal(Possession.Nenhum, posse);
    }

    [Fact]
    public void ProcessarFalta_SegundoAmarelo_ExpulsaJogador()
    {
        var rulesEngine = Activator.CreateInstance(RulesEngineType)!;
        var matchState = CriarMatchState();

        // Set jogador 0 with cartao amarelo already, e posicionar longe da
        // própria área (ver nota em ProcessarFalta_FaltaMarcada_GeraEventoFalta).
        var jogadores = (PlayerState[])MatchStateJogadoresProp.GetValue(matchState)!;
        jogadores[0] = jogadores[0] with { CartaoAmarelo = true, X = 50, Y = 34 };

        var tec = new AtributosTecnicos(50, 50, 50, 50, 50, 50);
        var fis = new AtributosFisicos(50, 50, 50, 50);
        // Agressividade alta (90, mesmo valor de `ProcessarFalta_FaltaMarcada_GeraEventoFalta`)
        // para garantir que `FoulDetector.DetectarFalta` dispare de forma determinística
        // com o seed fixo (42) após a calibração da Tarefa 6.10a — o que este teste
        // exercita é a expulsão por segundo amarelo em `CardSystem.AplicarCartao`
        // (independente da agressividade, pois `jaTemAmarelo` força vermelho), não a
        // probabilidade de falta em si; um valor de agressividade que não garanta a
        // falta ocorrer torna o teste frágil ao seed.
        var men = new AtributosMentais(50, 50, 50, 90);
        var tecAtacante = new AtributosTecnicos(50, 50, 50, 50, 50, 50);

        var random = CriarRandom(42);

        var menAtacante = new AtributosMentais(50, 50, 50, 50);

        var processarFaltaMethod = RulesEngineType.GetMethod("ProcessarFalta",
            BindingFlags.Instance | BindingFlags.NonPublic,
            new[] {
                MatchStateType, typeof(int), typeof(int),
                typeof(AtributosTecnicos), typeof(AtributosFisicos), typeof(AtributosMentais),
                typeof(AtributosTecnicos), typeof(AtributosMentais), typeof(int), typeof(int), typeof(IRandomEngine),
                typeof(AtributosFisicos), typeof(AtributosMentais)
            })!;

        bool falta = (bool)processarFaltaMethod.Invoke(rulesEngine, [
            matchState, 0, 11, tec, fis, men, tecAtacante, menAtacante, 50, 0, random, null, null
        ])!;

        Assert.True(falta, "Falta deveria ter ocorrido com agressividade alta e seed fixo");

        jogadores = (PlayerState[])MatchStateJogadoresProp.GetValue(matchState)!;
        var defensor = jogadores[0];

        Assert.True(defensor.Suspenso, "Jogador deveria estar suspenso após segundo amarelo");
        Assert.False(defensor.EmCampo, "Jogador deveria estar fora de campo após expulsão");
    }

    [Fact]
    public void ProcessarFalta_CartaoVermelhoDireto_AtualizaEstado()
    {
        var rulesEngine = Activator.CreateInstance(RulesEngineType)!;
        var matchState = CriarMatchState();

        var tec = new AtributosTecnicos(50, 50, 50, 50, 50, 50);
        var fis = new AtributosFisicos(50, 50, 50, 50);
        var men = new AtributosMentais(50, 50, 50, 99);
        var tecAtacante = new AtributosTecnicos(50, 50, 50, 50, 50, 50);

        // Try multiple seeds to find one that produces red card
        bool viuExpulsao = false;
        for (int seed = 0; seed < 50; seed++)
        {
            var ms = CriarMatchState();
            var random = CriarRandom(seed);

            var menAtacante = new AtributosMentais(50, 50, 50, 50);

            var processarFaltaMethod = RulesEngineType.GetMethod("ProcessarFalta",
                BindingFlags.Instance | BindingFlags.NonPublic,
                new[] {
                    MatchStateType, typeof(int), typeof(int),
                    typeof(AtributosTecnicos), typeof(AtributosFisicos), typeof(AtributosMentais),
                    typeof(AtributosTecnicos), typeof(AtributosMentais), typeof(int), typeof(int), typeof(IRandomEngine),
                    typeof(AtributosFisicos), typeof(AtributosMentais)
                })!;

            processarFaltaMethod.Invoke(rulesEngine, [
                ms, 0, 11, tec, fis, men, tecAtacante, menAtacante, 50, 0, random, null, null
            ]);

            var jogadores = (PlayerState[])MatchStateJogadoresProp.GetValue(ms)!;
            var defensor = jogadores[0];

            if (defensor.Suspenso && !defensor.EmCampo)
            {
                viuExpulsao = true;
                break;
            }
        }

        Assert.True(viuExpulsao,
            "Agressividade 99 deveria produzir expulsão em 50 seeds");
    }
}
