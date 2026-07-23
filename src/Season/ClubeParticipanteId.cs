namespace FutSimulator.Season;

public readonly record struct ClubeParticipanteId(Guid Value)
{
    public static ClubeParticipanteId New() => new(Guid.NewGuid());
}
