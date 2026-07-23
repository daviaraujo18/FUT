using FutSimulator.Core;
using FutSimulator.World;

namespace FutSimulator.Tests.World;

public class ClubeTests
{
    [Fact]
    public void Igualdade_Clube_MesmoId_MesmoValor()
    {
        var id = ClubeId.New();
        var estadioId = EstadioId.New();
        var competicoes = new List<string>();
        var c1 = new Clube(id, "Flamengo", "Brasil", "FLA", "Vermelho", estadioId, competicoes);
        var c2 = new Clube(id, "Flamengo", "Brasil", "FLA", "Vermelho", estadioId, competicoes);

        Assert.Equal(c1, c2);
    }

    [Fact]
    public void Diferenca_Clube_IdsDiferentes_ValoresDiferentes()
    {
        var estadioId = EstadioId.New();
        var competicoes = new List<string>();
        var c1 = new Clube(ClubeId.New(), "Flamengo", "Brasil", "FLA", "Vermelho", estadioId, competicoes);
        var c2 = new Clube(ClubeId.New(), "Flamengo", "Brasil", "FLA", "Vermelho", estadioId, competicoes);

        Assert.NotEqual(c1, c2);
    }
}
