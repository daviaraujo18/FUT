using FutSimulator.Core;
using FutSimulator.Debug;
using FutSimulator.Season;
using FutSimulator.Stats;

namespace FutSimulator.App;

/// <summary>
/// Resultado completo de uma nova temporada iniciada via
/// <see cref="SeasonLoopOrquestrador.IniciarNovaTemporada"/> (Tarefa 9.11,
/// RF-01 — loop de rejogabilidade). Encapsula todo o estado da nova execução,
/// incluindo as instâncias FRESCAS de <see cref="Temporada"/>,
/// <see cref="SeasonCalendario"/>, <see cref="TorneiosParticipantes"/>,
/// <see cref="ClubeParticipante"/>s e dos acumuladores da temporada
/// (<see cref="Stats.EstatisticaAggregator"/> e <see cref="DebugInspector"/>,
/// criados novos a cada chamada — nunca reaproveitando a instância da
/// temporada anterior, CA2), além do <see cref="ResumoDeTemporada"/> já
/// composto no encerramento.
/// </summary>
/// <remarks>
/// <see cref="ClubesParticipantes"/> mapeia <see cref="ClubeParticipanteId"/>
/// (novo Guid a cada temporada) → <see cref="ClubeParticipante"/>, permitindo
/// ao consumidor traduzir os identificadores de campeões/classificações dos
/// resumos para os clubes de base do mundo. As demais instâncias são expostas
/// para consulta e para que o teste de rejogabilidade (CA3) comprove a
/// independência total de estado entre execuções (CA2).
/// </remarks>
public sealed record NovaTemporada(
    Temporada Temporada,
    SeasonCalendario Calendario,
    TorneiosParticipantes Torneios,
    IReadOnlyDictionary<ClubeParticipanteId, ClubeParticipante> ClubesParticipantes,
    IRandomEngine SeasonRandomEngine,
    IEventBus EventBus,
    EstatisticaAggregator EstatisticaAggregator,
    DebugInspector InspectorDebug,
    ResumoDeTemporada Resumo);
