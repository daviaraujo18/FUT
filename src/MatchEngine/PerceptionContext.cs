namespace FutSimulator.MatchEngine;

/// <summary>
/// Contexto perceptual de um jogador em um dado tick.
/// Produzido pelo <see cref="PerceptionSystem"/> e consumido pelo sistema
/// de decisão (PlaceholderDecisionSystem / Utility AI).
/// Imutável e público para consumo por assinantes de debug.
/// </summary>
public readonly record struct PerceptionContext
{
    /// <summary>Distância euclidiana do jogador até a bola (unidades).</summary>
    public double DistanciaBola { get; }

    /// <summary>Ângulo em radianos do jogador para a bola (via Math.Atan2).</summary>
    public double DirecaoBola { get; }

    /// <summary>Distância euclidiana ao centro do gol adversário.</summary>
    public double DistanciaGolAdversario { get; }

    /// <summary>Distância euclidiana ao centro do próprio gol.</summary>
    public double DistanciaGolProprio { get; }

    /// <summary>Quantos companheiros de clube estão a ≤15 unidades.</summary>
    public int CompanheirosProximos { get; }

    /// <summary>Quantos adversários estão a ≤15 unidades.</summary>
    public int AdversariosProximos { get; }

    /// <summary>
    /// Indica se o clube do jogador está com a posse da bola
    /// (derivado de <c>MatchSnapshot.Posse</c>).
    /// </summary>
    public bool BolaEstaPropriaPosse { get; }

    /// <summary>Posição X do jogador no campo.</summary>
    public double PosX { get; }

    /// <summary>Posição Y do jogador no campo.</summary>
    public double PosY { get; }

    /// <summary>Nível de fadiga atual do jogador (0-100).</summary>
    public int FadigaAtual { get; }

    /// <summary>
    /// Indica se o jogador pertence ao clube mandante (true) ou visitante (false).
    /// </summary>
    public bool IsMandante { get; }

    /// <summary>
    /// Indica se o jogador está atacando para a direita (X crescente, gol em X=100).
    /// Derivado do tempo da partida: mandante ataca direita no 1ºT, esquerda no 2ºT;
    /// visitante ataca esquerda no 1ºT, direita no 2ºT.
    /// Usado pelo sistema de decisão para determinar direção de ataque correta.
    /// </summary>
    public bool AtacaDireita { get; }

    public PerceptionContext(
        double distanciaBola,
        double direcaoBola,
        double distanciaGolAdversario,
        double distanciaGolProprio,
        int companheirosProximos,
        int adversariosProximos,
        bool bolaEstaPropriaPosse,
        double posX,
        double posY,
        int fadigaAtual,
        bool isMandante = false,
        bool atacaDireita = true)
    {
        DistanciaBola = distanciaBola;
        DirecaoBola = direcaoBola;
        DistanciaGolAdversario = distanciaGolAdversario;
        DistanciaGolProprio = distanciaGolProprio;
        CompanheirosProximos = companheirosProximos;
        AdversariosProximos = adversariosProximos;
        BolaEstaPropriaPosse = bolaEstaPropriaPosse;
        PosX = posX;
        PosY = posY;
        FadigaAtual = fadigaAtual;
        IsMandante = isMandante;
        AtacaDireita = atacaDireita;
    }
}
