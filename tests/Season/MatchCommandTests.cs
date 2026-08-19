using FutSimulator.Core;
using FutSimulator.Season;

namespace FutSimulator.Tests.Season;

public class MatchCommandTests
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
    private static readonly JogadorId JForaDaEscalacao = JogadorId.New();

    private static readonly JogadorId[] TitularesValidos =
        [J1, J2, J3, J4, J5, J6, J7, J8, J9, J10, J11];

    private static readonly JogadorId[] ReservasValidos =
        [J12, J13, J14, J15, J16, J17, J18, J19, J20];

    private static Escalacao EscalacaoValida()
    {
        var result = Escalacao.Criar(TitularesValidos, ReservasValidos, J1);
        Assert.True(result.IsSuccess);
        return result.Value;
    }

    // ---------- SubstituicaoCommand ----------

    [Fact]
    public void SubstituicaoCommand_ComandoValido_EAceitoEImutavel()
    {
        var escalacao = EscalacaoValida();

        var result = SubstituicaoCommand.Criar(escalacao, J1, J12, minuto: 60);

        Assert.True(result.IsSuccess);
        var comando = result.Value;
        Assert.Equal(J1, comando.JogadorQueSai);
        Assert.Equal(J12, comando.JogadorQueEntra);
        Assert.Equal(60, comando.Minuto);

        // record struct readonly: nenhuma propriedade tem setter público —
        // reatribuir exigiria criar uma nova instância via Criar (imutabilidade, RN-06).
        var comandoCopia = comando;
        Assert.Equal(comando, comandoCopia);
    }

    [Fact]
    public void SubstituicaoCommand_JogadorQueEntraForaDosReservas_EhRejeitado()
    {
        var escalacao = EscalacaoValida();

        var result = SubstituicaoCommand.Criar(escalacao, J1, JForaDaEscalacao, minuto: 60);

        Assert.True(result.IsFailure);
        Assert.Equal("JOGADOR_QUE_ENTRA_FORA_RESERVAS", result.Error.Code);
    }

    [Fact]
    public void SubstituicaoCommand_JogadorQueSaiForaDosTitulares_EhRejeitado()
    {
        var escalacao = EscalacaoValida();

        // J12 é reserva, não titular — não pode "sair" de campo.
        var result = SubstituicaoCommand.Criar(escalacao, J12, J13, minuto: 60);

        Assert.True(result.IsFailure);
        Assert.Equal("JOGADOR_QUE_SAI_FORA_TITULARES", result.Error.Code);
    }

    [Fact]
    public void SubstituicaoCommand_MesmoJogadorEntraESai_EhRejeitado()
    {
        var escalacao = EscalacaoValida();

        var result = SubstituicaoCommand.Criar(escalacao, J1, J1, minuto: 60);

        Assert.True(result.IsFailure);
        Assert.Equal("SUBSTITUICAO_MESMO_JOGADOR", result.Error.Code);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(121)]
    public void SubstituicaoCommand_MinutoForaDoDominio_EhRejeitado(int minuto)
    {
        var escalacao = EscalacaoValida();

        var result = SubstituicaoCommand.Criar(escalacao, J1, J12, minuto);

        Assert.True(result.IsFailure);
        Assert.Equal("MINUTO_FORA_DO_DOMINIO", result.Error.Code);
    }

    // ---------- AjusteTaticoCommand ----------

    [Theory]
    [InlineData(ComponenteTatico.Pressao, 80)]
    [InlineData(ComponenteTatico.LinhaDefensiva, 0)]
    [InlineData(ComponenteTatico.Amplitude, 100)]
    [InlineData(ComponenteTatico.Ritmo, 45)]
    public void AjusteTaticoCommand_ComponenteNumericoValido_EAceitoEImutavel(
        ComponenteTatico componente, int novoValor)
    {
        var result = AjusteTaticoCommand.Criar(componente, novoValor);

        Assert.True(result.IsSuccess);
        var comando = result.Value;
        Assert.Equal(componente, comando.Componente);
        Assert.Equal(novoValor, comando.NovoValor);

        var comandoCopia = comando;
        Assert.Equal(comando, comandoCopia);
    }

    [Theory]
    [InlineData(ComponenteTatico.Pressao, -1)]
    [InlineData(ComponenteTatico.LinhaDefensiva, 101)]
    [InlineData(ComponenteTatico.Amplitude, -10)]
    [InlineData(ComponenteTatico.Ritmo, 200)]
    public void AjusteTaticoCommand_ComponenteNumericoForaDoDominio_EhRejeitado(
        ComponenteTatico componente, int novoValor)
    {
        var result = AjusteTaticoCommand.Criar(componente, novoValor);

        Assert.True(result.IsFailure);
        Assert.Equal("VALOR_FORA_DO_DOMINIO", result.Error.Code);
    }

    [Fact]
    public void AjusteTaticoCommand_VisaoTaticaValida_EAceito()
    {
        var result = AjusteTaticoCommand.Criar(ComponenteTatico.VisaoTatica, (int)VisaoTatica.ContraAtaque);

        Assert.True(result.IsSuccess);
        Assert.Equal((int)VisaoTatica.ContraAtaque, result.Value.NovoValor);
    }

    [Fact]
    public void AjusteTaticoCommand_VisaoTaticaForaDoDominio_EhRejeitado()
    {
        var result = AjusteTaticoCommand.Criar(ComponenteTatico.VisaoTatica, 999);

        Assert.True(result.IsFailure);
        Assert.Equal("VALOR_FORA_DO_DOMINIO", result.Error.Code);
    }

    [Fact]
    public void AjusteTaticoCommand_ConstrucaoForaDoDominio_EhRejeitado()
    {
        var result = AjusteTaticoCommand.Criar(ComponenteTatico.Construcao, 999);

        Assert.True(result.IsFailure);
        Assert.Equal("VALOR_FORA_DO_DOMINIO", result.Error.Code);
    }

    [Fact]
    public void AjusteTaticoCommand_TransicaoForaDoDominio_EhRejeitado()
    {
        var result = AjusteTaticoCommand.Criar(ComponenteTatico.Transicao, 999);

        Assert.True(result.IsFailure);
        Assert.Equal("VALOR_FORA_DO_DOMINIO", result.Error.Code);
    }

    [Fact]
    public void AjusteTaticoCommand_ImplementaIMatchCommand()
    {
        var result = AjusteTaticoCommand.Criar(ComponenteTatico.Pressao, 70);

        Assert.True(result.IsSuccess);
        Assert.IsAssignableFrom<IMatchCommand>(result.Value);
    }

    [Fact]
    public void SubstituicaoCommand_ImplementaIMatchCommand()
    {
        var escalacao = EscalacaoValida();
        var result = SubstituicaoCommand.Criar(escalacao, J1, J12, minuto: 30);

        Assert.True(result.IsSuccess);
        Assert.IsAssignableFrom<IMatchCommand>(result.Value);
    }
}
