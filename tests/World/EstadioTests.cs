using FutSimulator.Core;
using FutSimulator.World;

namespace FutSimulator.Tests.World;

public class EstadioTests
{
    [Fact]
    public void Construcao_EstadioValido_PropriedadesCorretas()
    {
        var id = EstadioId.New();
        var dim = new DimensoesLogicas(105, 68);
        var estadio = new Estadio(id, "Maracana", "Rio de Janeiro", 78838, dim);

        Assert.Equal(id, estadio.Id);
        Assert.Equal("Maracana", estadio.Nome);
        Assert.Equal("Rio de Janeiro", estadio.Cidade);
        Assert.Equal(78838, estadio.Capacidade);
        Assert.Equal(dim, estadio.Dimensoes);
    }
}
