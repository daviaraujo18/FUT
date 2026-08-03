namespace FutSimulator.CompetitionSystem;

/// <summary>Identificador forte e único de um <see cref="Confronto"/>.</summary>
public readonly record struct ConfrontoId(Guid Value)
{
    public static ConfrontoId New() => new(Guid.NewGuid());
}
