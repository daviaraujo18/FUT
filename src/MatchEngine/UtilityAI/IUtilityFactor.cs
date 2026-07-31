namespace FutSimulator.MatchEngine;

internal interface IUtilityFactor
{
    double Calcular(ScoringContext contexto, TipoAcao acao);
}
