namespace FutSimulator.Season;

public sealed class IATeamIdentityGenerator : IIATeamIdentityGenerator
{
    public TeamIdentity GerarTeamIdentity()
    {
        return TeamIdentity.Default;
    }
}
