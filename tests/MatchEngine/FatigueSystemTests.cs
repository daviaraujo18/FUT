using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using FutSimulator.Core;
using FutSimulator.MatchEngine;
using FutSimulator.Season;
using Xunit;

namespace FutSimulator.Tests.MatchEngine;

/// <summary>
/// Testes para o <c>FatigueSystem</c> (classe internal — RN-13).
/// Usa reflexão para acessar a classe e o método <c>AtualizarFadiga</c>
/// (padrão do projeto, RN-06).
/// </summary>
public class FatigueSystemTests
{
    private static readonly Assembly MatchEngineAssembly = typeof(BallState).Assembly;

    private static readonly Type FatigueSystemType =
        MatchEngineAssembly.GetType("FutSimulator.MatchEngine.FatigueSystem")
        ?? throw new InvalidOperationException("FatigueSystem não encontrado.");

    private static readonly MethodInfo AtualizarFadigaMethod = FatigueSystemType.GetMethod(
        "AtualizarFadiga",
        BindingFlags.Instance | BindingFlags.Public)
        ?? throw new InvalidOperationException("AtualizarFadiga não encontrado.");

    private static readonly Type MatchStateType =
        MatchEngineAssembly.GetType("FutSimulator.MatchEngine.MatchState")
        ?? throw new InvalidOperationException("MatchState não encontrado.");

    private static readonly MethodInfo CriarMatchStateMethod = MatchStateType.GetMethod(
        "Criar",
        BindingFlags.Static | BindingFlags.NonPublic,
        new[] { typeof(MatchSetupRequest), typeof(Formacao), typeof(Formacao), typeof(IRandomEngine) })
        ?? throw new InvalidOperationException("MatchState.Criar não encontrado.");

    // ---------------------------------------------------------------
    // Helpers
    // ---------------------------------------------------------------

    private static object CriarMatchState()
    {
        var (request, formM, formV, random) = CriarSetupBasico();
        return CriarMatchStateMethod.Invoke(null, [request, formM, formV, random])!;
    }

    private static (MatchSetupRequest, Formacao, Formacao, IRandomEngine) CriarSetupBasico()
    {
        var formMandante = Formacao.Criar("4-4-2").Value;
        var formVisitante = Formacao.Criar("4-4-2").Value;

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
        return (request, formMandante, formVisitante, random);
    }

    private static object CriarFatigueSystem(IRandomEngine random)
        => Activator.CreateInstance(FatigueSystemType, random)!;

    private static void InvocarAtualizarFadiga(object system, object state, List<DecisaoJogador> decisoes)
        => AtualizarFadigaMethod.Invoke(system, [state, decisoes]);

    private static PlayerState[] LerJogadores(object state)
        => (PlayerState[])MatchStateType.GetProperty("Jogadores")!.GetValue(state)!;

    private static void DefinirJogador(object state, int indice, PlayerState jogador)
        => LerJogadores(state)[indice] = jogador;

    private static void DefinirRelogio(object state, Clock relogio)
        => MatchStateType.GetProperty("Relogio")!.SetValue(state, relogio);

    private static List<DecisaoJogador> CriarDecisoes(TipoAcao acao, double intensidade)
    {
        var decisoes = new List<DecisaoJogador>(22);
        for (int i = 0; i < 22; i++)
            decisoes.Add(new DecisaoJogador(acao, 50, 34, intensidade));
        return decisoes;
    }

    // ---------------------------------------------------------------
    // Testes: distância percorrida
    // ---------------------------------------------------------------

    [Fact]
    public void AtualizarFadiga_Corre100UnidadesEmUmTick_FadigaMaiorQueParado()
    {
        var state = CriarMatchState();
        var system = CriarFatigueSystem(new RandomEngine(7));
        var jogadores = LerJogadores(state);

        // Jogador 0 vai correr 100 unidades; jogador 1 fica parado.
        DefinirJogador(state, 0, jogadores[0] with { X = 0, Y = 34, Fadiga = 0 });
        DefinirJogador(state, 1, jogadores[1] with { X = 10, Y = 34, Fadiga = 0 });

        // Tick 1: registra posições iniciais
        InvocarAtualizarFadiga(system, state, CriarDecisoes(TipoAcao.OcuparEspaco, 1.0));

        // Tick 2: corredor percorre 100 unidades, parado não se move
        jogadores = LerJogadores(state);
        DefinirJogador(state, 0, jogadores[0] with { X = 100, Y = 34 });
        InvocarAtualizarFadiga(system, state, CriarDecisoes(TipoAcao.OcuparEspaco, 1.0));

        int fadigaCorredor = LerJogadores(state)[0].Fadiga;
        int fadigaParado = LerJogadores(state)[1].Fadiga;

        Assert.True(fadigaCorredor > fadigaParado,
            $"Corredor ({fadigaCorredor}) deveria ter mais fadiga que parado ({fadigaParado}).");
        // 100 unidades = +10 pontos de distância (diferença mínima: 10 + 0 - 2 = 8)
        Assert.True(fadigaCorredor - fadigaParado >= 8,
            $"Distância de 100u deveria somar ~10 pontos. Dif={fadigaCorredor - fadigaParado}.");
    }

    [Fact]
    public void AtualizarFadiga_PrimeiraChamada_NaoContaDistancia()
    {
        var state = CriarMatchState();
        var system = CriarFatigueSystem(new RandomEngine(3));
        var jogadores = LerJogadores(state);
        DefinirJogador(state, 0, jogadores[0] with { X = 10, Y = 34, Fadiga = 0 });
        int fadigaInicial = LerJogadores(state)[0].Fadiga;

        InvocarAtualizarFadiga(system, state, CriarDecisoes(TipoAcao.OcuparEspaco, 1.0));

        int fadiga = LerJogadores(state)[0].Fadiga;
        Assert.True(fadiga >= fadigaInicial, "Fadiga nunca deve diminuir.");
    }

    // ---------------------------------------------------------------
    // Testes: intensidade da ação
    // ---------------------------------------------------------------

    [Fact]
    public void AtualizarFadiga_Conduzir_AcumulaMaisFadigaQuePasse()
    {
        var state = CriarMatchState();
        var system = CriarFatigueSystem(new RandomEngine(11));
        var jogadores = LerJogadores(state);

        // Mesma posição (sem distância): só o tipo de ação diferencia.
        DefinirJogador(state, 0, jogadores[0] with { X = 50, Y = 34, Fadiga = 0 });
        DefinirJogador(state, 1, jogadores[1] with { X = 50, Y = 34, Fadiga = 0 });

        var decisoes = CriarDecisoes(TipoAcao.Passe, 1.0);
        decisoes[0] = new DecisaoJogador(TipoAcao.Conduzir, 60, 34, 1.0);

        InvocarAtualizarFadiga(system, state, decisoes);

        int fadigaConduzir = LerJogadores(state)[0].Fadiga;
        int fadigaPasse = LerJogadores(state)[1].Fadiga;

        // Alta (3-5) sempre supera média (1-2).
        Assert.True(fadigaConduzir > fadigaPasse,
            $"Conduzir ({fadigaConduzir}) deveria gastar mais fadiga que Passe ({fadigaPasse}).");
    }

    [Fact]
    public void AtualizarFadiga_IntensidadeAlta_CansaMaisQueIntensidadeBaixa()
    {
        var state = CriarMatchState();
        var system = CriarFatigueSystem(new RandomEngine(17));
        var jogadores = LerJogadores(state);

        DefinirJogador(state, 0, jogadores[0] with { X = 50, Y = 34, Fadiga = 0 });
        DefinirJogador(state, 1, jogadores[1] with { X = 50, Y = 34, Fadiga = 0 });

        var decisoes = CriarDecisoes(TipoAcao.Conduzir, 1.0);
        decisoes[0] = new DecisaoJogador(TipoAcao.Conduzir, 60, 34, 1.0);
        decisoes[1] = new DecisaoJogador(TipoAcao.Conduzir, 60, 34, 0.2);

        InvocarAtualizarFadiga(system, state, decisoes);

        int fadigaAlta = LerJogadores(state)[0].Fadiga;
        int fadigaBaixa = LerJogadores(state)[1].Fadiga;

        Assert.True(fadigaAlta > fadigaBaixa,
            $"Intensidade alta ({fadigaAlta}) deveria cansar mais que baixa ({fadigaBaixa}).");
    }

    // ---------------------------------------------------------------
    // Testes: monotonicidade e limite
    // ---------------------------------------------------------------

    [Fact]
    public void AtualizarFadiga_NuncaDiminui_EntreTicksConsecutivos()
    {
        var state = CriarMatchState();
        var system = CriarFatigueSystem(new RandomEngine(23));
        int[] fadigasAnteriores = LerJogadores(state).Select(j => j.Fadiga).ToArray();

        for (int tick = 0; tick < 15; tick++)
        {
            // Jogador 0 se move um pouco a cada tick; demais ficam parados
            var jogadores = LerJogadores(state);
            DefinirJogador(state, 0, jogadores[0] with { X = jogadores[0].X + 2 });

            InvocarAtualizarFadiga(system, state, CriarDecisoes(TipoAcao.OcuparEspaco, 1.0));

            var atuais = LerJogadores(state);
            for (int i = 0; i < atuais.Length; i++)
            {
                Assert.True(atuais[i].Fadiga >= fadigasAnteriores[i],
                    $"Fadiga do jogador {i} diminuiu entre ticks consecutivos.");
            }

            fadigasAnteriores = atuais.Select(j => j.Fadiga).ToArray();
        }
    }

    [Fact]
    public void AtualizarFadiga_NuncaUltrapassa100()
    {
        var state = CriarMatchState();
        var system = CriarFatigueSystem(new RandomEngine(31));
        var jogadores = LerJogadores(state);
        DefinirJogador(state, 0, jogadores[0] with { X = 50, Y = 34, Fadiga = 97 });

        for (int tick = 0; tick < 10; tick++)
        {
            var decisoes = CriarDecisoes(TipoAcao.Conduzir, 1.0);
            decisoes[0] = new DecisaoJogador(TipoAcao.Conduzir, 55, 34, 1.0);

            InvocarAtualizarFadiga(system, state, decisoes);

            int fadiga = LerJogadores(state)[0].Fadiga;
            Assert.InRange(fadiga, 0, 100);
        }

        Assert.Equal(100, LerJogadores(state)[0].Fadiga);
    }

    // ---------------------------------------------------------------
    // Testes: intervalo (zero recuperação — RN-13)
    // ---------------------------------------------------------------

    [Fact]
    public void AtualizarFadiga_AposIntervalo_NaoRecuperaNemContaEspelhamento()
    {
        var state = CriarMatchState();
        var system = CriarFatigueSystem(new RandomEngine(41));
        var jogadores = LerJogadores(state);
        DefinirJogador(state, 0, jogadores[0] with { X = 10, Y = 34, Fadiga = 20 });

        // Tick no 1º tempo: registra posição
        InvocarAtualizarFadiga(system, state, CriarDecisoes(TipoAcao.OcuparEspaco, 1.0));
        int fadigaAntesIntervalo = LerJogadores(state)[0].Fadiga;

        // Intervalo: troca de lados (mesmo efeito de RulesEngine.InverterLados)
        DefinirRelogio(state, new Clock(5400, 2700, 0, primeiroTempo: false));
        jogadores = LerJogadores(state);
        DefinirJogador(state, 0, jogadores[0] with { X = 90, Y = 34 });

        // Primeiro tick do 2º tempo
        InvocarAtualizarFadiga(system, state, CriarDecisoes(TipoAcao.OcuparEspaco, 1.0));

        int fadigaDepoisIntervalo = LerJogadores(state)[0].Fadiga;
        int incremento = fadigaDepoisIntervalo - fadigaAntesIntervalo;

        Assert.True(incremento >= 0, "Fadiga não deve recuperar após o intervalo.");
        Assert.True(incremento <= 1,
            $"Espelhamento de 80u não deveria contar como corrida. Incremento={incremento}.");
    }

    // ---------------------------------------------------------------
    // Testes: jogadores fora de campo
    // ---------------------------------------------------------------

    [Fact]
    public void AtualizarFadiga_JogadoresForaDeCampoOuSuspensos_SaoIgnorados()
    {
        var state = CriarMatchState();
        var system = CriarFatigueSystem(new RandomEngine(29));
        var jogadores = LerJogadores(state);

        DefinirJogador(state, 20, new PlayerState(jogadores[20].Id, 50, 34, 0, 0, 0, false, false));
        DefinirJogador(state, 21, new PlayerState(jogadores[21].Id, 50, 34, 0, 0, 0, true, true));

        InvocarAtualizarFadiga(system, state, CriarDecisoes(TipoAcao.Conduzir, 1.0));

        Assert.Equal(0, LerJogadores(state)[20].Fadiga);
        Assert.Equal(0, LerJogadores(state)[21].Fadiga);
    }

    // ---------------------------------------------------------------
    // Testes: determinismo (RN-30)
    // ---------------------------------------------------------------

    [Fact]
    public void AtualizarFadiga_MesmoSeed_MesmaSequenciaDeFadiga()
    {
        var seq1 = RodarSequencia(42);
        var seq2 = RodarSequencia(42);

        Assert.Equal(seq1, seq2);
    }

    [Fact]
    public void AtualizarFadiga_SeedsDiferentes_SequenciasDiferentes()
    {
        var distintas = new HashSet<string>
        {
            FormatarSequencia(RodarSequencia(100)),
            FormatarSequencia(RodarSequencia(200)),
            FormatarSequencia(RodarSequencia(300)),
            FormatarSequencia(RodarSequencia(400)),
            FormatarSequencia(RodarSequencia(500))
        };

        Assert.True(distintas.Count >= 2,
            "Seeds diferentes deveriam produzir sequências de fadiga diferentes.");
    }

    private static List<int[]> RodarSequencia(int seed)
    {
        var state = CriarMatchState();
        var system = CriarFatigueSystem(new RandomEngine(seed));
        var sequencia = new List<int[]>();

        for (int tick = 0; tick < 10; tick++)
        {
            InvocarAtualizarFadiga(system, state, CriarDecisoes(TipoAcao.Conduzir, 1.0));
            sequencia.Add(LerJogadores(state).Select(j => j.Fadiga).ToArray());
        }

        return sequencia;
    }

    private static string FormatarSequencia(List<int[]> sequencia)
        => string.Join("|", sequencia.Select(estado => string.Join(",", estado)));
}
