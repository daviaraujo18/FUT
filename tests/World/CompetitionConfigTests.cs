using FutSimulator.World;

namespace FutSimulator.Tests.World;

public class CompetitionConfigTests
{
    [Fact]
    public void Construcao_ConfigValida_PropriedadesCorretas()
    {
        var kr = new KnockoutRules(true, true, false);
        var config = new CompetitionConfig(
            "Brasileirao", FormatoCompeticao.PontosCorridos, 38, 20,
            new List<string> { "vitorias", "saldoDeGols" }, kr, 0);

        Assert.Equal("Brasileirao", config.Nome);
        Assert.Equal(FormatoCompeticao.PontosCorridos, config.Formato);
        Assert.Equal(38, config.NumeroRodadas);
        Assert.Equal(20, config.NumeroParticipantes);
        Assert.Equal(kr, config.KnockoutRules);
    }

    [Fact]
    public void GolForaDesempata_DeveSerFalseNoMVP()
    {
        var kr = new KnockoutRules(true, true, false);

        Assert.False(kr.GolForaDesempata);
    }
}
