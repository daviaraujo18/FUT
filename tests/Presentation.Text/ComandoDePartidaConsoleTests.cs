using FutSimulator.Core;
using FutSimulator.Draft;
using FutSimulator.Presentation.Text;
using FutSimulator.Season;
using Xunit;

namespace FutSimulator.Tests.Presentation.Text;

/// <summary>
/// Tarefa 10.14 (RF-17 estrutural) — captura de <see cref="IMatchCommand"/>
/// via console (<see cref="ComandoDePartidaConsole"/>): comando inválido é
/// rejeitado com nova tentativa, comando válido é aceito e exibe a mensagem
/// de "aguardando Sprint 11", e nenhuma exceção ocorre mesmo sem nenhuma
/// partida em exibição (a captura depende apenas da <see cref="Escalacao"/>).
/// </summary>
public class ComandoDePartidaConsoleTests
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

    private static Escalacao EscalacaoValida()
    {
        var result = Escalacao.Criar(TitularesValidos, ReservasValidos, J1);
        Assert.True(result.IsSuccess);
        return result.Value;
    }

    private sealed class FilaDeComandosFake : IUserInputStub
    {
        private readonly Queue<int> _fila;

        public FilaDeComandosFake(IEnumerable<int> comandos)
        {
            _fila = new Queue<int>(comandos);
        }

        public int EscolherIndice(int indiceMin, int indiceMax)
        {
            if (_fila.Count == 0)
            {
                throw new InvalidOperationException("Fila de comandos fake esgotada durante o teste.");
            }

            return _fila.Dequeue();
        }
    }

    [Fact]
    public void OferecerCapturaDeComando_UsuarioOptaPorNaoRegistrar_RetornaNull()
    {
        var escalacao = EscalacaoValida();
        var userInput = new FilaDeComandosFake([0]);
        var saida = new StringWriter();

        var comando = ComandoDePartidaConsole.OferecerCapturaDeComando(escalacao, userInput, saida);

        Assert.Null(comando);
        Assert.DoesNotContain("Comando registrado", saida.ToString());
    }

    [Fact]
    public void OferecerCapturaDeComando_SubstituicaoValida_EAceitaEExibeMensagemDeSprint11()
    {
        var escalacao = EscalacaoValida();
        // [1]=substituicao, indice 0 dos titulares (J1), indice 0 dos reservas (J12), minuto 60.
        var userInput = new FilaDeComandosFake([1, 0, 0, 60]);
        var saida = new StringWriter();

        var comando = ComandoDePartidaConsole.OferecerCapturaDeComando(escalacao, userInput, saida);

        var substituicao = Assert.IsType<SubstituicaoCommand>(comando);
        Assert.Equal(J1, substituicao.JogadorQueSai);
        Assert.Equal(J12, substituicao.JogadorQueEntra);
        Assert.Equal(60, substituicao.Minuto);
        Assert.Contains(
            "Comando registrado - sera aplicado quando o modo assistido em tempo real estiver disponivel (Sprint 11).",
            saida.ToString());
    }

    [Fact]
    public void OferecerCapturaDeComando_SubstituicaoComMinutoInvalido_EhRejeitadaComNovaTentativa()
    {
        var escalacao = EscalacaoValida();
        // Primeira tentativa: minuto 150 (fora do domínio 0-120) -> rejeitado, nova tentativa com minuto 60.
        var userInput = new FilaDeComandosFake([1, 0, 0, 150, 0, 0, 60]);
        var saida = new StringWriter();

        var comando = ComandoDePartidaConsole.OferecerCapturaDeComando(escalacao, userInput, saida);

        var substituicao = Assert.IsType<SubstituicaoCommand>(comando);
        Assert.Equal(60, substituicao.Minuto);
        Assert.Contains("MINUTO_FORA_DO_DOMINIO", saida.ToString());
        Assert.Contains("Tente novamente", saida.ToString());
        Assert.Contains("Sprint 11", saida.ToString());
    }

    [Fact]
    public void OferecerCapturaDeComando_AjusteTaticoValido_EAceitoEExibeMensagemDeSprint11()
    {
        var escalacao = EscalacaoValida();
        // [2]=ajuste tatico, componente indice 0 (Pressao), novo valor 70.
        var userInput = new FilaDeComandosFake([2, 0, 70]);
        var saida = new StringWriter();

        var comando = ComandoDePartidaConsole.OferecerCapturaDeComando(escalacao, userInput, saida);

        var ajuste = Assert.IsType<AjusteTaticoCommand>(comando);
        Assert.Equal(ComponenteTatico.Pressao, ajuste.Componente);
        Assert.Equal(70, ajuste.NovoValor);
        Assert.Contains(
            "Comando registrado - sera aplicado quando o modo assistido em tempo real estiver disponivel (Sprint 11).",
            saida.ToString());
    }

    [Fact]
    public void OferecerCapturaDeComando_AjusteTaticoComValorInvalido_EhRejeitadoComNovaTentativa()
    {
        var escalacao = EscalacaoValida();
        // Primeira tentativa: componente Pressao com valor 150 (fora de 0-100) -> rejeitado, nova tentativa com 80.
        var userInput = new FilaDeComandosFake([2, 0, 150, 0, 80]);
        var saida = new StringWriter();

        var comando = ComandoDePartidaConsole.OferecerCapturaDeComando(escalacao, userInput, saida);

        var ajuste = Assert.IsType<AjusteTaticoCommand>(comando);
        Assert.Equal(80, ajuste.NovoValor);
        Assert.Contains("VALOR_FORA_DO_DOMINIO", saida.ToString());
        Assert.Contains("Tente novamente", saida.ToString());
    }

    [Fact]
    public void OferecerCapturaDeComando_NuncaExigeNenhumaPartidaEmExibicao_NaoLancaExcecao()
    {
        // A captura depende apenas da Escalacao vigente — nenhuma partida
        // (MatchResult) é necessária, portanto nenhum caminho de exceção
        // "fora de uma partida em exibicao" existe.
        var escalacao = EscalacaoValida();
        var userInput = new FilaDeComandosFake([0]);
        var saida = new StringWriter();

        var exception = Record.Exception(() =>
            ComandoDePartidaConsole.OferecerCapturaDeComando(escalacao, userInput, saida));

        Assert.Null(exception);
    }

    [Fact]
    public void OferecerCapturaDeComando_UserInputNulo_LancaArgumentNullException()
    {
        var escalacao = EscalacaoValida();
        var saida = new StringWriter();

        Assert.Throws<ArgumentNullException>(() =>
            ComandoDePartidaConsole.OferecerCapturaDeComando(escalacao, null!, saida));
    }

    [Fact]
    public void OferecerCapturaDeComando_SaidaNula_LancaArgumentNullException()
    {
        var escalacao = EscalacaoValida();
        var userInput = new FilaDeComandosFake([0]);

        Assert.Throws<ArgumentNullException>(() =>
            ComandoDePartidaConsole.OferecerCapturaDeComando(escalacao, userInput, null!));
    }
}
