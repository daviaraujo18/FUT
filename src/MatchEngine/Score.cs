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
        if (mandante < 0)
            throw new ArgumentOutOfRangeException(nameof(mandante), "Placar mandante não pode ser negativo.");
        if (visitante < 0)
            throw new ArgumentOutOfRangeException(nameof(visitante), "Placar visitante não pode ser negativo.");
        Mandante = mandante;
        Visitante = visitante;
    }

    /// <summary>Retorna novo <see cref="Score"/> com gol do mandante.</summary>
    public Score IncrementarMandante() => new(Mandante + 1, Visitante);

    /// <summary>Retorna novo <see cref="Score"/> com gol do visitante.</summary>
    public Score IncrementarVisitante() => new(Mandante, Visitante + 1);
}
