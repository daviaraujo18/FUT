using FutSimulator.Season;
using FutSimulator.World;

namespace FutSimulator.MatchEngine;

internal readonly record struct ScoringContext(
    PerceptionContext Perception,
    AtributosTecnicos Tecnicos,
    AtributosFisicos Fisicos,
    AtributosMentais Mentais,
    FuncaoTatica Funcao,
    TeamIdentity TeamIdentity
);
