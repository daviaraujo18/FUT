namespace FutSimulator.MatchEngine;

internal sealed class ContextScorer : IUtilityFactor
{
    private const double DistanciaMaximaFinalizacao = 40.0;
    private const double DistanciaIdealFinalizacao = 15.0;
    private const double RaioDesarme = 5.0;
    private const double RaioCortar = 20.0;
    private const double MeioCampo = 50.0;
    private const double LarguraCampo = 68.0;

    public double Calcular(ScoringContext contexto, TipoAcao acao)
    {
        var p = contexto.Perception;
        return acao switch
        {
            TipoAcao.Passe => CalcularPasse(p),
            TipoAcao.Finalizar => CalcularFinalizar(p),
            TipoAcao.Conduzir => CalcularConduzir(p),
            TipoAcao.Cruzar => CalcularCruzar(p),
            TipoAcao.BaterEscanteio => 0.0,
            TipoAcao.BaterFalta => 0.0,
            TipoAcao.Virar => 0.3,
            TipoAcao.MoverBola => CalcularMoverBola(p),
            TipoAcao.OcuparEspaco => 0.5,
            TipoAcao.Marcar => CalcularMarcar(p),
            TipoAcao.Recuar => CalcularRecuar(p),
            TipoAcao.Desarmar => CalcularDesarmar(p),
            TipoAcao.Cortar => CalcularCortar(p),
            TipoAcao.CobrirLinhaPasse => CalcularCobrirLinhaPasse(p),
            TipoAcao.DefenderPenalti => CalcularDefenderPenalti(p),
            TipoAcao.DefenderFinalizacao => CalcularDefenderFinalizacao(p),
            TipoAcao.SairGol => CalcularSairGol(p),
            TipoAcao.ReporBola => CalcularReporBola(p),
            _ => 0.0
        };
    }

    private static double CalcularDefenderPenalti(PerceptionContext p)
    {
        return 0.0;
    }

    private static double CalcularDefenderFinalizacao(PerceptionContext p)
    {
        if (p.BolaEstaPropriaPosse)
            return 0.0;
        bool naArea = p.AtacaDireita ? p.PosX < 25.0 : p.PosX > 75.0;
        return naArea ? 0.8 : 0.3;
    }

    private static double CalcularSairGol(PerceptionContext p)
    {
        if (p.BolaEstaPropriaPosse)
            return 0.0;
        return p.DistanciaBola < 15.0 ? 0.7 : 0.2;
    }

    private static double CalcularReporBola(PerceptionContext p)
    {
        return p.BolaEstaPropriaPosse ? 0.6 : 0.0;
    }

    private static double CalcularPasse(PerceptionContext p)
    {
        if (!p.BolaEstaPropriaPosse || p.CompanheirosProximos == 0)
            return 0.0;
        double fatorCompanheiros = Math.Min(p.CompanheirosProximos / 3.0, 1.0);
        double fatorPressao = 1.0 - Math.Min(p.AdversariosProximos * 0.2, 0.8);
        return fatorCompanheiros * fatorPressao;
    }

    private static double CalcularFinalizar(PerceptionContext p)
    {
        if (!p.BolaEstaPropriaPosse)
            return 0.0;
        double dist = p.DistanciaGolAdversario;
        if (dist > DistanciaMaximaFinalizacao)
            return 0.0;
        if (dist <= DistanciaIdealFinalizacao)
            return 1.0;
        return 1.0 - (dist - DistanciaIdealFinalizacao) / (DistanciaMaximaFinalizacao - DistanciaIdealFinalizacao);
    }

    private static double CalcularConduzir(PerceptionContext p)
    {
        if (!p.BolaEstaPropriaPosse)
            return 0.0;
        double fatorEspaco = 1.0 - Math.Min(p.AdversariosProximos * 0.25, 1.0);
        return fatorEspaco;
    }

    private static double CalcularCruzar(PerceptionContext p)
    {
        if (!p.BolaEstaPropriaPosse)
            return 0.0;
        bool emLateral = p.PosY < 15.0 || p.PosY > LarguraCampo - 15.0;
        bool noCampoAtaque = p.AtacaDireita ? p.PosX > MeioCampo : p.PosX < MeioCampo;
        if (!emLateral || !noCampoAtaque)
            return 0.0;
        return 0.8;
    }

    private static double CalcularMoverBola(PerceptionContext p)
    {
        if (p.BolaEstaPropriaPosse)
            return 0.0;
        return 1.0 - Math.Min(p.DistanciaBola / 40.0, 1.0);
    }

    private static double CalcularMarcar(PerceptionContext p)
    {
        if (p.BolaEstaPropriaPosse)
            return 0.0;
        return Math.Min(p.AdversariosProximos * 0.3, 1.0);
    }

    private static double CalcularRecuar(PerceptionContext p)
    {
        bool noCampoDefesa = p.AtacaDireita ? p.PosX < MeioCampo : p.PosX > MeioCampo;
        bool sobPressao = p.AdversariosProximos >= 2;
        if (!noCampoDefesa && !sobPressao)
            return 0.1;
        return 0.5 + Math.Min(p.AdversariosProximos * 0.15, 0.5);
    }

    private static double CalcularDesarmar(PerceptionContext p)
    {
        if (p.BolaEstaPropriaPosse || p.DistanciaBola > RaioDesarme)
            return 0.0;
        return 1.0 - Math.Min(p.DistanciaBola / RaioDesarme, 1.0);
    }

    private static double CalcularCortar(PerceptionContext p)
    {
        if (p.BolaEstaPropriaPosse || p.DistanciaBola > RaioCortar)
            return 0.0;
        bool naArea = p.AtacaDireita ? p.PosX < 25.0 : p.PosX > 75.0;
        if (!naArea)
            return 0.2;
        return 1.0 - Math.Min(p.DistanciaBola / RaioCortar, 1.0);
    }

    private static double CalcularCobrirLinhaPasse(PerceptionContext p)
    {
        if (p.BolaEstaPropriaPosse)
            return 0.0;
        return 0.4 + Math.Min(p.AdversariosProximos * 0.1, 0.4);
    }
}
