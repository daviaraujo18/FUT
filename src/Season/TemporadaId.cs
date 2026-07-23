namespace FutSimulator.Season;

public readonly record struct TemporadaId(Guid Value)
{
    public static TemporadaId New() => new(Guid.NewGuid());
}
