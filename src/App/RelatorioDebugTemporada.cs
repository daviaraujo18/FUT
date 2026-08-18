using FutSimulator.Debug;
using FutSimulator.MatchEngine;

namespace FutSimulator.App;

/// <summary>
/// Entrada do relatório de debug de UMA partida da temporada (Tarefa 9.7,
/// RF-28/RF-29): o log de eventos da partida formatado via
/// <see cref="EventLogFormatter.Formatar"/> e, quando a partida rodou com
/// <c>modoDebug = true</c>, as decisões inspecionáveis da Utility AI
/// (<see cref="DebugConsultaResultado"/>) — ambas derivadas exclusivamente do
/// log de <c>EventoDePartida</c> (RN-09), segmentado por <c>MatchId</c>
/// (L15/ADR-009).
/// </summary>
/// <param name="MatchId">Identificador da partida (ADR-009).</param>
/// <param name="LogFormatado">Log de eventos da partida formatado por <see cref="EventLogFormatter"/> (RF-29).</param>
/// <param name="Decisoes">
/// Decisões inspecionáveis da Utility AI da partida, quando disponíveis
/// (<c>modoDebug = true</c>); <see cref="DebugConsultaResultado.Indisponivel"/>
/// caso contrário — nunca nulo, nunca exceção.
/// </param>
public sealed record RelatorioPartidaDebug(
    ulong MatchId,
    string LogFormatado,
    DebugConsultaResultado Decisoes);

/// <summary>
/// Primeiro consumidor real de produção de <c>DebugInspector</c>/
/// <c>EventLogFormatter</c> (módulo <c>Debug</c>, Sprint 6 — RF-28, RF-29,
/// RN-05; lição L17: nenhuma peça nova pode ficar órfã, sem chamador em
/// produção). Compõe, por partida da temporada (<c>MatchId</c>), o log
/// formatado e as decisões da Utility AI — reaproveitando 100% a API pública
/// do módulo <c>Debug</c> já existente desde a Sprint 6
/// (<see cref="DebugInspector.ModoDebugAtivo"/>,
/// <see cref="DebugInspector.ConsultarPorPartida"/>,
/// <see cref="EventLogFormatter.Formatar"/>,
/// <see cref="DebugConsultaResultado.Indisponivel"/>), sem reimplementar
/// nenhuma lógica de agregação de debug.
/// </summary>
/// <remarks>
/// Chamado de fato por <see cref="SeasonLoopOrquestrador.ExecutarTemporadaCompleta"/>
/// ao encerrar a temporada (Tarefa 9.7, critério de aceite 1) — não é apenas
/// instanciado em teste isolado do módulo <c>Debug</c>. O log de eventos é o
/// snapshot acumulado por <c>Stats.EstatisticaAggregator.EventosAcumulados</c>
/// (Tarefa 9.4); o <see cref="DebugInspector"/> é o assinado ao
/// <see cref="Core.IEventBus"/> desde o início da temporada (mesmo padrão do
/// agregador de estatísticas, Tarefa 9.4).
/// </remarks>
public static class RelatorioDebugTemporada
{
    /// <summary>
    /// Gera o relatório de debug da temporada inteira: uma entrada por
    /// <c>MatchId</c> distinto presente no log acumulado.
    /// </summary>
    /// <param name="eventosDaTemporada">
    /// Log completo de <c>EventoDePartida</c> da temporada (snapshot read-only
    /// de <c>Stats.EstatisticaAggregator.EventosAcumulados</c>, Tarefa 9.4).
    /// </param>
    /// <param name="inspectorDebug">
    /// <see cref="DebugInspector"/> da temporada (assinado ao
    /// <see cref="Core.IEventBus"/> desde o início — Tarefa 9.7, critério de
    /// aceite 2).
    /// </param>
    /// <returns>
    /// Uma entrada por partida, ordenada por <c>MatchId</c> para
    /// determinismo. Quando a temporada rodou sem <c>modoDebug = true</c>
    /// (caminho headless padrão da Sprint 8), cada entrada traz
    /// <see cref="DebugConsultaResultado.Indisponivel"/> em
    /// <see cref="RelatorioPartidaDebug.Decisoes"/> — nunca lança exceção nem
    /// falha silenciosamente (critério de aceite 4). O log formatado é sempre
    /// produzido, com ou sem debug.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// Quando <paramref name="eventosDaTemporada"/> ou
    /// <paramref name="inspectorDebug"/> são nulos.
    /// </exception>
    public static IReadOnlyList<RelatorioPartidaDebug> Gerar(
        IReadOnlyList<EventoDePartida> eventosDaTemporada,
        DebugInspector inspectorDebug)
    {
        ArgumentNullException.ThrowIfNull(eventosDaTemporada);
        ArgumentNullException.ThrowIfNull(inspectorDebug);

        // RF-28: o modoDebug é global da temporada — se nenhum evento
        // acumulado carrega metadados de decisão, nenhuma partida rodou com
        // modoDebug=true e todas as entradas reportam "indisponível"
        // explicitamente (nunca silenciosamente).
        bool modoDebugAtivo = inspectorDebug.ModoDebugAtivo;

        return eventosDaTemporada
            .GroupBy(e => e.MatchId)
            .OrderBy(g => g.Key)
            .Select(g => new RelatorioPartidaDebug(
                MatchId: g.Key,
                LogFormatado: EventLogFormatter.Formatar(g),
                Decisoes: modoDebugAtivo
                    ? inspectorDebug.ConsultarPorPartida(g.Key)
                    : DebugConsultaResultado.Indisponivel()))
            .ToList();
    }
}
