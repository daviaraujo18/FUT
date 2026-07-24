using FutSimulator.Season;

namespace FutSimulator.Tests.Season;

public class TeamIdentityTests
{
    [Fact]
    public void Default_ValoresEquilibrados()
    {
        var ti = TeamIdentity.Default;

        Assert.Equal(VisaoTatica.Equilibrada, ti.VisaoTatica);
        Assert.Equal(50, ti.Pressao);
        Assert.Equal(50, ti.LinhaDefensiva);
        Assert.Equal(50, ti.Amplitude);
        Assert.Equal(50, ti.Ritmo);
        Assert.Equal(Construcao.Mista, ti.Construcao);
        Assert.Equal(Transicao.Equilibrada, ti.Transicao);
        Assert.Empty(ti.FuncoesIndividuais);
    }

    [Fact]
    public void Criar_ValoresCustomizados()
    {
        var ti = TeamIdentity.Criar(
            VisaoTatica.Ofensiva,
            pressao: 80,
            linhaDefensiva: 70,
            amplitude: 90,
            ritmo: 85,
            construcao: Construcao.Curta,
            transicao: Transicao.Rapida);

        Assert.Equal(VisaoTatica.Ofensiva, ti.VisaoTatica);
        Assert.Equal(80, ti.Pressao);
        Assert.Equal(70, ti.LinhaDefensiva);
        Assert.Equal(90, ti.Amplitude);
        Assert.Equal(85, ti.Ritmo);
        Assert.Equal(Construcao.Curta, ti.Construcao);
        Assert.Equal(Transicao.Rapida, ti.Transicao);
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(150, 100)]
    [InlineData(0, 0)]
    [InlineData(100, 100)]
    [InlineData(50, 50)]
    public void Pressao_Clamping(int input, int esperado)
    {
        var ti = TeamIdentity.Criar(VisaoTatica.Equilibrada, pressao: input);

        Assert.Equal(esperado, ti.Pressao);
    }

    [Theory]
    [InlineData(-30, 0)]
    [InlineData(200, 100)]
    [InlineData(0, 0)]
    [InlineData(100, 100)]
    public void LinhaDefensiva_Clamping(int input, int esperado)
    {
        var ti = TeamIdentity.Criar(VisaoTatica.Equilibrada, linhaDefensiva: input);

        Assert.Equal(esperado, ti.LinhaDefensiva);
    }

    [Theory]
    [InlineData(-50, 0)]
    [InlineData(120, 100)]
    [InlineData(30, 30)]
    public void Amplitude_Clamping(int input, int esperado)
    {
        var ti = TeamIdentity.Criar(VisaoTatica.Equilibrada, amplitude: input);

        Assert.Equal(esperado, ti.Amplitude);
    }

    [Theory]
    [InlineData(-99, 0)]
    [InlineData(999, 100)]
    [InlineData(75, 75)]
    public void Ritmo_Clamping(int input, int esperado)
    {
        var ti = TeamIdentity.Criar(VisaoTatica.Equilibrada, ritmo: input);

        Assert.Equal(esperado, ti.Ritmo);
    }

    [Fact]
    public void ComFuncoesIndividuais()
    {
        var funcoes = new Dictionary<int, FuncaoIndividual>
        {
            { 1, FuncaoIndividual.ApoioOfensivo },
            { 5, FuncaoIndividual.Contencao }
        };

        var ti = TeamIdentity.Criar(
            VisaoTatica.Defensiva,
            funcoesIndividuais: funcoes);

        Assert.Equal(FuncaoIndividual.ApoioOfensivo, ti.FuncoesIndividuais[1]);
        Assert.Equal(FuncaoIndividual.Contencao, ti.FuncoesIndividuais[5]);
        Assert.Equal(2, ti.FuncoesIndividuais.Count);
    }

    [Fact]
    public void TeamIdentity_Equality_SameValues_AreEqual()
    {
        var a = TeamIdentity.Criar(VisaoTatica.Ofensiva, pressao: 70);
        var b = TeamIdentity.Criar(VisaoTatica.Ofensiva, pressao: 70);

        Assert.Equal(a, b);
    }

    [Fact]
    public void TeamIdentity_Equality_DifferentValues_AreNotEqual()
    {
        var a = TeamIdentity.Criar(VisaoTatica.Ofensiva);
        var b = TeamIdentity.Criar(VisaoTatica.Defensiva);

        Assert.NotEqual(a, b);
    }

    [Fact]
    public void VisaoTatica_TodosOsValores()
    {
        Assert.Equal(0, (int)VisaoTatica.Equilibrada);
        Assert.Equal(1, (int)VisaoTatica.Ofensiva);
        Assert.Equal(2, (int)VisaoTatica.Defensiva);
        Assert.Equal(3, (int)VisaoTatica.ContraAtaque);
        Assert.Equal(4, (int)VisaoTatica.PosseBola);
    }

    [Fact]
    public void Construcao_TodosOsValores()
    {
        Assert.Equal(0, (int)Construcao.Curta);
        Assert.Equal(1, (int)Construcao.Longa);
        Assert.Equal(2, (int)Construcao.Mista);
        Assert.Equal(3, (int)Construcao.LancamentoDireto);
    }

    [Fact]
    public void Transicao_TodosOsValores()
    {
        Assert.Equal(0, (int)Transicao.Rapida);
        Assert.Equal(1, (int)Transicao.Equilibrada);
        Assert.Equal(2, (int)Transicao.Controlada);
    }
}
