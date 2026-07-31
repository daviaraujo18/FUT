namespace FutSimulator.MatchEngine;

/// <summary>
/// Candidato de ação avaliado pela Utility AI (T5.1).
/// Público porque é exposto em <see cref="MatchResult.DecisoesCompletas"/>
/// apenas em modo debug (T5.12, RF-28).
/// </summary>
public readonly record struct AcaoCandidata(TipoAcao Acao, double Score);
