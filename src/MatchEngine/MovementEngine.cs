namespace FutSimulator.MatchEngine;

/// <summary>
/// Motor de movimento stateless para jogadores.
/// Aplica deslocamento direcional com velocidade baseada em intensidade,
/// fricção básica e restrições de limites do campo.
/// </summary>
internal sealed class MovementEngine
{
    private const double VelocidadeCorrida = 5.0;
    private const double VelocidadeTrote = 2.5;
    private const double FatorFriccao = 0.9;
    private const double CampoXMin = 0.0;
    private const double CampoXMax = 100.0;
    private const double CampoYMin = 0.0;
    private const double CampoYMax = 68.0;
    private const double ThresholdParada = 0.01;

    /// <summary>
    /// Move o jogador em direção ao alvo com a intensidade especificada.
    /// </summary>
    /// <param name="state">Estado mutável da partida.</param>
    /// <param name="indiceJogador">Índice do jogador (0-10 mandante, 11-21 visitante).</param>
    /// <param name="alvoX">Coordenada X de destino.</param>
    /// <param name="alvoY">Coordenada Y de destino.</param>
    /// <param name="intensidade">Intensidade do movimento (0.0-1.0). ≥0.7 = corrida, &lt;0.7 = trote.</param>
    internal void MoverJogador(
        MatchState state,
        int indiceJogador,
        double alvoX,
        double alvoY,
        double intensidade)
    {
        var jogador = state.Jogadores[indiceJogador];

        double dx = alvoX - jogador.X;
        double dy = alvoY - jogador.Y;
        double distancia = Math.Sqrt(dx * dx + dy * dy);

        // --- Jogador já está no alvo: aplica fricção para parar gradualmente ---
        if (distancia < ThresholdParada)
        {
            double novaVelocidade = jogador.Velocidade * FatorFriccao;
            state.Jogadores[indiceJogador] = new PlayerState(
                jogador.Id, jogador.X, jogador.Y,
                novaVelocidade, jogador.Direcao,
                jogador.Fadiga, jogador.EmCampo, jogador.Suspenso);
            return;
        }

        // --- Determina velocidade base conforme intensidade ---
        double velocidadeBase = intensidade >= 0.7 ? VelocidadeCorrida : VelocidadeTrote;
        double velocidade = velocidadeBase * intensidade;

        // --- Vetor unitário de direção ---
        double dirX = dx / distancia;
        double dirY = dy / distancia;

        // --- Não ultrapassa o alvo ---
        double deslocamento = Math.Min(velocidade, distancia);

        double novoX = jogador.X + dirX * deslocamento;
        double novoY = jogador.Y + dirY * deslocamento;

        // --- Garante limites do campo ---
        novoX = Math.Clamp(novoX, CampoXMin, CampoXMax);
        novoY = Math.Clamp(novoY, CampoYMin, CampoYMax);

        // --- Direção em radianos ---
        double novaDirecao = Math.Atan2(dirY, dirX);

        state.Jogadores[indiceJogador] = new PlayerState(
            jogador.Id, novoX, novoY,
            velocidade, novaDirecao,
            jogador.Fadiga, jogador.EmCampo, jogador.Suspenso);
    }
}
