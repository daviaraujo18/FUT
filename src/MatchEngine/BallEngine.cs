namespace FutSimulator.MatchEngine;

/// <summary>
/// Motor de física stateless para a bola.
/// Gerencia movimento com decaimento, detecção de saída de campo,
/// movimento acompanhando jogador e resolução de posse após eventos.
/// </summary>
internal sealed class BallEngine
{
    private const double FatorDecaimento = 0.95;
    private const double VelocidadeMinima = 0.1;
    private const double DistanciaMaximaPosse = 3.0;
    private const double CampoXMin = 0.0;
    private const double CampoXMax = 100.0;
    private const double CampoYMin = 0.0;
    private const double CampoYMax = 68.0;
    private const double OffsetBolaFrente = 1.0;

    /// <summary>
    /// Aplica força à bola, atualiza sua posição e aplica decaimento de velocidade.
    /// Detecta saída de campo e marca <c>BolaFora</c> quando aplicável.
    /// </summary>
    /// <param name="state">Estado mutável da partida.</param>
    /// <param name="forcaX">Força/velocidade aplicada no eixo X neste tick.</param>
    /// <param name="forcaY">Força/velocidade aplicada no eixo Y neste tick.</param>
    internal void AtualizarBola(MatchState state, double forcaX, double forcaY)
    {
        var bola = state.Bola;

        // Se a bola já está fora, ignora nova força (B-07)
        if (bola.X is < 0.0 or > 100.0 || bola.Y is < 0.0 or > 68.0)
            return;

        // Velocidade efetiva = velocidade atual + nova força aplicada
        double velX = bola.VelocidadeX + forcaX;
        double velY = bola.VelocidadeY + forcaY;

        // Move a bola
        double novoX = bola.X + velX;
        double novoY = bola.Y + velY;

        // Aplica decaimento de velocidade (atrito do gramado)
        velX *= FatorDecaimento;
        velY *= FatorDecaimento;

        // Para a bola se estiver muito lenta em ambos os eixos
        if (Math.Abs(velX) < VelocidadeMinima && Math.Abs(velY) < VelocidadeMinima)
        {
            velX = 0;
            velY = 0;
        }

        // --- Verifica limites do campo (fora) ---
        bool fora = novoX < CampoXMin || novoX > CampoXMax ||
                    novoY < CampoYMin || novoY > CampoYMax;

        // Garante que a bola não saia visualmente do campo
        novoX = Math.Clamp(novoX, CampoXMin, CampoXMax);
        novoY = Math.Clamp(novoY, CampoYMin, CampoYMax);

        if (fora)
        {
            // Marca bola como fora e remove posse
            state.Bola = bola with
            {
                X = novoX,
                Y = novoY,
                VelocidadeX = velX,
                VelocidadeY = velY,
                ComBola = false
            };

            // Publica evento BolaFora
            long timestamp = state.Relogio.TempoDecorridoSegundos * 1000L;
            state.EventosTickCorrente.Add(new EventoDePartida(
                timestampTick: timestamp,
                tipo: TipoEvento.BolaFora,
                autorId: null,
                alvoId: null,
                clubeId: null,
                matchId: state.MatchId,
                posX: novoX,
                posY: novoY,
                descricao: "Bola saiu de campo.",
                metadata: null));
        }
        else
        {
            state.Bola = bola with
            {
                X = novoX,
                Y = novoY,
                VelocidadeX = velX,
                VelocidadeY = velY
            };
        }
    }

    /// <summary>
    /// Move a bola junto com o jogador que está com posse.
    /// A bola é posicionada ~1 unidade à frente do jogador, na direção do movimento.
    /// </summary>
    /// <param name="state">Estado mutável da partida.</param>
    /// <param name="indiceJogador">Índice do jogador (0-10 mandante, 11-21 visitante).</param>
    internal void MoverBolaComJogador(MatchState state, int indiceJogador)
    {
        var jogador = state.Jogadores[indiceJogador];
        var bola = state.Bola;

        // Só move se o jogador está com a bola
        if (!bola.ComBola)
            return;

        // Calcula offset à frente do jogador com base na direção
        double dirX = Math.Cos(jogador.Direcao);
        double dirY = Math.Sin(jogador.Direcao);

        // Se jogador está parado (direção zero), usa offset padrão para frente (direita)
        if (Math.Abs(dirX) < 0.001 && Math.Abs(dirY) < 0.001)
        {
            dirX = 1.0;
            dirY = 0;
        }

        double novaBolaX = jogador.X + dirX * OffsetBolaFrente;
        double novaBolaY = jogador.Y + dirY * OffsetBolaFrente;

        // Garante limites do campo
        novaBolaX = Math.Clamp(novaBolaX, CampoXMin, CampoXMax);
        novaBolaY = Math.Clamp(novaBolaY, CampoYMin, CampoYMax);

        // Bola acompanha a velocidade do jogador
        double velX = jogador.Velocidade * dirX;
        double velY = jogador.Velocidade * dirY;

        state.Bola = bola with
        {
            X = novaBolaX,
            Y = novaBolaY,
            VelocidadeX = velX,
            VelocidadeY = velY
        };
    }

    /// <summary>
    /// Após um passe/finalização, verifica qual jogador está mais próximo da bola
    /// (dentro de ≤3 unidades) e atualiza posse e <c>BallState.ComBola</c>.
    /// </summary>
    /// <param name="state">Estado mutável da partida.</param>
    internal void ResolverPosseAposEvento(MatchState state)
    {
        var bola = state.Bola;

        int? indiceMaisProximo = null;
        double menorDistancia = double.MaxValue;

        for (int i = 0; i < 22; i++)
        {
            var jogador = state.Jogadores[i];
            if (!jogador.EmCampo || jogador.Suspenso)
                continue;

            double dx = jogador.X - bola.X;
            double dy = jogador.Y - bola.Y;
            double distancia = Math.Sqrt(dx * dx + dy * dy);

            if (distancia <= DistanciaMaximaPosse && distancia < menorDistancia)
            {
                menorDistancia = distancia;
                indiceMaisProximo = i;
            }
        }

        if (indiceMaisProximo.HasValue)
        {
            int idx = indiceMaisProximo.Value;
            var jogador = state.Jogadores[idx];

            Possession novaPosse = idx < 11 ? Possession.Mandante : Possession.Visitante;
            state.Posse = novaPosse;
            state.Bola = bola with { ComBola = true, UltimoToque = jogador.Id };
        }
        else
        {
            state.Posse = Possession.Nenhum;
            state.Bola = bola with { ComBola = false };
        }
    }
}
