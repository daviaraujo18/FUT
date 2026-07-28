using FutSimulator.Core;
using FutSimulator.Season;
using FutSimulator.World;

namespace FutSimulator.Tests.Season;

public class FormacaoSlotsTests
{
    [Fact]
    public void Formacao_Tem20Slots()
    {
        var formacao = Formacao.Criar("4-4-2").Value;

        Assert.Equal(20, formacao.Slots.Count);
    }

    [Fact]
    public void Formacao_11Titulares_e_9Reservas()
    {
        var formacao = Formacao.Criar("4-4-2").Value;
        var titulares = formacao.Slots.Where(s => s.Tipo == TipoSlot.Titular).ToList();
        var reservas = formacao.Slots.Where(s => s.Tipo == TipoSlot.Reserva).ToList();

        Assert.Equal(11, titulares.Count);
        Assert.Equal(9, reservas.Count);
    }

    [Fact]
    public void Formacao_SlotsIndicesDe0a19()
    {
        var formacao = Formacao.Criar("4-4-2").Value;
        var indices = formacao.Slots.Select(s => s.Indice).OrderBy(i => i).ToList();

        Assert.Equal(20, indices.Count);
        Assert.Equal(0, indices[0]);
        Assert.Equal(19, indices[19]);
        Assert.Equal(indices.Distinct().Count(), indices.Count);
    }

    [Fact]
    public void Formacao_TitularesIndices0a10()
    {
        var formacao = Formacao.Criar("4-4-2").Value;
        var titulares = formacao.Slots.Where(s => s.Tipo == TipoSlot.Titular).ToList();

        Assert.All(titulares, s => Assert.InRange(s.Indice, 0, 10));
    }

    [Fact]
    public void Formacao_ReservasIndices11a19()
    {
        var formacao = Formacao.Criar("4-4-2").Value;
        var reservas = formacao.Slots.Where(s => s.Tipo == TipoSlot.Reserva).ToList();

        Assert.All(reservas, s => Assert.InRange(s.Indice, 11, 19));
    }

    [Fact]
    public void ObterSlots_TodasFormacoes_Retorna20Slots()
    {
        var formacoes = new[] { "4-4-2", "4-3-3", "3-5-2", "4-2-3-1", "4-1-4-1" };

        foreach (var nome in formacoes)
        {
            var result = FormacaoHelper.ObterSlots(Formacao.Criar(nome).Value);

            Assert.True(result.IsSuccess, $"Formação {nome} deveria ser reconhecida.");
            Assert.Equal(20, result.Value.Count);
        }
    }

    [Fact]
    public void ObterSlots_FormacaoInvalida_RetornaFailure()
    {
        var result = FormacaoHelper.ObterSlots(new Formacao());

        Assert.True(result.IsFailure);
        Assert.Equal("FORMACAO_NAO_RECONHECIDA", result.Error.Code);
    }

    [Fact]
    public void ObterSlots_FormacaoNomeVazio_RetornaFailure()
    {
        var result = FormacaoHelper.ObterSlots(new Formacao());

        Assert.True(result.IsFailure);
    }

    [Fact]
    public void ObterSlots_FormacaoDefault_RetornaFailure()
    {
        var result = FormacaoHelper.ObterSlots(new Formacao());

        Assert.True(result.IsFailure);
    }

    [Fact]
    public void ObterSlots_StringOverload_Retorna20Slots()
    {
        var result = FormacaoHelper.ObterSlots("4-4-2");

        Assert.True(result.IsSuccess);
        Assert.Equal(20, result.Value.Count);
    }

    [Fact]
    public void Formacao_Slots_PrimeiroETitular_Goleiro()
    {
        var formacao = Formacao.Criar("4-4-2").Value;

        Assert.Equal(TipoSlot.Titular, formacao.Slots[0].Tipo);
        Assert.Equal(Posicao.Goleiro, formacao.Slots[0].Posicao);
        Assert.Equal(0, formacao.Slots[0].Indice);
    }

    [Fact]
    public void Formacao_Slots_UltimoEReserva()
    {
        var formacao = Formacao.Criar("4-4-2").Value;

        Assert.Equal(TipoSlot.Reserva, formacao.Slots[19].Tipo);
        Assert.Equal(19, formacao.Slots[19].Indice);
    }

    [Fact]
    public void CompatibilidadePosicional_MesmaPosicao_Compativel()
    {
        Assert.True(CompatibilidadePosicional.SaoCompativeis(Posicao.Goleiro, Posicao.Goleiro));
        Assert.True(CompatibilidadePosicional.SaoCompativeis(Posicao.Zagueiro, Posicao.Zagueiro));
        Assert.True(CompatibilidadePosicional.SaoCompativeis(Posicao.CentroAvante, Posicao.CentroAvante));
    }

    [Fact]
    public void CompatibilidadePosicional_GoleiroSoCompativelComGoleiro()
    {
        Assert.False(CompatibilidadePosicional.SaoCompativeis(Posicao.Goleiro, Posicao.Zagueiro));
        Assert.False(CompatibilidadePosicional.SaoCompativeis(Posicao.Goleiro, Posicao.CentroAvante));
        Assert.False(CompatibilidadePosicional.SaoCompativeis(Posicao.Goleiro, Posicao.Meia));
    }

    [Fact]
    public void CompatibilidadePosicional_ZagueiroCompativelComLaterais()
    {
        Assert.True(CompatibilidadePosicional.SaoCompativeis(Posicao.Zagueiro, Posicao.LateralDireito));
        Assert.True(CompatibilidadePosicional.SaoCompativeis(Posicao.Zagueiro, Posicao.LateralEsquerdo));
    }

    [Fact]
    public void CompatibilidadePosicional_LateraisCompativeisComZagueiro()
    {
        Assert.True(CompatibilidadePosicional.SaoCompativeis(Posicao.LateralDireito, Posicao.Zagueiro));
        Assert.True(CompatibilidadePosicional.SaoCompativeis(Posicao.LateralEsquerdo, Posicao.Zagueiro));
    }

    [Fact]
    public void CompatibilidadePosicional_LateraisCompativeisEntreSi()
    {
        Assert.True(CompatibilidadePosicional.SaoCompativeis(Posicao.LateralDireito, Posicao.LateralEsquerdo));
        Assert.True(CompatibilidadePosicional.SaoCompativeis(Posicao.LateralEsquerdo, Posicao.LateralDireito));
    }

    [Fact]
    public void CompatibilidadePosicional_MeiaCompativelComVolanteMeiaAtacante()
    {
        Assert.True(CompatibilidadePosicional.SaoCompativeis(Posicao.Meia, Posicao.VolanteDefensivo));
        Assert.True(CompatibilidadePosicional.SaoCompativeis(Posicao.Meia, Posicao.MeiaAtacante));
    }

    [Fact]
    public void CompatibilidadePosicional_MeiaAtacanteCompativelComPontasECA()
    {
        Assert.True(CompatibilidadePosicional.SaoCompativeis(Posicao.MeiaAtacante, Posicao.PontaDireita));
        Assert.True(CompatibilidadePosicional.SaoCompativeis(Posicao.MeiaAtacante, Posicao.PontaEsquerda));
        Assert.True(CompatibilidadePosicional.SaoCompativeis(Posicao.MeiaAtacante, Posicao.CentroAvante));
    }

    [Fact]
    public void CompatibilidadePosicional_PontasCompativeisEntreSiECA()
    {
        Assert.True(CompatibilidadePosicional.SaoCompativeis(Posicao.PontaDireita, Posicao.PontaEsquerda));
        Assert.True(CompatibilidadePosicional.SaoCompativeis(Posicao.PontaDireita, Posicao.CentroAvante));
        Assert.True(CompatibilidadePosicional.SaoCompativeis(Posicao.PontaEsquerda, Posicao.PontaDireita));
        Assert.True(CompatibilidadePosicional.SaoCompativeis(Posicao.PontaEsquerda, Posicao.CentroAvante));
    }

    [Fact]
    public void CompatibilidadePosicional_CACompativelComMeiaAtacanteEPontas()
    {
        Assert.True(CompatibilidadePosicional.SaoCompativeis(Posicao.CentroAvante, Posicao.MeiaAtacante));
        Assert.True(CompatibilidadePosicional.SaoCompativeis(Posicao.CentroAvante, Posicao.PontaDireita));
        Assert.True(CompatibilidadePosicional.SaoCompativeis(Posicao.CentroAvante, Posicao.PontaEsquerda));
    }

    [Fact]
    public void CompatibilidadePosicional_ParesIncompativeis()
    {
        Assert.False(CompatibilidadePosicional.SaoCompativeis(Posicao.Goleiro, Posicao.CentroAvante));
        Assert.False(CompatibilidadePosicional.SaoCompativeis(Posicao.Zagueiro, Posicao.CentroAvante));
        Assert.False(CompatibilidadePosicional.SaoCompativeis(Posicao.CentroAvante, Posicao.Zagueiro));
        Assert.False(CompatibilidadePosicional.SaoCompativeis(Posicao.LateralDireito, Posicao.CentroAvante));
        Assert.False(CompatibilidadePosicional.SaoCompativeis(Posicao.Meia, Posicao.Goleiro));
    }

    [Fact]
    public void FormacaoValidator_ValidarCompatibilidadePosicional_DelegaParaTabela()
    {
        var validator = new FormacaoValidator();

        Assert.True(validator.ValidarCompatibilidadePosicional(Posicao.Zagueiro, Posicao.LateralDireito));
        Assert.False(validator.ValidarCompatibilidadePosicional(Posicao.Goleiro, Posicao.CentroAvante));
    }

    [Fact]
    public void Formacao_ComSlots_FormacoesTemPosicoesEsperadas()
    {
        var f442 = Formacao.Criar("4-4-2").Value;
        Assert.Equal(Posicao.Goleiro, f442.Slots[0].Posicao);
        Assert.Equal(Posicao.CentroAvante, f442.Slots[10].Posicao);
        Assert.Equal(Posicao.Goleiro, f442.Slots[11].Posicao);

        var f433 = Formacao.Criar("4-3-3").Value;
        Assert.Equal(Posicao.Goleiro, f433.Slots[0].Posicao);
        Assert.Equal(Posicao.PontaEsquerda, f433.Slots[10].Posicao);

        var f352 = Formacao.Criar("3-5-2").Value;
        Assert.Equal(Posicao.Goleiro, f352.Slots[0].Posicao);
        Assert.Equal(Posicao.Zagueiro, f352.Slots[1].Posicao);
        Assert.Equal(Posicao.CentroAvante, f352.Slots[10].Posicao);

        var f4231 = Formacao.Criar("4-2-3-1").Value;
        Assert.Equal(Posicao.VolanteDefensivo, f4231.Slots[5].Posicao);
        Assert.Equal(Posicao.CentroAvante, f4231.Slots[10].Posicao);

        var f4141 = Formacao.Criar("4-1-4-1").Value;
        Assert.Equal(Posicao.VolanteDefensivo, f4141.Slots[5].Posicao);
        Assert.Equal(Posicao.CentroAvante, f4141.Slots[10].Posicao);
    }

    [Fact]
    public void Criar_FormacaoNomeInvalido_RetornaFailure()
    {
        var result = Formacao.Criar("invalida");

        Assert.True(result.IsFailure);
        Assert.Equal("FORMACAO_NAO_RECONHECIDA", result.Error.Code);
    }
}
