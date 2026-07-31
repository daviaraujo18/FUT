namespace FutSimulator.MatchEngine;

/// <summary>
/// Snapshot público e imutável do estado da partida.
/// É a única visão externa do <c>MatchState</c> — usado pelo Perception System
/// e por assinantes de debug.
/// </summary>
public readonly record struct MatchSnapshot
{
    /// <summary>Estado imutável da bola.</summary>
    public BallState Bola { get; }

    /// <summary>Estado imutável dos 22 jogadores (0-10 mandante, 11-21 visitante).</summary>
    public IReadOnlyList<PlayerState> Jogadores { get; }

    /// <summary>Placar atual.</summary>
    public Score Placar { get; }

    /// <summary>Relógio da partida.</summary>
    public Clock Relogio { get; }

    /// <summary>Clube com a posse de bola.</summary>
    public Possession Posse { get; }

    public MatchSnapshot(
        BallState bola,
        IReadOnlyList<PlayerState> jogadores,
        Score placar,
        Clock relogio,
        Possession posse)
    {
        Bola = bola;
        // Cópia defensiva (B-17): cria um array novo para que mutações
        // no MatchState não afetem snapshots já criados
        Jogadores = jogadores is PlayerState[] arr ? (PlayerState[])arr.Clone() : jogadores.ToArray();
        Placar = placar;
        Relogio = relogio;
        Posse = posse;
    }
}
