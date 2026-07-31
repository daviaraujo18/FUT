using FutSimulator.Core;
using FutSimulator.World;

namespace FutSimulator.MatchEngine;

internal sealed record ResultadoPenalti(
    bool Gol,
    ResultadoAcao Resultado,
    int IndiceCobrador,
    int IndiceGoleiro,
    string Descricao);

internal sealed class PenaltyResolver
{
    private const double AreaXLeft = 17.0;
    private const double AreaXRight = 83.0;
    private const double AreaYMin = 17.0;
    private const double AreaYMax = 51.0;

    public static bool DetectarArea(double posX, double posY, bool atacaDireita)
    {
        double areaXMin = atacaDireita ? AreaXRight : 0.0;
        double areaXMax = atacaDireita ? 100.0 : AreaXLeft;

        return posX >= areaXMin && posX <= areaXMax
            && posY >= AreaYMin && posY <= AreaYMax;
    }

    public ResultadoPenalti ExecutarCobranca(
        int indiceCobrador,
        int indiceGoleiro,
        AtributosTecnicos tecCobrador,
        AtributosMentais menCobrador,
        AtributosFisicos fisGoleiro,
        AtributosMentais menGoleiro,
        bool atacaDireita,
        IRandomEngine random,
        bool modoDebug = false)
    {
        double goalChance = CalcularChanceGol(tecCobrador, menCobrador, fisGoleiro, menGoleiro);

        double roll = random.NextDouble();
        ResultadoTipo tipo;

        string descricao;
        bool gol;

        if (roll < goalChance)
        {
            gol = true;
            tipo = ResultadoTipo.Sucesso;
            descricao = "Goooool! Pênalti convertido!";
        }
        else
        {
            gol = false;
            double saveProb = (fisGoleiro.Agilidade / 99.0) * 0.5
                            + (menGoleiro.Decisao / 99.0) * 0.3;

            double normalized = (roll - goalChance) / (1.0 - goalChance);

            if (normalized < saveProb)
            {
                tipo = ResultadoTipo.Falha;
                descricao = "Pênalti defendido pelo goleiro!";
            }
            else
            {
                tipo = ResultadoTipo.SucessoParcial;
                descricao = "Pênalti para fora!";
            }
        }

        Dictionary<string, object>? metadata = null;
        if (modoDebug)
        {
            metadata = new Dictionary<string, object>
            {
                ["tipo"] = gol ? "gol" : tipo == ResultadoTipo.Falha ? "defendido" : "fora",
                ["chance_gol"] = Math.Round(goalChance, 4),
                ["rolagem"] = Math.Round(roll, 4),
                ["cobrador_indice"] = indiceCobrador,
                ["goleiro_indice"] = indiceGoleiro
            };
        }

        var resultado = new ResultadoAcao(tipo, goalChance, roll, metadata);

        return new ResultadoPenalti(gol, resultado, indiceCobrador, indiceGoleiro, descricao);
    }

    private static double CalcularChanceGol(
        AtributosTecnicos tec, AtributosMentais men,
        AtributosFisicos fisGol, AtributosMentais menGol)
    {
        double ataque = (tec.Finalizacao / 99.0) * 0.6
                      + (men.Decisao / 99.0) * 0.4;

        double defesa = (fisGol.Agilidade / 99.0) * 0.6
                      + (menGol.Decisao / 99.0) * 0.4;

        double baseProb = ataque * (1.0 - defesa * 0.55);

        return Math.Clamp(baseProb, 0.05, 0.88);
    }
}
