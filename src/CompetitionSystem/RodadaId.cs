namespace FutSimulator.CompetitionSystem;

/// <summary>Identificador forte e único de uma <see cref="Rodada"/> dentro de uma <see cref="Fase"/>.</summary>
public readonly record struct RodadaId(Guid Value)
{
    public static RodadaId New() => new(Guid.NewGuid());
}
