using FutSimulator.Core;

namespace FutSimulator.MatchEngine;

internal static class ActionTargetResolver
{
    private const double CampoXMin = 0.0;
    private const double CampoXMax = 100.0;
    private const double CampoYMin = 0.0;
    private const double CampoYMax = 68.0;
    private const double GolCentroY = 34.0;
    private const double MeioCampo = 50.0;

    public static DecisaoJogador Resolver(TipoAcao acao, ScoringContext contexto, IRandomEngine random)
    {
        var p = contexto.Perception;
        return acao switch
        {
            TipoAcao.Passe => ResolverPasse(p, random),
            TipoAcao.Conduzir => ResolverConduzir(p, random),
            TipoAcao.Finalizar => ResolverFinalizar(p, random),
            TipoAcao.Cruzar => ResolverCruzar(p, random),
            TipoAcao.BaterEscanteio => ResolverBaterEscanteio(p, random),
            TipoAcao.BaterFalta => ResolverBaterFalta(p, random),
            TipoAcao.Virar => ResolverVirar(p),
            TipoAcao.MoverBola => ResolverMoverBola(p, random),
            TipoAcao.OcuparEspaco => ResolverOcuparEspaco(p, random),
            TipoAcao.Marcar => ResolverMarcar(p, random),
            TipoAcao.Recuar => ResolverRecuar(p, random),
            TipoAcao.Desarmar => ResolverDesarmar(p, random),
            TipoAcao.Cortar => ResolverCortar(p, random),
            TipoAcao.CobrirLinhaPasse => ResolverCobrirLinhaPasse(p, random),
            TipoAcao.DefenderPenalti => ResolverDefenderPenalti(p),
            TipoAcao.DefenderFinalizacao => ResolverDefenderFinalizacao(p),
            TipoAcao.SairGol => ResolverSairGol(p, random),
            TipoAcao.ReporBola => ResolverReporBola(p, random),
            _ => new DecisaoJogador(acao, p.PosX, p.PosY, 0.5)
        };
    }

    private static double GolAdvX(PerceptionContext p) =>
        p.AtacaDireita ? CampoXMax : CampoXMin;

    private static double GolProprioX(PerceptionContext p) =>
        p.AtacaDireita ? CampoXMin : CampoXMax;

    private static DecisaoJogador ResolverPasse(PerceptionContext p, IRandomEngine random)
    {
        double golAdvX = GolAdvX(p);
        double dx = golAdvX - p.PosX;
        double dy = GolCentroY - p.PosY;
        double fracao = 0.4 + random.NextDouble() * 0.2;
        double desvioY = (random.NextDouble() - 0.5) * 20.0;
        double alvoX = p.PosX + dx * fracao;
        double alvoY = p.PosY + dy * fracao + desvioY;
        alvoX = Math.Clamp(alvoX, CampoXMin, CampoXMax);
        alvoY = Math.Clamp(alvoY, CampoYMin, CampoYMax);
        return new DecisaoJogador(TipoAcao.Passe, alvoX, alvoY, 0.7);
    }

    private static DecisaoJogador ResolverConduzir(PerceptionContext p, IRandomEngine random)
    {
        double golAdvX = GolAdvX(p);
        double desvioY = (random.NextDouble() - 0.5) * 10.0;
        double alvoY = Math.Clamp(GolCentroY + desvioY, CampoYMin, CampoYMax);
        return new DecisaoJogador(TipoAcao.Conduzir, golAdvX, alvoY, 0.8);
    }

    private static DecisaoJogador ResolverFinalizar(PerceptionContext p, IRandomEngine random)
    {
        double golAdvX = GolAdvX(p);
        double desvioY = (random.NextDouble() - 0.5) * 8.0;
        double alvoY = Math.Clamp(GolCentroY + desvioY, CampoYMin, CampoYMax);
        return new DecisaoJogador(TipoAcao.Finalizar, golAdvX, alvoY, 1.0);
    }

    private static DecisaoJogador ResolverCruzar(PerceptionContext p, IRandomEngine random)
    {
        double golAdvX = GolAdvX(p);
        double desvioY = (random.NextDouble() - 0.5) * 15.0;
        double alvoX = golAdvX - (p.AtacaDireita ? 10.0 : -10.0);
        double alvoY = Math.Clamp(GolCentroY + desvioY - 10.0, CampoYMin, CampoYMax);
        return new DecisaoJogador(TipoAcao.Cruzar, alvoX, alvoY, 0.8);
    }

    private static DecisaoJogador ResolverBaterEscanteio(PerceptionContext p, IRandomEngine random)
    {
        double golAdvX = GolAdvX(p);
        double desvioY = (random.NextDouble() - 0.5) * 20.0;
        double alvoY = Math.Clamp(GolCentroY + desvioY, CampoYMin, CampoYMax);
        return new DecisaoJogador(TipoAcao.BaterEscanteio, golAdvX, alvoY, 0.9);
    }

    private static DecisaoJogador ResolverBaterFalta(PerceptionContext p, IRandomEngine random)
    {
        double golAdvX = GolAdvX(p);
        double desvioY = (random.NextDouble() - 0.5) * 12.0;
        double alvoY = Math.Clamp(GolCentroY + desvioY, CampoYMin, CampoYMax);
        return new DecisaoJogador(TipoAcao.BaterFalta, golAdvX, alvoY, 0.9);
    }

    private static DecisaoJogador ResolverVirar(PerceptionContext p)
    {
        return new DecisaoJogador(TipoAcao.Virar, p.PosX, p.PosY, 0.0);
    }

    private static DecisaoJogador ResolverMoverBola(PerceptionContext p, IRandomEngine random)
    {
        double direcao = p.DirecaoBola;
        double distancia = Math.Min(p.DistanciaBola, 15.0);
        double alvoX = p.PosX + Math.Cos(direcao) * distancia;
        double alvoY = p.PosY + Math.Sin(direcao) * distancia;
        alvoX = Math.Clamp(alvoX, CampoXMin, CampoXMax);
        alvoY = Math.Clamp(alvoY, CampoYMin, CampoYMax);
        double intensidade = 0.6 + random.NextDouble() * 0.3;
        return new DecisaoJogador(TipoAcao.MoverBola, alvoX, alvoY, intensidade);
    }

    private static DecisaoJogador ResolverOcuparEspaco(PerceptionContext p, IRandomEngine random)
    {
        double golAdvX = GolAdvX(p);
        double fracao = 0.3 + random.NextDouble() * 0.2;
        double dx = golAdvX - p.PosX;
        double desvioY = (random.NextDouble() - 0.5) * 15.0;
        double alvoX = p.PosX + dx * fracao;
        double alvoY = p.PosY + desvioY;
        alvoX = Math.Clamp(alvoX, CampoXMin, CampoXMax);
        alvoY = Math.Clamp(alvoY, CampoYMin, CampoYMax);
        return new DecisaoJogador(TipoAcao.OcuparEspaco, alvoX, alvoY, 0.5);
    }

    private static DecisaoJogador ResolverMarcar(PerceptionContext p, IRandomEngine random)
    {
        double direcao = p.DirecaoBola;
        double distancia = Math.Min(p.DistanciaBola, 12.0);
        double alvoX = p.PosX + Math.Cos(direcao) * distancia;
        double alvoY = p.PosY + Math.Sin(direcao) * distancia;
        alvoX = Math.Clamp(alvoX, CampoXMin, CampoXMax);
        alvoY = Math.Clamp(alvoY, CampoYMin, CampoYMax);
        return new DecisaoJogador(TipoAcao.Marcar, alvoX, alvoY, 0.7);
    }

    private static DecisaoJogador ResolverRecuar(PerceptionContext p, IRandomEngine random)
    {
        double golProprioX = GolProprioX(p);
        double fracao = 0.2 + random.NextDouble() * 0.2;
        double dx = golProprioX - p.PosX;
        double desvioY = (random.NextDouble() - 0.5) * 12.0;
        double alvoX = p.PosX + dx * fracao;
        double alvoY = p.PosY + desvioY;
        alvoX = Math.Clamp(alvoX, CampoXMin, CampoXMax);
        alvoY = Math.Clamp(alvoY, CampoYMin, CampoYMax);
        return new DecisaoJogador(TipoAcao.Recuar, alvoX, alvoY, 0.6);
    }

    private static DecisaoJogador ResolverDesarmar(PerceptionContext p, IRandomEngine random)
    {
        double direcao = p.DirecaoBola;
        double distancia = Math.Min(p.DistanciaBola, 5.0);
        double alvoX = p.PosX + Math.Cos(direcao) * distancia;
        double alvoY = p.PosY + Math.Sin(direcao) * distancia;
        alvoX = Math.Clamp(alvoX, CampoXMin, CampoXMax);
        alvoY = Math.Clamp(alvoY, CampoYMin, CampoYMax);
        return new DecisaoJogador(TipoAcao.Desarmar, alvoX, alvoY, 0.9);
    }

    private static DecisaoJogador ResolverCortar(PerceptionContext p, IRandomEngine random)
    {
        double golProprioX = GolProprioX(p);
        double fracao = 0.5 + random.NextDouble() * 0.3;
        double dx = golProprioX - p.PosX;
        double desvioY = (random.NextDouble() - 0.5) * 20.0;
        double alvoX = p.PosX + dx * fracao;
        double alvoY = p.PosY + desvioY;
        alvoX = Math.Clamp(alvoX, CampoXMin, CampoXMax);
        alvoY = Math.Clamp(alvoY, CampoYMin, CampoYMax);
        return new DecisaoJogador(TipoAcao.Cortar, alvoX, alvoY, 0.8);
    }

    private static DecisaoJogador ResolverCobrirLinhaPasse(PerceptionContext p, IRandomEngine random)
    {
        double golProprioX = GolProprioX(p);
        double fracao = 0.3 + random.NextDouble() * 0.2;
        double dx = golProprioX - p.PosX;
        double desvioY = (random.NextDouble() - 0.5) * 10.0;
        double alvoX = p.PosX + dx * fracao;
        double alvoY = p.PosY + desvioY;
        alvoX = Math.Clamp(alvoX, CampoXMin, CampoXMax);
        alvoY = Math.Clamp(alvoY, CampoYMin, CampoYMax);
        return new DecisaoJogador(TipoAcao.CobrirLinhaPasse, alvoX, alvoY, 0.5);
    }

    private static DecisaoJogador ResolverDefenderPenalti(PerceptionContext p)
    {
        return new DecisaoJogador(TipoAcao.DefenderPenalti, p.PosX, GolCentroY, 1.0);
    }

    private static DecisaoJogador ResolverDefenderFinalizacao(PerceptionContext p)
    {
        return new DecisaoJogador(TipoAcao.DefenderFinalizacao, p.PosX, GolCentroY, 1.0);
    }

    private static DecisaoJogador ResolverSairGol(PerceptionContext p, IRandomEngine random)
    {
        double direcao = p.DirecaoBola;
        double distancia = Math.Min(p.DistanciaBola, 10.0);
        double alvoX = p.PosX + Math.Cos(direcao) * distancia;
        double alvoY = p.PosY + Math.Sin(direcao) * distancia;
        alvoX = Math.Clamp(alvoX, CampoXMin, CampoXMax);
        alvoY = Math.Clamp(alvoY, CampoYMin, CampoYMax);
        return new DecisaoJogador(TipoAcao.SairGol, alvoX, alvoY, 0.9);
    }

    private static DecisaoJogador ResolverReporBola(PerceptionContext p, IRandomEngine random)
    {
        double golAdvX = GolAdvX(p);
        double fracao = 0.3 + random.NextDouble() * 0.3;
        double dx = golAdvX - p.PosX;
        double desvioY = (random.NextDouble() - 0.5) * 30.0;
        double alvoX = p.PosX + dx * fracao;
        double alvoY = Math.Clamp(GolCentroY + desvioY, CampoYMin, CampoYMax);
        return new DecisaoJogador(TipoAcao.ReporBola, alvoX, alvoY, 0.7);
    }
}
