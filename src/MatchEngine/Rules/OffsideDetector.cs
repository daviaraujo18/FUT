using System.Collections.Generic;

namespace FutSimulator.MatchEngine;

internal sealed class OffsideDetector
{
    public bool VerificarImpedimento(
        PlayerState[] jogadores,
        int indiceReceptor,
        double bolaX,
        bool atacaDireita,
        bool isExcecao)
    {
        return VerificarImpedimentoComDistancia(jogadores, indiceReceptor, bolaX, atacaDireita, isExcecao, out _);
    }

    /// <summary>
    /// Igual a <see cref="VerificarImpedimento"/>, mas também retorna a distância
    /// do receptor até a linha de impedimento (usada no metadata de debug — T5.12).
    /// </summary>
    public bool VerificarImpedimentoComDistancia(
        PlayerState[] jogadores,
        int indiceReceptor,
        double bolaX,
        bool atacaDireita,
        bool isExcecao,
        out double distanciaImpedimento)
    {
        distanciaImpedimento = 0.0;

        if (isExcecao)
            return false;

        var receptor = jogadores[indiceReceptor];

        if (!receptor.EmCampo)
            return false;

        bool receptorEMandante = indiceReceptor < 11;

        double meioCampo = 50.0;

        // Must be in opponent's half
        if (atacaDireita && receptor.X <= meioCampo)
            return false;
        if (!atacaDireita && receptor.X >= meioCampo)
            return false;

        // Collect in-field opponents
        int inicioOponente = receptorEMandante ? 11 : 0;
        int fimOponente = receptorEMandante ? 21 : 10;

        var posOponentes = new List<double>(11);
        for (int i = inicioOponente; i <= fimOponente; i++)
        {
            if (jogadores[i].EmCampo)
                posOponentes.Add(jogadores[i].X);
        }

        if (posOponentes.Count < 2)
            return false;

        // Sort by proximity to opponent's goal line
        if (atacaDireita)
            posOponentes.Sort((a, b) => b.CompareTo(a));
        else
            posOponentes.Sort((a, b) => a.CompareTo(b));

        // Second-to-last defender (includes goalkeeper)
        double segundoUltimo = posOponentes[1];

        // Offside line = furthest forward between ball and second-to-last defender
        double linhaImpedimento = atacaDireita
            ? (bolaX > segundoUltimo ? bolaX : segundoUltimo)
            : (bolaX < segundoUltimo ? bolaX : segundoUltimo);

        if (atacaDireita && receptor.X > linhaImpedimento)
        {
            distanciaImpedimento = Math.Abs(receptor.X - linhaImpedimento);
            return true;
        }
        if (!atacaDireita && receptor.X < linhaImpedimento)
        {
            distanciaImpedimento = Math.Abs(receptor.X - linhaImpedimento);
            return true;
        }

        return false;
    }
}
