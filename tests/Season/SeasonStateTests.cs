using FutSimulator.Season;

namespace FutSimulator.Tests.Season;

public class SeasonStateTests
{
    [Fact]
    public void CriarSeason_EstadoInicial_DraftPendente()
    {
        var temporada = new Temporada(seed: 42);

        Assert.Equal(SeasonState.DraftPendente, temporada.Estado);
    }

    [Fact]
    public void CriarSeason_ExpoePropriedadesCorretamente()
    {
        const ulong seedEsperada = 12345;
        var temporada = new Temporada(seed: seedEsperada);

        Assert.NotEqual(default, temporada.Id);
        Assert.Equal(seedEsperada, temporada.Seed);
        Assert.Equal(SeasonState.DraftPendente, temporada.Estado);
        Assert.Equal(default, temporada.DataDeCriacao);
    }

    [Fact]
    public void AvancarParaEmAndamento_QuandoDraftPendente_TransicionaComSucesso()
    {
        var temporada = new Temporada(seed: 42);

        var result = temporada.AvancarParaEmAndamento();

        Assert.True(result.IsSuccess);
        Assert.Equal(SeasonState.EmAndamento, result.Value.Estado);
    }

    [Fact]
    public void AvancarParaEmAndamento_QuandoEmAndamento_RetornaFailure()
    {
        var temporada = new Temporada(seed: 42);
        temporada.AvancarParaEmAndamento();

        var result = temporada.AvancarParaEmAndamento();

        Assert.True(result.IsFailure);
        Assert.Equal("SEASON_INVALID_TRANSITION", result.Error.Code);
    }

    [Fact]
    public void AvancarParaEmAndamento_QuandoEncerrada_RetornaFailure()
    {
        var temporada = new Temporada(seed: 42);
        temporada.AvancarParaEmAndamento();
        temporada.Encerrar();

        var result = temporada.AvancarParaEmAndamento();

        Assert.True(result.IsFailure);
        Assert.Equal("SEASON_INVALID_TRANSITION", result.Error.Code);
    }

    [Fact]
    public void Encerrar_QuandoDraftPendente_RetornaFailure()
    {
        var temporada = new Temporada(seed: 42);

        var result = temporada.Encerrar();

        Assert.True(result.IsFailure);
        Assert.Equal("SEASON_INVALID_TRANSITION", result.Error.Code);
    }

    [Fact]
    public void Encerrar_QuandoEmAndamento_TransicionaComSucesso()
    {
        var temporada = new Temporada(seed: 42);
        temporada.AvancarParaEmAndamento();

        var result = temporada.Encerrar();

        Assert.True(result.IsSuccess);
        Assert.Equal(SeasonState.Encerrada, result.Value.Estado);
    }

    [Fact]
    public void Encerrar_QuandoEncerrada_RetornaFailure()
    {
        var temporada = new Temporada(seed: 42);
        temporada.AvancarParaEmAndamento();
        temporada.Encerrar();

        var result = temporada.Encerrar();

        Assert.True(result.IsFailure);
        Assert.Equal("SEASON_INVALID_TRANSITION", result.Error.Code);
    }

    [Fact]
    public void NaoPermitePularParaEncerrada_SemPassarPorEmAndamento()
    {
        var temporada = new Temporada(seed: 42);

        var result = temporada.Encerrar();

        Assert.True(result.IsFailure);
        Assert.Equal(SeasonState.DraftPendente, temporada.Estado);
    }

    [Fact]
    public void CicloCompleto_TransicionaCorretamente()
    {
        var temporada = new Temporada(seed: 99);

        Assert.Equal(SeasonState.DraftPendente, temporada.Estado);

        var r1 = temporada.AvancarParaEmAndamento();
        Assert.True(r1.IsSuccess);
        Assert.Equal(SeasonState.EmAndamento, temporada.Estado);

        var r2 = temporada.Encerrar();
        Assert.True(r2.IsSuccess);
        Assert.Equal(SeasonState.Encerrada, temporada.Estado);
    }

    [Fact]
    public void TemporadaId_DoisIdsDiferentes_SaoDiferentes()
    {
        var s1 = new Temporada(seed: 1);
        var s2 = new Temporada(seed: 2);

        Assert.NotEqual(s1.Id, s2.Id);
    }

    [Fact]
    public void TemporadaId_PropriedadeValue_RetornaGuid()
    {
        var id = TemporadaId.New();

        Assert.NotEqual(default, id.Value);
    }

    [Fact]
    public void CriarDuasTemporadas_MesmoSeed_AmbasCriadasComSucesso()
    {
        var t1 = new Temporada(seed: 42);
        var t2 = new Temporada(seed: 42);

        Assert.NotEqual(default, t1.Id);
        Assert.NotEqual(default, t2.Id);
        Assert.NotEqual(t1.Id, t2.Id);
        Assert.Equal(t1.Seed, t2.Seed);
        Assert.Equal(SeasonState.DraftPendente, t1.Estado);
        Assert.Equal(SeasonState.DraftPendente, t2.Estado);
    }
}
