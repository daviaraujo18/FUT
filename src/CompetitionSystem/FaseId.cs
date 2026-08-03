namespace FutSimulator.CompetitionSystem;

/// <summary>Identificador forte e único de uma <see cref="Fase"/> de uma competição.</summary>
public readonly record struct FaseId(Guid Value)
{
    public static FaseId New() => new(Guid.NewGuid());
}
