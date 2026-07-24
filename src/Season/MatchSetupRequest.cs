using FutSimulator.Core;

namespace FutSimulator.Season;

public readonly record struct MatchSetupRequest(
    ClubeParticipanteId MandanteId,
    ClubeParticipanteId VisitanteId,
    Escalacao EscalacaoMandante,
    Escalacao EscalacaoVisitante,
    TeamIdentity TeamIdentityMandante,
    TeamIdentity TeamIdentityVisitante,
    ulong MatchSeed,
    int PartidaIndex)
{
    public ClubeParticipanteId MandanteId { get; } = MandanteId;
    public ClubeParticipanteId VisitanteId { get; } = VisitanteId;
    public Escalacao EscalacaoMandante { get; } = EscalacaoMandante;
    public Escalacao EscalacaoVisitante { get; } = EscalacaoVisitante;
    public TeamIdentity TeamIdentityMandante { get; } = TeamIdentityMandante;
    public TeamIdentity TeamIdentityVisitante { get; } = TeamIdentityVisitante;
    public ulong MatchSeed { get; } = MatchSeed;
    public int PartidaIndex { get; } = PartidaIndex;
}
