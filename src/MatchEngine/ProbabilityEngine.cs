using FutSimulator.Core;
using FutSimulator.World;

namespace FutSimulator.MatchEngine;

internal sealed class ProbabilityEngine
{
    public ResultadoAcao Resolver(
        TipoAcao acao,
        PerceptionContext contexto,
        AtributosTecnicos tecnicos,
        AtributosFisicos fisicos,
        AtributosMentais mentais,
        IRandomEngine random,
        bool modoDebug = false)
    {
        var (tipo, probBase, roll) = acao switch
        {
            TipoAcao.Passe => ResolverPasse(contexto, tecnicos, mentais, random),
            TipoAcao.Finalizar => ResolverFinalizacao(contexto, tecnicos, fisicos, mentais, random),
            TipoAcao.Conduzir => ResolverConduzir(contexto, tecnicos, fisicos, mentais, random),
            TipoAcao.Desarmar => ResolverDesarmar(contexto, tecnicos, fisicos, mentais, random),
            TipoAcao.Cruzar => ResolverCruzar(contexto, tecnicos, random),
            TipoAcao.Cortar => ResolverCortar(tecnicos, fisicos, random),
            TipoAcao.DefenderFinalizacao => ResolverDefenderFinalizacao(fisicos, mentais, random),
            TipoAcao.DefenderPenalti => ResolverDefenderPenalti(fisicos, mentais, random),
            TipoAcao.BaterEscanteio => ResolverCruzar(contexto, tecnicos, random),
            TipoAcao.BaterFalta => ResolverPasse(contexto, tecnicos, mentais, random),
            _ => (ResultadoTipo.Sucesso, 1.0, 0.0)
        };

        Dictionary<string, object>? metadata = null;
        if (modoDebug)
        {
            metadata = new Dictionary<string, object>
            {
                ["probabilidade_base"] = Math.Round(probBase, 4),
                ["rolagem_random"] = Math.Round(roll, 4),
                ["resultado_probabilidade"] = tipo.ToString(),
                ["fatores_contexto"] = CriarFatoresContexto(contexto, acao)
            };
        }

        return new ResultadoAcao(tipo, probBase, roll, metadata);
    }

    private static (ResultadoTipo Tipo, double ProbBase, double Roll) ResolverPasse(
        PerceptionContext ctx, AtributosTecnicos tec, AtributosMentais men, IRandomEngine rng)
    {
        double baseProb = tec.Passe / 99.0;
        double distFactor = Math.Max(0.4, 1.0 - (ctx.DistanciaBola / 100.0) * 0.4);
        double pressFactor = Math.Max(0.3, 1.0 - ctx.AdversariosProximos * 0.1);
        double prob = baseProb * distFactor * pressFactor;
        prob = Math.Clamp(prob, 0.0, 1.0);

        double roll = rng.NextDouble();
        var tipo = roll < prob ? ResultadoTipo.Sucesso : ResultadoTipo.Falha;
        return (tipo, prob, roll);
    }

    private static (ResultadoTipo Tipo, double ProbBase, double Roll) ResolverFinalizacao(
        PerceptionContext ctx, AtributosTecnicos tec, AtributosFisicos fis,
        AtributosMentais men, IRandomEngine rng)
    {
        double baseOnTarget = tec.Finalizacao / 99.0;
        double distFactor = Math.Max(0.2, 1.0 - (ctx.DistanciaGolAdversario / 80.0) * 0.6);
        double angleFactor = CalcularAnguloFactor(ctx.PosY);
        double pressFactor = Math.Max(0.4, 1.0 - ctx.AdversariosProximos * 0.08);
        double probOnTarget = baseOnTarget * distFactor * angleFactor * pressFactor;
        probOnTarget = Math.Clamp(probOnTarget, 0.0, 1.0);

        double roll = rng.NextDouble();
        if (roll >= probOnTarget)
            return (ResultadoTipo.Falha, probOnTarget, roll);

        double goalChance = (tec.ChuteDeLonge / 99.0) * 0.5;
        goalChance = Math.Clamp(goalChance, 0.0, 1.0);
        double goalRoll = rng.NextDouble();

        if (goalRoll < goalChance)
            return (ResultadoTipo.Sucesso, probOnTarget, roll);

        return (ResultadoTipo.SucessoParcial, probOnTarget, roll);
    }

    private static (ResultadoTipo Tipo, double ProbBase, double Roll) ResolverConduzir(
        PerceptionContext ctx, AtributosTecnicos tec, AtributosFisicos fis,
        AtributosMentais men, IRandomEngine rng)
    {
        double baseProb = (tec.Drible / 99.0) * 0.5
                        + (fis.Agilidade / 99.0) * 0.3
                        + (men.Decisao / 99.0) * 0.2;
        double oppFactor = Math.Max(0.2, 1.0 - ctx.AdversariosProximos * 0.15);
        double prob = baseProb * oppFactor;
        prob = Math.Clamp(prob, 0.0, 1.0);

        double roll = rng.NextDouble();
        var tipo = roll < prob ? ResultadoTipo.Sucesso : ResultadoTipo.Falha;
        return (tipo, prob, roll);
    }

    private static (ResultadoTipo Tipo, double ProbBase, double Roll) ResolverDesarmar(
        PerceptionContext ctx, AtributosTecnicos tec, AtributosFisicos fis,
        AtributosMentais men, IRandomEngine rng)
    {
        double baseProb = (fis.Forca / 99.0) * 0.4
                        + (men.Agressividade / 99.0) * 0.3
                        + (men.Posicionamento / 99.0) * 0.3;
        double oppFactor = Math.Max(0.3, 1.0 - ctx.AdversariosProximos * 0.1);
        double prob = baseProb * oppFactor;
        prob = Math.Clamp(prob, 0.0, 1.0);

        double roll = rng.NextDouble();
        var tipo = roll < prob ? ResultadoTipo.Sucesso : ResultadoTipo.Falha;
        return (tipo, prob, roll);
    }

    private static (ResultadoTipo Tipo, double ProbBase, double Roll) ResolverCruzar(
        PerceptionContext ctx, AtributosTecnicos tec, IRandomEngine rng)
    {
        double baseProb = tec.Cruzamento / 99.0;
        double distFactor = Math.Max(0.3, 1.0 - (ctx.DistanciaBola / 100.0) * 0.3);
        double pressFactor = Math.Max(0.3, 1.0 - ctx.AdversariosProximos * 0.1);
        double prob = baseProb * distFactor * pressFactor;
        prob = Math.Clamp(prob, 0.0, 1.0);

        double roll = rng.NextDouble();
        var tipo = roll < prob ? ResultadoTipo.Sucesso : ResultadoTipo.Falha;
        return (tipo, prob, roll);
    }

    private static (ResultadoTipo Tipo, double ProbBase, double Roll) ResolverCortar(
        AtributosTecnicos tec, AtributosFisicos fis, IRandomEngine rng)
    {
        double prob = (tec.Cabeceio / 99.0) * 0.5 + (fis.Forca / 99.0) * 0.5;
        prob = Math.Clamp(prob, 0.0, 1.0);

        double roll = rng.NextDouble();
        var tipo = roll < prob ? ResultadoTipo.Sucesso : ResultadoTipo.Falha;
        return (tipo, prob, roll);
    }

    private static (ResultadoTipo Tipo, double ProbBase, double Roll) ResolverDefenderFinalizacao(
        AtributosFisicos fis, AtributosMentais men, IRandomEngine rng)
    {
        double prob = (fis.Agilidade / 99.0) * 0.5 + (men.Decisao / 99.0) * 0.5;
        prob = Math.Clamp(prob, 0.0, 1.0);

        double roll = rng.NextDouble();
        var tipo = roll < prob ? ResultadoTipo.Sucesso : ResultadoTipo.Falha;
        return (tipo, prob, roll);
    }

    private static (ResultadoTipo Tipo, double ProbBase, double Roll) ResolverDefenderPenalti(
        AtributosFisicos fis, AtributosMentais men, IRandomEngine rng)
    {
        double prob = (fis.Agilidade / 99.0) * 0.3 + (men.Decisao / 99.0) * 0.7;
        prob = Math.Clamp(prob, 0.0, 1.0);

        double roll = rng.NextDouble();
        var tipo = roll < prob ? ResultadoTipo.Sucesso : ResultadoTipo.Falha;
        return (tipo, prob, roll);
    }

    private static double CalcularAnguloFactor(double posY)
    {
        double distFromCenter = Math.Abs(posY - 34.0);
        double maxDist = 34.0;
        return Math.Max(0.3, 1.0 - (distFromCenter / maxDist) * 0.5);
    }

    private static Dictionary<string, object> CriarFatoresContexto(PerceptionContext ctx, TipoAcao acao)
    {
        return new Dictionary<string, object>
        {
            ["distancia"] = Math.Round(ctx.DistanciaBola, 2),
            ["adversarios_proximos"] = ctx.AdversariosProximos,
            ["companheiros_proximos"] = ctx.CompanheirosProximos,
            ["pos_x"] = Math.Round(ctx.PosX, 2),
            ["pos_y"] = Math.Round(ctx.PosY, 2),
            ["acao"] = acao.ToString()
        };
    }
}
