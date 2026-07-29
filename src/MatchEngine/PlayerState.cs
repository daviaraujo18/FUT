using FutSimulator.Core;

namespace FutSimulator.MatchEngine;

/// <summary>
/// Estado imutável de um jogador no campo.
/// Valida contra <c>default(JogadorId)</c> no construtor (L5).
/// </summary>
public readonly record struct PlayerState
{
    public JogadorId Id { get; }
    public double X { get; }
    public double Y { get; }
    public double Velocidade { get; }
    public double Direcao { get; } // ângulo em radianos
    public int Fadiga { get; } // 0 = descansado, 100 = exausto
    public bool EmCampo { get; }
    public bool Suspenso { get; }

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
