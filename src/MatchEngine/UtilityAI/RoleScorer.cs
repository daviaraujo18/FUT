namespace FutSimulator.MatchEngine;

internal sealed class RoleScorer : IUtilityFactor
{
    private readonly FuncaoTaticaModulator _funcaoMod = new();
    private readonly TeamIdentityModulator _teamMod = new();

    public double Calcular(ScoringContext contexto, TipoAcao acao)
    {
        double funcaoPeso = _funcaoMod.Calcular(contexto.Funcao, acao);
        double teamMod = _teamMod.Calcular(contexto.TeamIdentity, acao);
        return funcaoPeso * teamMod;
    }
}
