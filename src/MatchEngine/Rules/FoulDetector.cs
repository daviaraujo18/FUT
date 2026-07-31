using FutSimulator.Core;

namespace FutSimulator.MatchEngine;

internal sealed class FoulDetector
{
    /// <param name="defensorDefendeDireita">
    /// <c>true</c> se o time do defensor defende a área do lado direito
    /// (X próximo de 100) **no tempo atual da partida** — considera a troca
    /// de lado no 2º tempo (mesmo padrão de <see cref="EstaNaArea"/> e
    /// <see cref="CardSystem.AplicarCartao"/>).
    /// </param>
    public bool DetectarFalta(
        int forcaDefensor,
        int agressividadeDefensor,
        int dribleAtacante,
        double posX,
        double posY,
        bool defensorDefendeDireita,
        int pressaoIdentity,
        int adversariosProximos,
        IRandomEngine random)
    {
        double probBaixoDesarme = (1.0 - forcaDefensor / 99.0) * 0.35;
        double probAgrDefensor = (agressividadeDefensor / 99.0) * 0.25;
        double probDribleAtacante = (dribleAtacante / 99.0) * 0.20;
        double probPressao = (pressaoIdentity / 100.0) * 0.10;

        double baseProb = probBaixoDesarme + probAgrDefensor + probDribleAtacante + probPressao;

        // Near own box → less foul (defenders are more careful)
        double ownBoxDist = defensorDefendeDireita ? 100.0 - posX : posX;
        double posFactor = Math.Min(1.0, ownBoxDist / 25.0);

        // More nearby opponents → ball is contested → higher foul chance
        double oppFactor = 1.0 + adversariosProximos * 0.05;

        double prob = baseProb * posFactor * oppFactor;
        prob = Math.Clamp(prob, 0.0, 1.0);

        return random.NextDouble() < prob;
    }

    public bool DetectarFalta(
        int forcaDefensor,
        int agressividadeDefensor,
        int dribleAtacante,
        double posX,
        double posY,
        bool defensorDefendeDireita,
        int pressaoIdentity,
        IRandomEngine random)
    {
        return DetectarFalta(forcaDefensor, agressividadeDefensor, dribleAtacante,
            posX, posY, defensorDefendeDireita, pressaoIdentity, 0, random);
    }

    private const double AreaXLeft = 17.0;
    private const double AreaXRight = 83.0;
    private const double AreaYMin = 17.0;
    private const double AreaYMax = 51.0;

    /// <summary>
    /// Verifica se a posição da infração está dentro da área de pênalti.
    /// </summary>
    /// <param name="posX">Posição X da infração.</param>
    /// <param name="posY">Posição Y da infração.</param>
    /// <param name="defensorDefendeDireita">
    /// <c>true</c> se o time do defensor defende a área do lado direito
    /// (X próximo de 100) **no tempo atual da partida** — considera a troca
    /// de lado no 2º tempo (ver <see cref="RulesEngine.VerificarImpedimento"/>
    /// e <see cref="SetPieceResolver"/> para o mesmo padrão).
    /// </param>
    public static bool EstaNaArea(double posX, double posY, bool defensorDefendeDireita)
    {
        double areaXMin = defensorDefendeDireita ? AreaXRight : 0.0;
        double areaXMax = defensorDefendeDireita ? 100.0 : AreaXLeft;

        return posX >= areaXMin && posX <= areaXMax
            && posY >= AreaYMin && posY <= AreaYMax;
    }
}
