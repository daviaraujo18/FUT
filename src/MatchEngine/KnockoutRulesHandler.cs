using System;
using System.Collections.Generic;
using FutSimulator.Core;
using FutSimulator.World;

namespace FutSimulator.MatchEngine;

/// <summary>
/// Fornece os atributos de um jogador pelo seu índice no <see cref="MatchState.Jogadores"/>.
/// Permite que a disputa de pênaltis resolva cada cobrança com atributos reais sem
/// que o handler dependa de fonte específica de dados.
/// </summary>
internal delegate (AtributosTecnicos Tecnicos, AtributosFisicos Fisicos, AtributosMentais Mentais)
    AtributosJogadorProvider(int indiceJogador);

/// <summary>Placar da disputa de pênaltis, mantido separado do placar da partida.</summary>
internal sealed record PlacarPenaltis(int Mandante, int Visitante);

/// <summary>
/// Orquestra a disputa de pênaltis após o fim do tempo regulamentar/prorrogação.
/// Reutiliza <see cref="PenaltyResolver.ExecutarCobranca"/> (Tarefa 5.8) para cada
/// cobrança, mantém o placar da disputa separado do <see cref="Score"/> da partida
/// e publica os eventos <see cref="TipoEvento.InicioPenaltis"/>, <see cref="TipoEvento.Penalti"/>,
/// <see cref="TipoEvento.Gol"/> (metadados "penalti_disputa") e <see cref="TipoEvento.FimPenaltis"/>.
/// </summary>
internal sealed class KnockoutRulesHandler
{
    private const int RodadasRegulamentares = 5;

    private readonly PenaltyResolver _penaltyResolver;

    public KnockoutRulesHandler()
        : this(new PenaltyResolver())
    {
    }

    public KnockoutRulesHandler(PenaltyResolver penaltyResolver)
    {
        _penaltyResolver = penaltyResolver ?? throw new ArgumentNullException(nameof(penaltyResolver));
    }

    /// <summary>
    /// Executa a disputa de pênaltis completa (5 rodadas + morte súbita).
    /// Não altera <see cref="MatchState.Placar"/> — o placar da disputa é separado.
    /// </summary>
    /// <param name="state">Estado mutável da partida.</param>
    /// <param name="random">Gerador central de aleatoriedade (RN-29).</param>
    /// <param name="eventBus">Barramento de eventos.</param>
    /// <param name="todosEventos">Acumulador de eventos para o <see cref="MatchResult"/>.</param>
    /// <param name="atributosProvider">
    /// Fornecedor de atributos por índice. Se <c>null</c>, usa atributos neutros (50).
    /// </param>
    /// <param name="modoDebug">
    /// Quando <c>true</c>, os eventos da disputa carregam metadados (T5.12).
    /// Quando <c>false</c>, <see cref="EventoDePartida.Metadata"/> é <c>null</c>.
    /// </param>
    internal PlacarPenaltis ExecutarDisputaPenaltis(
        MatchState state,
        IRandomEngine random,
        IEventBus eventBus,
        List<EventoDePartida> todosEventos,
        AtributosJogadorProvider? atributosProvider = null,
        bool modoDebug = false)
    {
        if (state is null) throw new ArgumentNullException(nameof(state));
        if (random is null) throw new ArgumentNullException(nameof(random));
        if (eventBus is null) throw new ArgumentNullException(nameof(eventBus));
        if (todosEventos is null) throw new ArgumentNullException(nameof(todosEventos));

        atributosProvider ??= AtributosNeutros;

        long timestamp = state.Relogio.TempoRealSegundos * 1000L;

        PublicarEvento(state, eventBus, todosEventos, new EventoDePartida(
            timestampTick: timestamp,
            tipo: TipoEvento.InicioPenaltis,
            autorId: null,
            alvoId: null,
            clubeId: null,
            matchId: state.MatchId,
            posX: 50,
            posY: 34,
            descricao: "Início da disputa de pênaltis!",
            metadata: null));

        var cobradoresMandante = ObterCobradores(state, isMandante: true);
        var cobradoresVisitante = ObterCobradores(state, isMandante: false);

        int placarMandante = 0;
        int placarVisitante = 0;
        int proximoCobradorM = 0;
        int proximoCobradorV = 0;

        // 5 rodadas regulamentares — mandante cobra primeiro, alternando
        for (int rodada = 1; rodada <= RodadasRegulamentares; rodada++)
        {
            bool golM = ExecutarCobranca(
                state, random, eventBus, todosEventos,
                cobradoresMandante[proximoCobradorM++ % cobradoresMandante.Count],
                isMandante: true, rodada, atributosProvider, modoDebug);

            if (golM) placarMandante++;

            bool golV = ExecutarCobranca(
                state, random, eventBus, todosEventos,
                cobradoresVisitante[proximoCobradorV++ % cobradoresVisitante.Count],
                isMandante: false, rodada, atributosProvider, modoDebug);

            if (golV) placarVisitante++;
        }

        // Morte súbita — enquanto empatado, cada time cobra uma vez por rodada extra
        int rodadaAtual = RodadasRegulamentares + 1;
        while (placarMandante == placarVisitante)
        {
            bool golM = ExecutarCobranca(
                state, random, eventBus, todosEventos,
                cobradoresMandante[proximoCobradorM++ % cobradoresMandante.Count],
                isMandante: true, rodadaAtual, atributosProvider, modoDebug);

            if (golM) placarMandante++;

            bool golV = ExecutarCobranca(
                state, random, eventBus, todosEventos,
                cobradoresVisitante[proximoCobradorV++ % cobradoresVisitante.Count],
                isMandante: false, rodadaAtual, atributosProvider, modoDebug);

            if (golV) placarVisitante++;

            rodadaAtual++;
        }

        var placar = new PlacarPenaltis(placarMandante, placarVisitante);

        var vencedorId = placarMandante > placarVisitante
            ? state.MandanteId
            : state.VisitanteId;

        PublicarEvento(state, eventBus, todosEventos, new EventoDePartida(
            timestampTick: timestamp,
            tipo: TipoEvento.FimPenaltis,
            autorId: null,
            alvoId: null,
            clubeId: vencedorId,
            matchId: state.MatchId,
            posX: 50,
            posY: 34,
            descricao: $"Fim da disputa de pênaltis! {placarMandante}x{placarVisitante}.",
            metadata: modoDebug ? new Dictionary<string, object>
            {
                ["vencedorId"] = vencedorId.ToString(),
                ["placarPenaltis"] = $"{placarMandante}x{placarVisitante}"
            } : null));

        return placar;
    }

    // ---------------------------------------------------------------
    // Cobrança individual
    // ---------------------------------------------------------------

    private bool ExecutarCobranca(
        MatchState state,
        IRandomEngine random,
        IEventBus eventBus,
        List<EventoDePartida> todosEventos,
        int indiceCobrador,
        bool isMandante,
        int rodada,
        AtributosJogadorProvider atributosProvider,
        bool modoDebug)
    {
        var (tecCobrador, _, menCobrador) = atributosProvider(indiceCobrador);

        int indiceGoleiro = isMandante ? 11 : 0;
        var (_, fisGoleiro, menGoleiro) = atributosProvider(indiceGoleiro);

        var resultado = _penaltyResolver.ExecutarCobranca(
            indiceCobrador,
            indiceGoleiro,
            tecCobrador,
            menCobrador,
            fisGoleiro,
            menGoleiro,
            random);

        long timestamp = state.Relogio.TempoRealSegundos * 1000L;

        var cobrador = state.Jogadores[indiceCobrador];
        var goleiro = state.Jogadores[indiceGoleiro];

        state.EventosTickCorrente.Add(new EventoDePartida(
            timestampTick: timestamp,
            tipo: TipoEvento.Penalti,
            autorId: cobrador.Id,
            alvoId: goleiro.Id,
            clubeId: isMandante ? state.MandanteId : state.VisitanteId,
            matchId: state.MatchId,
            posX: 50,
            posY: 34,
            descricao: resultado.Descricao,
            metadata: modoDebug ? new Dictionary<string, object>
            {
                ["cobrador"] = cobrador.Id.ToString(),
                ["goleiro"] = goleiro.Id.ToString(),
                ["resultado"] = resultado.Gol
                    ? "gol"
                    : resultado.Resultado.Tipo == ResultadoTipo.Falha ? "defendido" : "fora",
                ["rodada"] = rodada
            } : null));

        if (resultado.Gol)
        {
            // Correção pós-Sprint 9 (Bug Finder, BF9-9): o metadata
            // ["tipo"]="penalti_disputa" é SEMPRE anexado ao gol da disputa
            // (mesmo fora do modo debug) — é o que permite ao EstatisticaAggregator
            // e aos recordes de temporada excluírem esses gols da artilharia/
            // gols pró (padrão de futebol: disputa de pênaltis não conta como gol
            // de partida). O cobrador continua sendo metadata de debug (RF-28).
            var metadataGol = new Dictionary<string, object>
            {
                ["tipo"] = "penalti_disputa"
            };
            if (modoDebug)
            {
                metadataGol["cobrador"] = cobrador.Id.ToString();
            }

            state.EventosTickCorrente.Add(new EventoDePartida(
                timestampTick: timestamp,
                tipo: TipoEvento.Gol,
                autorId: cobrador.Id,
                alvoId: null,
                clubeId: isMandante ? state.MandanteId : state.VisitanteId,
                matchId: state.MatchId,
                posX: 50,
                posY: 34,
                descricao: $"Gol na disputa de pênaltis! {cobrador.Id} converte.",
                metadata: metadataGol));
        }

        Publicar(state, eventBus, todosEventos);

        return resultado.Gol;
    }

    // ---------------------------------------------------------------
    // Cobradores e utilidades
    // ---------------------------------------------------------------

    /// <summary>
    /// Lista os índices de jogadores aptos a cobrar pênaltis: em campo,
    /// não suspensos, excluindo o goleiro (índice 0 para mandante, 11 para
    /// visitante). A ordem segue a escalação (ordem de índice).
    /// </summary>
    private static List<int> ObterCobradores(MatchState state, bool isMandante)
    {
        var lista = new List<int>();

        int inicio = isMandante ? 0 : 11;
        int fim = isMandante ? 10 : 21;
        int indiceGoleiro = isMandante ? 0 : 11;

        for (int i = inicio; i <= fim; i++)
        {
            if (i == indiceGoleiro)
                continue;

            if (state.Jogadores[i].EmCampo && !state.Jogadores[i].Suspenso)
                lista.Add(i);
        }

        return lista;
    }

    private static (AtributosTecnicos, AtributosFisicos, AtributosMentais) AtributosNeutros(int _)
        => (new AtributosTecnicos(50, 50, 50, 50, 50, 50),
            new AtributosFisicos(50, 50, 50, 50),
            new AtributosMentais(50, 50, 50, 50));

    private static void Publicar(
        MatchState state,
        IEventBus eventBus,
        List<EventoDePartida> todosEventos)
    {
        foreach (var evento in state.EventosTickCorrente)
        {
            eventBus.Publish(evento);
            todosEventos.Add(evento);
        }

        state.EventosTickCorrente.Clear();
    }

    private static void PublicarEvento(
        MatchState state,
        IEventBus eventBus,
        List<EventoDePartida> todosEventos,
        EventoDePartida evento)
    {
        state.EventosTickCorrente.Add(evento);
        Publicar(state, eventBus, todosEventos);
    }
}
