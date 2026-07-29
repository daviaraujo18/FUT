using System;

namespace FutSimulator.MatchEngine;

/// <summary>
/// Resultado da decisão de um jogador em um tick.
/// Contém a ação escolhida, as coordenadas alvo e a intensidade do movimento.
/// </summary>
public readonly record struct DecisaoJogador
{
    /// <summary>
    /// Nome da ação decidida.
    /// Valores possíveis: "passe", "conduzir", "finalizar", "virar",
    /// "mover_bola", "ocupar_espaco", "marcar".
    /// </summary>
    public string Acao { get; }

    /// <summary>Coordenada X do alvo da ação.</summary>
    public double AlvoX { get; }

    /// <summary>Coordenada Y do alvo da ação.</summary>
    public double AlvoY { get; }

    /// <summary>Intensidade da ação (0.0 a 1.0).</summary>
    public double Intensidade { get; }

    /// <summary>
    /// Construtor com validação.
    /// </summary>
    /// <param name="acao">Nome da ação. Não pode ser nula ou vazia.</param>
    /// <param name="alvoX">Coordenada X alvo.</param>
    /// <param name="alvoY">Coordenada Y alvo.</param>
    /// <param name="intensidade">Intensidade (será truncada para 0.0-1.0).</param>
    public DecisaoJogador(string acao, double alvoX, double alvoY, double intensidade)
    {
        if (string.IsNullOrWhiteSpace(acao))
            throw new ArgumentException("Ação não pode ser nula ou vazia.", nameof(acao));

        Acao = acao;
        AlvoX = alvoX;
        AlvoY = alvoY;
        Intensidade = Math.Clamp(intensidade, 0.0, 1.0);
    }
}
