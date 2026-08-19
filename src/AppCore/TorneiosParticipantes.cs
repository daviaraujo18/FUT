using FutSimulator.Season;
using FutSimulator.World;

namespace FutSimulator.App;

/// <summary>
/// Agrupa, para os três torneios da temporada (Brasileirão, Copa do Brasil,
/// Libertadores), a <see cref="CompetitionConfig"/> de origem (RN-20 — nunca
/// hardcoded) e o pool de <see cref="ClubeParticipante"/> que participa de
/// cada um — insumo de <see cref="SeasonLoopOrquestrador.GerarCalendario"/>
/// (Tarefa 8.4).
/// </summary>
public sealed record TorneiosParticipantes(
    CompetitionConfig ConfigBrasileirao,
    IReadOnlyList<ClubeParticipante> ClubesBrasileirao,
    CompetitionConfig ConfigCopaDoBrasil,
    IReadOnlyList<ClubeParticipante> ClubesCopaDoBrasil,
    CompetitionConfig ConfigLibertadores,
    IReadOnlyList<ClubeParticipante> ClubesLibertadores);
