namespace FutSimulator.MatchEngine;

/// <summary>
/// Sistema de percepção stateless que, dado um snapshot do MatchState,
/// produz o <see cref="PerceptionContext"/> de um jogador no tick corrente.
/// <para>
/// Na Sprint 4 a percepção é simplificada: distâncias euclidianas básicas,
/// sem linha de visada, velocidade ou estados emocionais.
/// </para>
/// </summary>
internal sealed class PerceptionSystem
{
    /// <summary>
    /// Distância máxima (unidades) para considerar um jogador como "próximo".
    /// </summary>
    private const double DistanciaProximidade = 15.0;

    // Centro do gol do mandante: (0, 50)
    private const double GolMandanteX = 0.0;
    private const double GolMandanteY = 50.0;

    // Centro do gol do visitante: (100, 50)
    private const double GolVisitanteX = 100.0;
    private const double GolVisitanteY = 50.0;

    /// <summary>
    /// Produz o contexto perceptual do jogador no índice informado.
    /// </summary>
    /// <param name="snapshot">Snapshot imutável do estado da partida.</param>
    /// <param name="indiceJogador">Índice do jogador (0-10 mandante, 11-21 visitante).</param>
    /// <returns><see cref="PerceptionContext"/> com distâncias, ângulos e contagens.</returns>
    internal PerceptionContext Perceber(MatchSnapshot snapshot, int indiceJogador)
    {
        var jogador = snapshot.Jogadores[indiceJogador];
        var bola = snapshot.Bola;
        var posse = snapshot.Posse;

        // --- Distância e direção até a bola ---
        double dx = bola.X - jogador.X;
        double dy = bola.Y - jogador.Y;
        double distanciaBola = Math.Sqrt(dx * dx + dy * dy);
        double direcaoBola = Math.Atan2(dy, dx);

        bool isMandante = indiceJogador <= 10;

        // Direção de ataque: mandante ataca direita (X=100) no 1ºT, esquerda (X=0) no 2ºT;
        // visitante ataca esquerda no 1ºT, direita no 2ºT.
        bool atacaDireita = isMandante == snapshot.Relogio.PrimeiroTempo;

        // --- Distância ao gol adversário (oponente) ---
        double golAdversarioX = atacaDireita ? GolVisitanteX : GolMandanteX;
        double golAdversarioY = atacaDireita ? GolVisitanteY : GolMandanteY;
        double dxGolAdv = golAdversarioX - jogador.X;
        double dyGolAdv = golAdversarioY - jogador.Y;
        double distanciaGolAdversario = Math.Sqrt(dxGolAdv * dxGolAdv + dyGolAdv * dyGolAdv);

        // --- Distância ao próprio gol ---
        double golProprioX = atacaDireita ? GolMandanteX : GolVisitanteX;
        double golProprioY = atacaDireita ? GolMandanteY : GolVisitanteY;
        double dxGolPro = golProprioX - jogador.X;
        double dyGolPro = golProprioY - jogador.Y;
        double distanciaGolProprio = Math.Sqrt(dxGolPro * dxGolPro + dyGolPro * dyGolPro);

        // --- Contagem de companheiros e adversários próximos (≤15 unidades) ---
        int companheirosProximos = 0;
        int adversariosProximos = 0;

        for (int i = 0; i < snapshot.Jogadores.Count; i++)
        {
            if (i == indiceJogador)
                continue;

            var outro = snapshot.Jogadores[i];
            if (!outro.EmCampo || outro.Suspenso)
                continue;
            double ddx = outro.X - jogador.X;
            double ddy = outro.Y - jogador.Y;
            double dist = Math.Sqrt(ddx * ddx + ddy * ddy);

            if (dist <= DistanciaProximidade)
            {
                bool outroIsMandante = i <= 10;
                if (outroIsMandante == isMandante)
                    companheirosProximos++;
                else
                    adversariosProximos++;
            }
        }

        // --- Posse ---
        bool bolaEstaPropriaPosse = isMandante
            ? posse == Possession.Mandante
            : posse == Possession.Visitante;

        return new PerceptionContext(
            distanciaBola,
            direcaoBola,
            distanciaGolAdversario,
            distanciaGolProprio,
            companheirosProximos,
            adversariosProximos,
            bolaEstaPropriaPosse,
            jogador.X,
            jogador.Y,
            jogador.Fadiga,
            isMandante: isMandante,
            atacaDireita: atacaDireita);
    }
}
