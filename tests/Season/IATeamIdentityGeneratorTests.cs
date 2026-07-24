using FutSimulator.Season;

namespace FutSimulator.Tests.Season;

public class IATeamIdentityGeneratorTests
{
    [Fact]
    public void GerarTeamIdentity_RetornaDefault()
    {
        var generator = new IATeamIdentityGenerator();
        var ti = generator.GerarTeamIdentity();

        Assert.Equal(TeamIdentity.Default, ti);
    }

    [Fact]
    public void GerarTeamIdentity_ChamadasRepetidas_MesmoResultado()
    {
        var generator = new IATeamIdentityGenerator();
        var ti1 = generator.GerarTeamIdentity();
        var ti2 = generator.GerarTeamIdentity();

        Assert.Equal(ti1, ti2);
    }
}
