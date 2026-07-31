using FutSimulator.Core;

namespace FutSimulator.MatchEngine;

/// <summary>
/// Estado imutável de um jogador no campo.
/// Valida contra <c>default(JogadorId)</c> no construtor (L5).
/// </summary>
public readonly record struct PlayerState
{
    public JogadorId Id { get; }
    public double X { get; init; }
    public double Y { get; init; }
    public double Velocidade { get; init; }
    public double Direcao { get; init; } // ângulo em radianos
    public int Fadiga { get; init; } // 0 = descansado, 100 = exausto
    public bool EmCampo { get; init; }
    public bool Suspenso { get; init; }

    /// <summary>
    /// Indica se o jogador já recebeu cartão amarelo na partida atual.
    /// <c>false</c> por padrão.
    /// </summary>
    public bool CartaoAmarelo { get; init; }

    public PlayerState(
        JogadorId id,
        double x,
        double y,
        double velocidade,
        double direcao,
        int fadiga,
        bool emCampo,
        bool suspenso)
    {
        // L5: validação contra default(struct) — JogadorId não pode ser default
        if (id == default)
            throw new ArgumentException("JogadorId não pode ser default.", nameof(id));

        Id = id;
        X = x;
        Y = y;
        Velocidade = velocidade;
        Direcao = direcao;
        Fadiga = Math.Clamp(fadiga, 0, 100);
        EmCampo = emCampo;
        Suspenso = suspenso;
    }
}
