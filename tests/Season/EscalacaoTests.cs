using FutSimulator.Core;
using FutSimulator.Season;
using FutSimulator.World;

namespace FutSimulator.Tests.Season;

public class EscalacaoTests
{
    private static readonly JogadorId J1 = JogadorId.New();
    private static readonly JogadorId J2 = JogadorId.New();
    private static readonly JogadorId J3 = JogadorId.New();
    private static readonly JogadorId J4 = JogadorId.New();
    private static readonly JogadorId J5 = JogadorId.New();
    private static readonly JogadorId J6 = JogadorId.New();
    private static readonly JogadorId J7 = JogadorId.New();
    private static readonly JogadorId J8 = JogadorId.New();
    private static readonly JogadorId J9 = JogadorId.New();
    private static readonly JogadorId J10 = JogadorId.New();
    private static readonly JogadorId J11 = JogadorId.New();
    private static readonly JogadorId J12 = JogadorId.New();
    private static readonly JogadorId J13 = JogadorId.New();
    private static readonly JogadorId J14 = JogadorId.New();
    private static readonly JogadorId J15 = JogadorId.New();
    private static readonly JogadorId J16 = JogadorId.New();
    private static readonly JogadorId J17 = JogadorId.New();
    private static readonly JogadorId J18 = JogadorId.New();
    private static readonly JogadorId J19 = JogadorId.New();
    private static readonly JogadorId J20 = JogadorId.New();

    private static readonly JogadorId[] TitularesValidos =
        [J1, J2, J3, J4, J5, J6, J7, J8, J9, J10, J11];

    private static readonly JogadorId[] ReservasValidos =
        [J12, J13, J14, J15, J16, J17, J18, J19, J20];

    [Fact]
    public void Criar_EscalacaoValida_RetornaSuccess()
    {
        var result = Escalacao.Criar(TitularesValidos, ReservasValidos, J1);

        Assert.True(result.IsSuccess);
        Assert.Equal(J1, result.Value.Capitao);
    }

    [Fact]
    public void Criar_ComCobradores_RetornaSuccess()
    {
        var result = Escalacao.Criar(TitularesValidos, ReservasValidos, J1,
            cobradorPenalti: J2, cobradorFaltas: J3, cobradorEscanteios: J12);

        Assert.True(result.IsSuccess);
        Assert.Equal(J2, result.Value.CobradorPenalti);
        Assert.Equal(J3, result.Value.CobradorFaltas);
        Assert.Equal(J12, result.Value.CobradorEscanteios);
    }

    [Fact]
    public void Criar_TitularesNulo_RetornaFailure()
    {
        var result = Escalacao.Criar(null!, ReservasValidos, J1);

        Assert.True(result.IsFailure);
        Assert.Equal("TITULARES_INVALIDOS", result.Error.Code);
    }

    [Fact]
    public void Criar_Titulares10_RetornaFailure()
    {
        var dez = TitularesValidos.Take(10).ToArray();
        var result = Escalacao.Criar(dez, ReservasValidos, J1);

        Assert.True(result.IsFailure);
        Assert.Equal("TITULARES_INVALIDOS", result.Error.Code);
    }

    [Fact]
    public void Criar_Reservas8_RetornaFailure()
    {
        var oito = ReservasValidos.Take(8).ToArray();
        var result = Escalacao.Criar(TitularesValidos, oito, J1);

        Assert.True(result.IsFailure);
        Assert.Equal("RESERVAS_INVALIDAS", result.Error.Code);
    }

    [Fact]
    public void Criar_TitularComIdDefault_RetornaFailure()
    {
        var titulares = (JogadorId[])TitularesValidos.Clone();
        titulares[5] = default;
        var result = Escalacao.Criar(titulares, ReservasValidos, J1);

        Assert.True(result.IsFailure);
        Assert.Equal("TITULAR_DEFAULT", result.Error.Code);
    }

    [Fact]
    public void Criar_ReservaComIdDefault_RetornaFailure()
    {
        var reservas = (JogadorId[])ReservasValidos.Clone();
        reservas[3] = default;
        var result = Escalacao.Criar(TitularesValidos, reservas, J1);

        Assert.True(result.IsFailure);
        Assert.Equal("RESERVA_DEFAULT", result.Error.Code);
    }

    [Fact]
    public void Criar_CapitaoDefault_RetornaFailure()
    {
        var result = Escalacao.Criar(TitularesValidos, ReservasValidos, default);

        Assert.True(result.IsFailure);
        Assert.Equal("CAPITAO_DEFAULT", result.Error.Code);
    }

    [Fact]
    public void Criar_CapitaoForaDosTitulares_RetornaFailure()
    {
        var result = Escalacao.Criar(TitularesValidos, ReservasValidos, J12);

        Assert.True(result.IsFailure);
        Assert.Equal("CAPITAO_NAO_TITULAR", result.Error.Code);
    }

    [Fact]
    public void Criar_JogadorRepetidoTitularEReserva_RetornaFailure()
    {
        var reservas = (JogadorId[])ReservasValidos.Clone();
        reservas[0] = J1;
        var result = Escalacao.Criar(TitularesValidos, reservas, J2);

        Assert.True(result.IsFailure);
        Assert.Equal("JOGADOR_REPETIDO", result.Error.Code);
    }

    [Fact]
    public void Criar_CobradorPenaltiForaDaEscalacao_RetornaFailure()
    {
        var fora = JogadorId.New();
        var result = Escalacao.Criar(TitularesValidos, ReservasValidos, J1,
            cobradorPenalti: fora);

        Assert.True(result.IsFailure);
        Assert.Equal("COBRADOR_PENALTI_FORA_ESCALACAO", result.Error.Code);
    }

    [Fact]
    public void Criar_CobradorFaltasForaDaEscalacao_RetornaFailure()
    {
        var fora = JogadorId.New();
        var result = Escalacao.Criar(TitularesValidos, ReservasValidos, J1,
            cobradorFaltas: fora);

        Assert.True(result.IsFailure);
        Assert.Equal("COBRADOR_FALTAS_FORA_ESCALACAO", result.Error.Code);
    }

    [Fact]
    public void Criar_CobradorEscanteiosForaDaEscalacao_RetornaFailure()
    {
        var fora = JogadorId.New();
        var result = Escalacao.Criar(TitularesValidos, ReservasValidos, J1,
            cobradorEscanteios: fora);

        Assert.True(result.IsFailure);
        Assert.Equal("COBRADOR_ESCANTEIOS_FORA_ESCALACAO", result.Error.Code);
    }
}
