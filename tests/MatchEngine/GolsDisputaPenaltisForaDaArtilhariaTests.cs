using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using FutSimulator.Core;
using FutSimulator.MatchEngine;
using FutSimulator.Season;
using FutSimulator.Stats;
using FutSimulator.World;
using Xunit;

namespace FutSimulator.Tests.MatchEngine;

/// <summary>
/// Correção pós-Sprint 9 (Bug Finder, BF9-9): gols marcados em disputa de
/// pênaltis (<c>Metadata["tipo"] == "penalti_disputa"</c>, anexado SEMPRE pelo
/// <c>KnockoutRulesHandler</c> mesmo fora do modo debug) não contam para a
/// artilharia, gols pró e gols contra — padrão de futebol em que a disputa é
/// separada do placar da partida. É deliberadamente distinto de um pênalti em
/// jogo normal (<c>Metadata["tipo"] == "penalti"</c>), que conta normalmente.
/// </summary>
public class GolsDisputaPenaltisForaDaArtilhariaTests
{
    // ---------------------------------------------------------------
    // Parte 1 — KnockoutRulesHandler (tipo internal, acesso via reflexão
    // — mesmo padrão de KnockoutRulesHandlerTests): o metadata do gol da
    // disputa carrega ["tipo"]="penalti_disputa" SEMPRE, e ["cobrador"] só
    // em modo debug (RF-28).
    // ---------------------------------------------------------------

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

    private static object CriarMatchState()
    {
        var formacao = Formacao.Criar("4-4-2").Value;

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
        return CriarMatchStateMethod.Invoke(null, [request, formacao, formacao, random])!;
    }

    private static (int mandante, int visitante, List<EventoDePartida> eventos)
        ExecutarDisputa(IRandomEngine random, IEventBus eventBus, bool modoDebug)
    {
        var todosEventos = new List<EventoDePartida>();
        var resultado = ExecutarDisputaMethod.Invoke(
            Activator.CreateInstance(HandlerType)!,
            [CriarMatchState(), random, eventBus, todosEventos, null, modoDebug])!;

        return (
            (int)PlacarMandanteProp.GetValue(resultado)!,
            (int)PlacarVisitanteProp.GetValue(resultado)!,
            todosEventos);
    }

    /// <summary>
    /// BF9-9: mesmo FORA do modo debug, o gol da disputa carrega o metadata
    /// ["tipo"]="penalti_disputa" (necessário para a exclusão da artilharia) —
    /// e apenas ele (nenhum outro metadata é vazado fora do debug).
    /// </summary>
    [Fact]
    public void GolDaDisputa_SemModoDebug_MetadataTipoSemprePresente()
    {
        var (m, v, eventos) = ExecutarDisputa(new RandomEngine(42), new EventBusSpy(), modoDebug: false);

        var gols = eventos.Where(e => e.Tipo == TipoEvento.Gol).ToList();
        Assert.NotEmpty(gols);
        Assert.Equal(m + v, gols.Count);

        Assert.All(gols, g =>
        {
            Assert.NotNull(g.Metadata);
            Assert.Equal("penalti_disputa", g.Metadata!["tipo"]);
            // Fora do debug, o único metadata é o "tipo" — cobrador não vaza.
            Assert.Single(g.Metadata!);
        });
    }

    /// <summary>
    /// BF9-9/RF-28: em modo debug o gol da disputa também carrega o cobrador.
    /// </summary>
    [Fact]
    public void GolDaDisputa_ModoDebug_CobradorPresente()
    {
        var (_, _, eventos) = ExecutarDisputa(new RandomEngine(42), new EventBusSpy(), modoDebug: true);

        var gols = eventos.Where(e => e.Tipo == TipoEvento.Gol).ToList();
        Assert.NotEmpty(gols);

        Assert.All(gols, g =>
        {
            Assert.NotNull(g.Metadata);
            Assert.Equal("penalti_disputa", g.Metadata!["tipo"]);
            Assert.False(string.IsNullOrEmpty((string)g.Metadata!["cobrador"]));
        });
    }

    // ---------------------------------------------------------------
    // Parte 2 — Agregação (EstatisticaAggregator): gols de disputa não
    // contam na artilharia nem em gols pró/contra. Log sintético com uma
    // partida que teve 2 gols normais (1 de cada lado) + 1 gol de disputa.
    // ---------------------------------------------------------------

    private static (ClubeParticipanteId mandanteId, ClubeParticipanteId visitanteId,
        JogadorId autorMandante, JogadorId autorVisitante, JogadorId autorDisputa)
        CriarLogComGolsNormaisEDeDisputa(out IReadOnlyList<EventoDePartida> log)
    {
        var mandanteId = ClubeParticipanteId.New();
        var visitanteId = ClubeParticipanteId.New();
        var autorMandante = JogadorId.From("gol_mandante");
        var autorVisitante = JogadorId.From("gol_visitante");
        var autorDisputa = JogadorId.From("cobrador_disputa");

        log = new List<EventoDePartida>
        {
            // Gol normal do mandante (conta para artilharia/gols pró).
            new(1000, TipoEvento.Gol, autorMandante, null, mandanteId, 90, 34, "Gol do mandante.", null, matchId: 1),
            // Gol normal do visitante (conta para artilharia/gols pró).
            new(2000, TipoEvento.Gol, autorVisitante, null, visitanteId, 10, 34, "Gol do visitante.", null, matchId: 1),
            // Cobrança da disputa (não é gol — nunca conta como finalização/gol).
            new(3000, TipoEvento.Penalti, autorDisputa, null, mandanteId, 50, 34, "Cobrança da disputa.", null, matchId: 1),
            // Gol de disputa de pênaltis (não conta — BF9-9).
            new(3100, TipoEvento.Gol, autorDisputa, null, mandanteId, 50, 34,
                "Gol na disputa de pênaltis!",
                new Dictionary<string, object> { ["tipo"] = "penalti_disputa" },
                matchId: 1),
            // Pênalti em JOGO normal (conta para artilharia — distinção BF9-9).
            new(4000, TipoEvento.Penalti, autorMandante, null, mandanteId, 50, 34, "Pênalti em jogo.", null, matchId: 1),
            new(4100, TipoEvento.Gol, autorMandante, null, mandanteId, 50, 34,
                "Gol de pênalti!",
                new Dictionary<string, object> { ["tipo"] = "penalti" },
                matchId: 1),
        };

        return (mandanteId, visitanteId, autorMandante, autorVisitante, autorDisputa);
    }

    [Fact]
    public void DerivarEstatisticasJogadores_GolsDeDisputaNaoContamNaArtilharia()
    {
        var (_, _, autorMandante, autorVisitante, autorDisputa) =
            CriarLogComGolsNormaisEDeDisputa(out var log);

        var estatisticas = EstatisticaAggregator.DerivarEstatisticasJogadores(log, 90);

        // Gol normal + gol de pênalti EM JOGO (metadata "penalti") contam.
        Assert.Equal(2, estatisticas[autorMandante].Gols);
        Assert.Equal(1, estatisticas[autorVisitante].Gols);
        // Gol de disputa ("penalti_disputa") NÃO conta — o cobrador participou
        // da partida (registrado nos minutos), mas não ganha gol na artilharia.
        Assert.Equal(0, estatisticas[autorDisputa].Gols);
    }

    [Fact]
    public void DerivarEstatisticasClubes_GolsDeDisputaNaoContamComoGolsProNemGolsContra()
    {
        var (mandanteId, visitanteId, _, _, _) =
            CriarLogComGolsNormaisEDeDisputa(out var log);

        var estatisticas = EstatisticaAggregator.DerivarEstatisticasClubes(log);

        // Mandante: 2 gols normais (um em jogo, um de pênalti em jogo) — o gol
        // de disputa é excluído dos gols pró.
        Assert.Equal(2, estatisticas[mandanteId].GolsPro);
        Assert.Equal(1, estatisticas[visitanteId].GolsPro);

        // Gols contra: apenas os gols normais geram gol contra para o outro
        // clube — o gol de disputa não penaliza ninguém.
        Assert.Equal(1, estatisticas[mandanteId].GolsContra);
        Assert.Equal(2, estatisticas[visitanteId].GolsContra);
    }

    [Fact]
    public void GolsDeDisputa_NaoInflacionamRankingDeArtilharia()
    {
        var (_, _, autorMandante, _, autorDisputa) =
            CriarLogComGolsNormaisEDeDisputa(out var log);

        // Ranking derivado da mesma agregação (SeasonRankingJogadores delega ao
        // EstatisticaAggregator — o filtro propaga automaticamente).
        var estatisticas = EstatisticaAggregator.DerivarEstatisticasJogadores(log, 90);

        Assert.True(estatisticas[autorMandante].Gols > estatisticas[autorDisputa].Gols);
        Assert.True(estatisticas[autorMandante].Gols >= 2);
    }
}
