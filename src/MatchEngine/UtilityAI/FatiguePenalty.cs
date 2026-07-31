namespace FutSimulator.MatchEngine;

internal sealed class FatiguePenalty : IUtilityFactor
{
    public double Calcular(ScoringContext contexto, TipoAcao acao)
    {
        int fadiga = contexto.Perception.FadigaAtual;
        if (fadiga <= 0)
            return 1.0;

        double penalidade = ObterPenalidadeBase(acao) * (fadiga / 100.0);

        return 1.0 - Math.Min(penalidade, 1.0);
    }

    private static double ObterPenalidadeBase(TipoAcao acao) => acao switch
    {
        TipoAcao.Conduzir => 0.7,
        TipoAcao.Desarmar => 0.6,
        TipoAcao.Finalizar => 0.5,
        TipoAcao.Cruzar => 0.4,
        TipoAcao.Marcar => 0.4,
        TipoAcao.Passe => 0.2,
        TipoAcao.BaterEscanteio => 0.2,
        TipoAcao.BaterFalta => 0.2,
        TipoAcao.MoverBola => 0.3,
        TipoAcao.Recuar => 0.3,
        TipoAcao.Cortar => 0.3,
        TipoAcao.Virar => 0.1,
        TipoAcao.OcuparEspaco => 0.1,
        TipoAcao.CobrirLinhaPasse => 0.1,
        TipoAcao.DefenderPenalti => 0.1,
        TipoAcao.DefenderFinalizacao => 0.3,
        TipoAcao.SairGol => 0.5,
        TipoAcao.ReporBola => 0.2,
        _ => 0.3
    };
}
