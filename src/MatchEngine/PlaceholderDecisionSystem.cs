using FutSimulator.Core;

namespace FutSimulator.MatchEngine;

/// <summary>
/// Sistema de decisão placeholder (Sprint 4) que usa <see cref="IRandomEngine"/>
/// para sortear ações com base em probabilidades fixas.
/// <para>
/// Jogador COM a bola: 40% passe, 30% conduzir, 20% finalizar (se ≤35u do gol), 10% virar.
/// Jogador SEM a bola: 50% mover à bola, 30% ocupar espaço, 20% marcar.
/// </para>
/// </summary>
internal sealed class PlaceholderDecisionSystem : IDecisionSystem
{
    // ---------------------------------------------------------------
    // Constantes de campo
    // ---------------------------------------------------------------
    private const double CampoXMin = 0.0;
    private const double CampoXMax = 100.0;
    private const double CampoYMin = 0.0;
    private const double CampoYMax = 68.0;

    // Centro dos gols
    private const double GolCentroY = 50.0;

    // Distância máxima para finalizar
    private const double DistanciaMaximaFinalizacao = 35.0;

    // Velocidades para passe e finalização
    private const double VelocidadePasse = 3.0;
    private const double VelocidadeFinalizacao = 5.0;

    // ---------------------------------------------------------------
    // Decidir
    // ---------------------------------------------------------------

    public DecisaoJogador Decidir(PerceptionContext contexto, IRandomEngine random)
    {
        if (contexto.BolaEstaPropriaPosse)
            return DecidirComBola(contexto, random);
        else
            return DecidirSemBola(contexto, random);
    }

    // ---------------------------------------------------------------
    // Decisões com a bola
    // ---------------------------------------------------------------

    private DecisaoJogador DecidirComBola(PerceptionContext contexto, IRandomEngine random)
    {
        double sorteio = random.NextDouble();

        if (sorteio < 0.40)
        {
            // 40% — Passe para companheiro aleatório
            return DecidirPasse(contexto, random);
        }
        else if (sorteio < 0.70)
        {
            // 30% — Conduzir em direção ao gol adversário
            return DecidirConduzir(contexto, random);
        }
        else if (sorteio < 0.90)
        {
            // 20% — Finalizar (se ≤ 35u do gol adversário)
            if (contexto.DistanciaGolAdversario <= DistanciaMaximaFinalizacao)
                return DecidirFinalizar(contexto, random);
            else
                return DecidirConduzir(contexto, random);
        }
        else
        {
            // 10% — Virar/segurar a bola
            return DecidirVirar(contexto);
        }
    }

    // ---------------------------------------------------------------
    // Decisões sem a bola
    // ---------------------------------------------------------------

    private DecisaoJogador DecidirSemBola(PerceptionContext contexto, IRandomEngine random)
    {
        double sorteio = random.NextDouble();

        if (sorteio < 0.50)
        {
            // 50% — Mover em direção à bola
            return DecidirMoverBola(contexto, random);
        }
        else if (sorteio < 0.80)
        {
            // 30% — Ocupar espaço (posição tática base — simplificado)
            return DecidirOcuparEspaco(contexto, random);
        }
        else
        {
            // 20% — Marcar adversário mais próximo (simplificado: mover à bola com menos intensidade)
            return DecidirMarcar(contexto, random);
        }
    }

    // ---------------------------------------------------------------
    // Ações específicas
    // ---------------------------------------------------------------

    /// <summary>
    /// Passe: move a bola em direção a um ponto no campo ofensivo,
    /// simulando um passe para companheiro aleatório.
    /// </summary>
    private DecisaoJogador DecidirPasse(PerceptionContext contexto, IRandomEngine random)
    {
        double golAdvX = ObterGolAdversarioX(contexto.PosX);
        double dx = golAdvX - contexto.PosX;
        double dy = GolCentroY - contexto.PosY;
        double dist = Math.Sqrt(dx * dx + dy * dy);

        // O alvo do passe é a 40-60% da distância ao gol, com desvio Y aleatório
        double fracao = 0.4 + random.NextDouble() * 0.2;
        double desvioY = (random.NextDouble() - 0.5) * 20.0;

        double alvoX = contexto.PosX + dx * fracao;
        double alvoY = contexto.PosY + dy * fracao + desvioY;

        alvoX = Math.Clamp(alvoX, CampoXMin, CampoXMax);
        alvoY = Math.Clamp(alvoY, CampoYMin, CampoYMax);

        return new DecisaoJogador("passe", alvoX, alvoY, 0.7);
    }

    /// <summary>
    /// Conduzir: mover em direção ao gol adversário em velocidade moderada.
    /// </summary>
    private DecisaoJogador DecidirConduzir(PerceptionContext contexto, IRandomEngine random)
    {
        double golAdvX = ObterGolAdversarioX(contexto.PosX);

        // Pequeno desvio Y para não ir sempre em linha reta
        double desvioY = (random.NextDouble() - 0.5) * 10.0;
        double alvoY = Math.Clamp(GolCentroY + desvioY, CampoYMin, CampoYMax);

        return new DecisaoJogador("conduzir", golAdvX, alvoY, 0.8);
    }

    /// <summary>
    /// Finalizar: chute forte em direção ao gol adversário.
    /// </summary>
    private DecisaoJogador DecidirFinalizar(PerceptionContext contexto, IRandomEngine random)
    {
        double golAdvX = ObterGolAdversarioX(contexto.PosX);

        // Aponta para o gol com pequena variação
        double desvioY = (random.NextDouble() - 0.5) * 8.0;
        double alvoY = Math.Clamp(GolCentroY + desvioY, CampoYMin, CampoYMax);

        return new DecisaoJogador("finalizar", golAdvX, alvoY, 1.0);
    }

    /// <summary>
    /// Virar/segurar: fica parado ou faz pequeno giro, mantendo posse.
    /// </summary>
    private DecisaoJogador DecidirVirar(PerceptionContext contexto)
    {
        // Fica praticamente parado
        return new DecisaoJogador("virar", contexto.PosX, contexto.PosY, 0.0);
    }

    /// <summary>
    /// Mover à bola: avança na direção da bola.
    /// </summary>
    private DecisaoJogador DecidirMoverBola(PerceptionContext contexto, IRandomEngine random)
    {
        double direcao = contexto.DirecaoBola;
        double distancia = Math.Min(contexto.DistanciaBola, 15.0);

        double alvoX = contexto.PosX + Math.Cos(direcao) * distancia;
        double alvoY = contexto.PosY + Math.Sin(direcao) * distancia;

        alvoX = Math.Clamp(alvoX, CampoXMin, CampoXMax);
        alvoY = Math.Clamp(alvoY, CampoYMin, CampoYMax);

        double intensidade = 0.6 + random.NextDouble() * 0.3;
        return new DecisaoJogador("mover_bola", alvoX, alvoY, intensidade);
    }

    /// <summary>
    /// Ocupar espaço: avança moderadamente em direção ao campo adversário,
    /// simulando posicionamento tático.
    /// </summary>
    private DecisaoJogador DecidirOcuparEspaco(PerceptionContext contexto, IRandomEngine random)
    {
        double golAdvX = ObterGolAdversarioX(contexto.PosX);

        // Avança parcialmente em direção ao gol adversário
        double fracao = 0.3 + random.NextDouble() * 0.2;
        double dx = golAdvX - contexto.PosX;
        double desvioY = (random.NextDouble() - 0.5) * 15.0;

        double alvoX = contexto.PosX + dx * fracao;
        double alvoY = contexto.PosY + desvioY;

        alvoX = Math.Clamp(alvoX, CampoXMin, CampoXMax);
        alvoY = Math.Clamp(alvoY, CampoYMin, CampoYMax);

        return new DecisaoJogador("ocupar_espaco", alvoX, alvoY, 0.5);
    }

    /// <summary>
    /// Marcar: move-se em direção à bola com intensidade moderada,
    /// simulando aproximação ao adversário que está com ela.
    /// </summary>
    private DecisaoJogador DecidirMarcar(PerceptionContext contexto, IRandomEngine random)
    {
        double direcao = contexto.DirecaoBola;
        double distancia = Math.Min(contexto.DistanciaBola, 12.0);

        double alvoX = contexto.PosX + Math.Cos(direcao) * distancia;
        double alvoY = contexto.PosY + Math.Sin(direcao) * distancia;

        alvoX = Math.Clamp(alvoX, CampoXMin, CampoXMax);
        alvoY = Math.Clamp(alvoY, CampoYMin, CampoYMax);

        return new DecisaoJogador("marcar", alvoX, alvoY, 0.7);
    }

    // ---------------------------------------------------------------
    // Utilitários
    // ---------------------------------------------------------------

    /// <summary>
    /// Determina a coordenada X do gol adversário baseado na posição do jogador.
    /// Heurística: se o jogador está na metade esquerda do campo (X ≤ 50),
    /// o gol adversário está à direita (X=100); caso contrário, está à esquerda (X=0).
    /// Isso funciona mesmo após a inversão de lados no segundo tempo, pois os
    /// jogadores são reposicionados com X = 100 - X.
    /// </summary>
    private static double ObterGolAdversarioX(double posXJogador)
    {
        return posXJogador <= 50.0 ? CampoXMax : CampoXMin;
    }
}
