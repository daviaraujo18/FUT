using FutSimulator.Draft;

namespace FutSimulator.Tests.Draft;

public class UserInputStubConsoleTests
{
    [Fact]
    public void EscolherIndice_SempreRetornaZero()
    {
        var stub = new UserInputStubConsole();

        var resultado = stub.EscolherIndice(0, 5);

        Assert.Equal(0, resultado);
    }

    [Fact]
    public void EscolherIndice_QualquerIntervalo_RetornaZero()
    {
        var stub = new UserInputStubConsole();

        Assert.Equal(0, stub.EscolherIndice(0, 3));
        Assert.Equal(0, stub.EscolherIndice(2, 7));
        Assert.Equal(0, stub.EscolherIndice(10, 20));
        Assert.Equal(0, stub.EscolherIndice(0, 1));
    }
}
