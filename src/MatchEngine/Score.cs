namespace FutSimulator.MatchEngine;

/// <summary>
/// Placar imutável do jogo. Métodos incrementais retornam nova instância.
/// </summary>
public readonly record struct Score
{
    public int Mandante { get; }
    public int Visitante { get; }

    public Score(int mandante, int visitante)
    {
        Mandante = mandante;
        Visitante = visitante;
    }

    /// <summary>Retorna novo <see cref="Score"/> com gol do mandante.</summary>
    public Score IncrementarMandante() => new(Mandante + 1, Visitante);

    /// <summary>Retorna novo <see cref="Score"/> com gol do visitante.</summary>
    public Score IncrementarVisitante() => new(Mandante, Visitante + 1);
}
