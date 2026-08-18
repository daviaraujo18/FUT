using System;
using System.Collections.Generic;
using System.Linq;
using FutSimulator.Core;
using FutSimulator.MatchEngine;
using FutSimulator.Season;
using FutSimulator.World;
using Xunit;

namespace FutSimulator.Tests.MatchEngine;

/// <summary>
/// Correção pós-Sprint 9 (Bug Finder, BF9-5): <see cref="EventoDePartida.ClubeId"/>
/// identifica corretamente o clube a que o evento pertence — mandante, visitante
/// ou nenhum (eventos neutros de jogo, que não pertencem a nenhum clube).
/// A única fonte de verdade é o <c>MatchState</c> (<c>MandanteId</c>/<c>VisitanteId</c>);
/// nenhum evento pode carregar um <c>ClubeId</c> de um clube que não participa
/// da partida (bug: ids arbitrários/aleatórios publicados no log).
/// </summary>
public class ClubeIdNosEventosTests
{
    // Eventos que não pertencem a nenhum clube — ClubeId deve ser sempre null.
    // FimPenaltis NÃO está na lista: carrega o clube vencedor da disputa
    // (comportamento pré-existente e semanticamente correto).
    private static readonly HashSet<TipoEvento> TiposNeutros = new()
    {
        TipoEvento.ApitoInicial,
        TipoEvento.ApitoFinal,
        TipoEvento.InicioSegundoTempo,
        TipoEvento.Acrescimo,
        TipoEvento.BolaFora,
        TipoEvento.InicioProrrogacao,
        TipoEvento.FimProrrogacao,
        TipoEvento.InicioPenaltis
    };

    // ---------------------------------------------------------------
    // Setup — mesma fixture da T5_12IntegrationTests (fachada pública IMatchEngine).
    // ---------------------------------------------------------------

    private static (MatchSetupRequest request, Formacao formMandante, Formacao formVisitante)
        CriarSetupPartida(ulong seed = 12345UL)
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
            MatchSeed: seed,
            PartidaIndex: 0);

        return (request, formacao, formacao);
    }

    private static IReadOnlyList<EventoDePartida> ExecutarPartida(ulong seed)
    {
        var (request, formM, formV) = CriarSetupPartida(seed);
        var engine = new MatchEngineService();
        var result = engine.ExecutarPartida(request, formM, formV, new RandomEngine((int)seed), new EventBusSpy());
        return result.Eventos;
    }

    // ---------------------------------------------------------------
    // Testes
    // ---------------------------------------------------------------

    /// <summary>
    /// Nenhum evento pode carregar um ClubeId de um clube que não participa da
    /// partida — o ClubeId é sempre nulo (neutro) ou um dos dois clubes reais
    /// do <see cref="MatchSetupRequest"/> (BF9-5).
    /// </summary>
    [Fact]
    public void TodosEventos_ClubeIdPertenceAUmDosClubesDaPartidaOuEhNulo()
    {
        for (ulong seed = 1; seed <= 5; seed++)
        {
            var (request, formM, formV) = CriarSetupPartida(seed);
            var engine = new MatchEngineService();
            var result = engine.ExecutarPartida(request, formM, formV, new RandomEngine((int)seed), new EventBusSpy());

            Assert.NotEmpty(result.Eventos);
            Assert.All(result.Eventos, e =>
                Assert.True(
                    e.ClubeId is null
                    || e.ClubeId == request.MandanteId
                    || e.ClubeId == request.VisitanteId,
                    $"Evento {e.Tipo} ({e.Descricao}) carrega ClubeId estranho {e.ClubeId}."));
        }
    }

    /// <summary>
    /// Eventos neutros de jogo (apito, tempo, bola fora, prorrogação) NÃO
    /// pertencem a nenhum clube — ClubeId sempre null (BF9-5).
    /// </summary>
    [Fact]
    public void EventosNeutros_TemClubeIdNulo()
    {
        for (ulong seed = 1; seed <= 5; seed++)
        {
            var eventos = ExecutarPartida(seed);

            var neutros = eventos.Where(e => TiposNeutros.Contains(e.Tipo)).ToList();
            Assert.NotEmpty(neutros);
            Assert.All(neutros, e => Assert.Null(e.ClubeId));
        }
    }

    /// <summary>
    /// Eventos de time (passe, finalização, gol, falta, cartão, posse,
    /// substituição, impedimento, bola parada) carregam SEMPRE o ClubeId do
    /// clube a que pertencem (BF9-5) — nunca null.
    /// </summary>
    [Fact]
    public void EventosDeTime_TemClubeIdPreenchido()
    {
        for (ulong seed = 1; seed <= 5; seed++)
        {
            var (request, formM, formV) = CriarSetupPartida(seed);
            var engine = new MatchEngineService();
            var result = engine.ExecutarPartida(request, formM, formV, new RandomEngine((int)seed), new EventBusSpy());

            var deTime = result.Eventos.Where(e => !TiposNeutros.Contains(e.Tipo)).ToList();
            Assert.NotEmpty(deTime);
            Assert.All(deTime, e =>
                Assert.True(
                    e.ClubeId == request.MandanteId || e.ClubeId == request.VisitanteId,
                    $"Evento de time {e.Tipo} ({e.Descricao}) sem ClubeId válido ({e.ClubeId})."));
        }
    }

    /// <summary>
    /// A soma dos gols por ClubeId no log deve bater exatamente com o placar
    /// final da partida — se os gols fossem atribuídos ao lado errado (ex.:
    /// sempre mandante), a contagem divergiria do <see cref="MatchResult.PlacarFinal"/>.
    /// </summary>
    [Fact]
    public void Gols_ClubeIdCorrespondeAoPlacarFinal()
    {
        for (ulong seed = 1; seed <= 5; seed++)
        {
            var (request, formM, formV) = CriarSetupPartida(seed);
            var engine = new MatchEngineService();
            var result = engine.ExecutarPartida(request, formM, formV, new RandomEngine((int)seed), new EventBusSpy());

            int golsMandante = result.Eventos.Count(e => e.Tipo == TipoEvento.Gol && e.ClubeId == request.MandanteId);
            int golsVisitante = result.Eventos.Count(e => e.Tipo == TipoEvento.Gol && e.ClubeId == request.VisitanteId);

            Assert.Equal(result.PlacarFinal.Mandante, golsMandante);
            Assert.Equal(result.PlacarFinal.Visitante, golsVisitante);
        }
    }
}
