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
        // Coeficientes calibrados na Tarefa 6.10a (Sprint 6) — valores anteriores
        // (0.35/0.25/0.20/0.10) convergiam com os testes estatísticos de tendência
        // (perto/longe, agressividade, força), mas eram baixos demais para os
        // testes de integração de `ProcessarFalta` com agressividade alta.
        // Boost moderado (principalmente no peso da agressividade, 0.25→0.45)
        // — um boost mais agressivo (ou um piso na atenuação por posição) foi
        // tentado e descartado: fazia o teste de integração
        // `T5_13GapTests.Integracao_TiposDeEvento_9TiposAparecem...` regredir,
        // pois times muito agressivos (agressividade=95) passavam a cometer
        // pênaltis dentro da própria área em partidas completas — algo que o
        // AC 13k explicitamente não espera para esse cenário. A atenuação por
        // proximidade da própria área (RN-04) foi mantida sem piso (0.0) para
        // preservar essa garantia; testes de integração que dependem de uma
        // falta perto da própria área (ex.: `PenaltyResolverTests`) foram
        // ajustados para iterar sobre múltiplos seeds em vez de exigir um único
        // seed fixo — ver `iteration_6.md` para valores antes/depois.
        double probBaixoDesarme = (1.0 - forcaDefensor / 99.0) * 0.35;
        double probAgrDefensor = (agressividadeDefensor / 99.0) * 0.45;
        double probDribleAtacante = (dribleAtacante / 99.0) * 0.20;
        double probPressao = (pressaoIdentity / 100.0) * 0.15;

        double baseProb = probBaixoDesarme + probAgrDefensor + probDribleAtacante + probPressao;

        // Near own box → less foul (defenders are more careful) — RN-04,
        // mantido sem piso (ver nota acima).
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
