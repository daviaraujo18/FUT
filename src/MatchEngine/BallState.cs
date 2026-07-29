using FutSimulator.Core;

namespace FutSimulator.MatchEngine;

/// <summary>
/// Estado imutável da bola: posição, velocidade e vínculo com jogador.
/// </summary>
public readonly record struct BallState(
    double X,
    double Y,
    double VelocidadeX,
    double VelocidadeY,
    bool ComBola,
    JogadorId? UltimoToque);
