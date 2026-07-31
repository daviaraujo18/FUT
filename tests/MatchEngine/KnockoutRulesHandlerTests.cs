using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using FutSimulator.Core;
using FutSimulator.MatchEngine;
using FutSimulator.Season;
using FutSimulator.World;
using Xunit;

namespace FutSimulator.Tests.MatchEngine;

/// <summary>
/// Testes para o <c>KnockoutRulesHandler</c> (classe internal), que orquestra a
/// disputa de pênaltis (5 rodadas + morte súbita) reutilizando o
/// <c>PenaltyResolver</c>. Usa reflexão para acessar tipos internos (padrão do projeto).
/// </summary>
public class KnockoutRulesHandlerTests
{
    private static readonly Assembly MatchEngineAssembly = typeof(BallState).Assembly;

    private static readonly Type HandlerType =
        MatchEngineAssembly.GetType("FutSimulator.MatchEngine.KnockoutRulesHandler")
        ?? throw new InvalidOperationException("KnockoutRulesHandler não encontrado.");

    private static readonly Type PlacarPenaltisType =
        MatchEngineAssembly.GetType("FutSimulator.MatchEngine.PlacarPenaltis")
        ?? throw new InvalidOperationException("PlacarPenaltis não encontrado.");

    private static readonly Type AtributosProviderType =
        MatchEngineAssembly.GetType("FutSimulator.MatchEngine.AtributosJogadorProvider")
        ?? throw new InvalidOperationException("AtributosJogadorProvider não encontrado.");

    private static readonly Type MatchStateType =
        MatchEngineAssembly.GetType("FutSimulator.MatchEngine.MatchState")
        ?? throw new InvalidOperationException("MatchState não encontrado.");

    private static readonly MethodInfo ExecutarDisputaMethod = HandlerType.GetMethod(
        "ExecutarDisputaPenaltis",
        BindingFlags.Instance | BindingFlags.NonPublic,
        new[]
        {
            MatchStateType,
            typeof(IRandomEngine),
            typeof(IEventBus),
            typeof(List<EventoDePartida>),
            AtributosProviderType,
            typeof(bool)
        })
        ?? throw new InvalidOperationException("ExecutarDisputaPenaltis não encontrado.");

    private static readonly MethodInfo CriarMatchStateMethod = MatchStateType.GetMethod(
        "Criar",
        BindingFlags.Static | BindingFlags.NonPublic,
        new[] { typeof(MatchSetupRequest), typeof(Formacao), typeof(Formacao), typeof(IRandomEngine) })
        ?? throw new InvalidOperationException("MatchState.Criar não encontrado.");

    private static readonly PropertyInfo PlacarMandanteProp =
        PlacarPenaltisType.GetProperty("Mandante")!;
    private static readonly PropertyInfo PlacarVisitanteProp =
        PlacarPenaltisType.GetProperty("Visitante")!;

    private static readonly PropertyInfo MatchStatePlacarProp =
        MatchStateType.GetProperty("Placar")!;

    // ---------------------------------------------------------------
    // Setup
    // ---------------------------------------------------------------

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

    /// <summary>
    /// Invoca KnockoutRulesHandler.ExecutarDisputaPenaltis e retorna o placar
    /// da disputa mais o log de eventos acumulado.
    /// </summary>
    private static (int mandante, int visitante, List<EventoDePartida> eventos)
        ExecutarDisputa(object state, IRandomEngine random, IEventBus eventBus, Delegate? provider = null, bool modoDebug = false)
    {
        var todosEventos = new List<EventoDePartida>();

        var resultado = ExecutarDisputaMethod.Invoke(
            Activator.CreateInstance(HandlerType)!,
            [state, random, eventBus, todosEventos, provider, modoDebug])!;

        return (
            (int)PlacarMandanteProp.GetValue(resultado)!,
            (int)PlacarVisitanteProp.GetValue(resultado)!,
            todosEventos);
    }

    // ---------------------------------------------------------------
    // Testes
    // ---------------------------------------------------------------

    [Fact]
    public void ExecutarDisputa_MesmoSeed_MesmoResultado()
    {
        var (m1, v1, e1) = ExecutarDisputa(CriarMatchState(), new RandomEngine(777), new EventBusSpy());
        var (m2, v2, e2) = ExecutarDisputa(CriarMatchState(), new RandomEngine(777), new EventBusSpy());

        Assert.Equal(m1, m2);
        Assert.Equal(v1, v2);
        Assert.Equal(e1.Count, e2.Count);
    }

    [Fact]
    public void ExecutarDisputa_SempreDecideVencedor()
    {
        for (int seed = 1; seed <= 10; seed++)
        {
            var (m, v, _) = ExecutarDisputa(CriarMatchState(), new RandomEngine(seed), new EventBusSpy());
            Assert.NotEqual(m, v);
        }
    }

    [Fact]
    public void ExecutarDisputa_Eventos_Corretos()
    {
        var (m, v, eventos) = ExecutarDisputa(CriarMatchState(), new RandomEngine(42), new EventBusSpy(), modoDebug: true);

        // Ordem: InicioPenaltis primeiro, FimPenaltis por último
        Assert.Equal(TipoEvento.InicioPenaltis, eventos[0].Tipo);
        Assert.Equal(TipoEvento.FimPenaltis, eventos[^1].Tipo);

        Assert.Contains(eventos, e => e.Tipo == TipoEvento.InicioPenaltis);
        Assert.Contains(eventos, e => e.Tipo == TipoEvento.FimPenaltis);

        // 5 rodadas regulamentares + morte súbita: número par, >= 10 cobranças
        var penaltis = eventos.Where(e => e.Tipo == TipoEvento.Penalti).ToList();
        Assert.True(penaltis.Count >= 10, $"Esperava >= 10 cobranças, obteve {penaltis.Count}.");
        Assert.Equal(0, penaltis.Count % 2);

        // Gols da disputa são marcados com metadados "penalti_disputa"
        var gols = eventos.Where(e => e.Tipo == TipoEvento.Gol).ToList();
        Assert.All(gols, g => Assert.Equal("penalti_disputa", g.Metadata!["tipo"]));
        Assert.Equal(m + v, gols.Count);

        // FimPenaltis carrega vencedor e placar "NxM"
        var fim = eventos.Single(e => e.Tipo == TipoEvento.FimPenaltis);
        Assert.Equal($"{m}x{v}", fim.Metadata!["placarPenaltis"]);
        Assert.False(string.IsNullOrEmpty((string)fim.Metadata!["vencedorId"]));
    }

    [Fact]
    public void ExecutarDisputa_NaoAlteraPlacarDaPartida()
    {
        var state = CriarMatchState();
        var placarAntes = (Score)MatchStatePlacarProp.GetValue(state)!;

        ExecutarDisputa(state, new RandomEngine(42), new EventBusSpy());

        var placarDepois = (Score)MatchStatePlacarProp.GetValue(state)!;
        Assert.Equal(placarAntes.Mandante, placarDepois.Mandante);
        Assert.Equal(placarAntes.Visitante, placarDepois.Visitante);
    }

    [Fact]
    public void ExecutarDisputa_EventBus_RecebeMesmosEventos()
    {
        var state = CriarMatchState();
        var bus = new EventBusSpy();

        var (_, _, eventos) = ExecutarDisputa(state, new RandomEngine(42), bus);

        var doBus = bus.PublishedEvents.Cast<EventoDePartida>().ToList();
        Assert.Equal(eventos.Count, doBus.Count);

        for (int i = 0; i < eventos.Count; i++)
            Assert.Equal(eventos[i], doBus[i]);
    }

    // ---------------------------------------------------------------
    // Provider personalizado
    // ---------------------------------------------------------------

    /// <summary>
    /// Provider que torna o time mandante fortíssimo (99) e o visitante
    /// fraquíssimo (1), com goleiros fracos — usado para provar que o handler
    /// usa os atributos fornecidos e que a ordem de cobrança é respeitada.
    /// </summary>
    private static (AtributosTecnicos, AtributosFisicos, AtributosMentais) AtributosForcados(int indice)
    {
        bool goleiro = indice is 0 or 11;
        bool mandante = indice < 11;

        if (goleiro || !mandante)
        {
            return (new AtributosTecnicos(1, 1, 1, 1, 1, 1),
                new AtributosFisicos(1, 1, 1, 1),
                new AtributosMentais(1, 1, 1, 1));
        }

        return (new AtributosTecnicos(99, 99, 99, 99, 99, 99),
            new AtributosFisicos(99, 99, 99, 99),
            new AtributosMentais(99, 99, 99, 99));
    }

    [Fact]
    public void ExecutarDisputa_ProviderDesbalanceado_MandanteVence()
    {
        var provider = Delegate.CreateDelegate(AtributosProviderType,
            typeof(KnockoutRulesHandlerTests).GetMethod(
                nameof(AtributosForcados),
                BindingFlags.Static | BindingFlags.NonPublic)!)!;

        for (int seed = 1; seed <= 5; seed++)
        {
            var (m, v, eventos) =
                ExecutarDisputa(CriarMatchState(), new RandomEngine(seed), new EventBusSpy(), provider);

            Assert.True(m > v, $"Mandante ({m}) deveria vencer ({v}). Seed {seed}.");
            Assert.True(m >= 3, $"Mandante deveria marcar pelo menos 3 ({m}). Seed {seed}.");

            // Cobranças foram geradas a partir dos jogadores reais (IDs da escalação)
            Assert.All(eventos.Where(e => e.Tipo == TipoEvento.Penalti), e => Assert.NotNull(e.AutorId));
        }
    }
}
