using FutSimulator.World;

namespace FutSimulator.Tests.World;

public class AtributosTecnicosTests
{
    [Fact]
    public void Construcao_AtributosValidos_Ok()
    {
        var attr = new AtributosTecnicos(50, 60, 70, 80, 90, 99);

        Assert.Equal(50, attr.Passe);
        Assert.Equal(60, attr.Finalizacao);
        Assert.Equal(70, attr.Drible);
        Assert.Equal(80, attr.Cruzamento);
        Assert.Equal(90, attr.ChuteDeLonge);
        Assert.Equal(99, attr.Cabeceio);
    }

    [Theory]
    [InlineData(0, 50, 50, 50, 50, 50)]
    [InlineData(100, 50, 50, 50, 50, 50)]
    [InlineData(50, -1, 50, 50, 50, 50)]
    [InlineData(50, 150, 50, 50, 50, 50)]
    public void Construcao_AtributoForaDoRange_LancaExcecao(
        int passe, int finalizacao, int drible, int cruzamento, int chuteDeLonge, int cabeceio)
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() =>
            new AtributosTecnicos(passe, finalizacao, drible, cruzamento, chuteDeLonge, cabeceio));

        Assert.Contains("Deve estar entre 1 e 99", ex.Message);
    }
}

public class AtributosFisicosTests
{
    [Fact]
    public void Construcao_AtributosValidos_Ok()
    {
        var attr = new AtributosFisicos(50, 60, 70, 80);

        Assert.Equal(50, attr.Velocidade);
        Assert.Equal(60, attr.Forca);
        Assert.Equal(70, attr.Resistencia);
        Assert.Equal(80, attr.Agilidade);
    }

    [Theory]
    [InlineData(0, 50, 50, 50)]
    [InlineData(100, 50, 50, 50)]
    [InlineData(50, -5, 50, 50)]
    public void Construcao_AtributoForaDoRange_LancaExcecao(
        int velocidade, int forca, int resistencia, int agilidade)
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() =>
            new AtributosFisicos(velocidade, forca, resistencia, agilidade));

        Assert.Contains("Deve estar entre 1 e 99", ex.Message);
    }
}

public class AtributosMentaisTests
{
    [Fact]
    public void Construcao_AtributosValidos_Ok()
    {
        var attr = new AtributosMentais(50, 60, 70, 80);

        Assert.Equal(50, attr.Decisao);
        Assert.Equal(60, attr.Posicionamento);
        Assert.Equal(70, attr.Lideranca);
        Assert.Equal(80, attr.Agressividade);
    }

    [Theory]
    [InlineData(0, 50, 50, 50)]
    [InlineData(100, 50, 50, 50)]
    [InlineData(50, 200, 50, 50)]
    public void Construcao_AtributoForaDoRange_LancaExcecao(
        int decisao, int posicionamento, int lideranca, int agressividade)
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() =>
            new AtributosMentais(decisao, posicionamento, lideranca, agressividade));

        Assert.Contains("Deve estar entre 1 e 99", ex.Message);
    }
}
