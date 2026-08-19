using FutSimulator.Core;
using FutSimulator.Debug;
using FutSimulator.Draft;
using FutSimulator.MatchEngine;
using FutSimulator.Presentation.Text;
using Xunit;

namespace FutSimulator.Tests.Presentation.Text;

/// <summary>
/// Testes da Tarefa 10.7 (RF-16, RF-17 estrutural) —
/// <see cref="NarrativaDePartidaConsole"/> exibe o log de uma partida já
/// concluída (<see cref="MatchResult"/>) reaproveitando integralmente
/// <see cref="EventLogFormatter.Formatar"/> (nenhuma lógica de narrativa
/// duplicada), com opção de modo sem renderização (apenas placar final).
/// </summary>
public class NarrativaDePartidaConsoleTests
{
    private static readonly JogadorId Jogador1 = new(Guid.NewGuid());

    private static EventoDePartida CriarEvento(
        long timestampTick,
        TipoEvento tipo,
        string descricao,
        JogadorId? autorId = null)
    {
        return new EventoDePartida(
            timestampTick: timestampTick,
            tipo: tipo,
            autorId: autorId,
            alvoId: null,
            clubeId: null,
            posX: 50,
            posY: 34,
            descricao: descricao,
            metadata: null);
    }

    private static MatchResult CriarResultadoFixture()
    {
        var eventos = new List<EventoDePartida>
        {
            CriarEvento(0L, TipoEvento.ApitoInicial, "Apito inicial!"),
            CriarEvento(300_000L, TipoEvento.Gol, "Gol do mandante (X)!", Jogador1),
            CriarEvento(2700_000L, TipoEvento.Falta, "Falta cometida."),
            CriarEvento(5400_000L, TipoEvento.ApitoFinal, "Apito final!"),
        };

        return new MatchResult(
            placarFinal: new Score(1, 0),
            eventos: eventos,
            motivoEncerramento: MotivoEncerramento.TempoNormal,
            totalTicksExecutados: 5400,
            duracaoReal: TimeSpan.FromMinutes(90));
    }

    private sealed class FilaDeComandosFake : IUserInputStub
    {
        private readonly Queue<int> _comandos;

        public FilaDeComandosFake(IEnumerable<int> comandos)
        {
            _comandos = new Queue<int>(comandos);
        }

        public int EscolherIndice(int indiceMin, int indiceMax) => _comandos.Dequeue();
    }

    // ──────────────────────────────
    // Exibir — modo com renderizacao completa
    // ──────────────────────────────

    [Fact]
    public void Exibir_ModoComRenderizacao_ContemMesmoTextoDoEventLogFormatterMaisPlacarFinal()
    {
        var resultado = CriarResultadoFixture();
        var esperadoLog = EventLogFormatter.Formatar(resultado.Eventos);
        var linhasEsperadas = esperadoLog.Split(Environment.NewLine);

        using var saida = new StringWriter();
        NarrativaDePartidaConsole.Exibir(resultado, saida);

        var linhasObtidas = saida.ToString()
            .Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);

        // As primeiras N linhas devem ser exatamente o log do EventLogFormatter,
        // na mesma ordem — nenhuma lógica de narrativa duplicada/reimplementada.
        for (int i = 0; i < linhasEsperadas.Length; i++)
        {
            Assert.Equal(linhasEsperadas[i], linhasObtidas[i]);
        }

        // Última linha é o placar final.
        Assert.Equal("Placar final: 1x0", linhasObtidas[^1]);
        Assert.Equal(linhasEsperadas.Length + 1, linhasObtidas.Length);
    }

    [Fact]
    public void Exibir_ComPlacarDePenaltis_PlacarFinalIndicaPenaltis()
    {
        var resultado = new MatchResult(
            placarFinal: new Score(1, 1),
            eventos: new List<EventoDePartida> { CriarEvento(0L, TipoEvento.ApitoInicial, "Apito inicial!") },
            motivoEncerramento: MotivoEncerramento.Penaltis,
            totalTicksExecutados: 100,
            duracaoReal: TimeSpan.FromMinutes(120),
            placarPenaltis: "4x3");

        using var saida = new StringWriter();
        NarrativaDePartidaConsole.Exibir(resultado, saida);

        var linhasObtidas = saida.ToString()
            .Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);

        Assert.Equal("Placar final: 1x1 (penaltis: 4x3)", linhasObtidas[^1]);
    }

    // ──────────────────────────────
    // Exibir — modo sem renderizacao (RF-16)
    // ──────────────────────────────

    [Fact]
    public void Exibir_ModoSemRenderizacao_ProduzApenasLinhaDePlacarFinal()
    {
        var resultado = CriarResultadoFixture();

        using var saida = new StringWriter();
        NarrativaDePartidaConsole.Exibir(resultado, saida, modoSemRenderizacao: true);

        var linhasObtidas = saida.ToString()
            .Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);

        Assert.Single(linhasObtidas);
        Assert.Equal("Placar final: 1x0", linhasObtidas[0]);
    }

    [Fact]
    public void Exibir_SaidaNula_LancaArgumentNullException()
    {
        var resultado = CriarResultadoFixture();

        Assert.Throws<ArgumentNullException>(() => NarrativaDePartidaConsole.Exibir(resultado, null!));
    }

    // ──────────────────────────────
    // PerguntarModoSemRenderizacao
    // ──────────────────────────────

    [Fact]
    public void PerguntarModoSemRenderizacao_UsuarioEscolheZero_RetornaFalse()
    {
        var input = new FilaDeComandosFake(new[] { 0 });
        using var saida = new StringWriter();

        var resultado = NarrativaDePartidaConsole.PerguntarModoSemRenderizacao(input, saida);

        Assert.False(resultado);
    }

    [Fact]
    public void PerguntarModoSemRenderizacao_UsuarioEscolheUm_RetornaTrue()
    {
        var input = new FilaDeComandosFake(new[] { 1 });
        using var saida = new StringWriter();

        var resultado = NarrativaDePartidaConsole.PerguntarModoSemRenderizacao(input, saida);

        Assert.True(resultado);
    }

    [Fact]
    public void PerguntarModoSemRenderizacao_InputNulo_LancaArgumentNullException()
    {
        using var saida = new StringWriter();

        Assert.Throws<ArgumentNullException>(
            () => NarrativaDePartidaConsole.PerguntarModoSemRenderizacao(null!, saida));
    }

    // ──────────────────────────────
    // PerguntarVelocidadeReproducao (Tarefa 10.12)
    // ──────────────────────────────

    [Theory]
    [InlineData(0, VelocidadeReproducao.X1)]
    [InlineData(1, VelocidadeReproducao.X2)]
    [InlineData(2, VelocidadeReproducao.X4)]
    [InlineData(3, VelocidadeReproducao.X8)]
    public void PerguntarVelocidadeReproducao_MapeiaIndiceParaVelocidadeCorreta(
        int indiceEscolhido,
        VelocidadeReproducao esperado)
    {
        var input = new FilaDeComandosFake(new[] { indiceEscolhido });
        using var saida = new StringWriter();

        var resultado = NarrativaDePartidaConsole.PerguntarVelocidadeReproducao(input, saida);

        Assert.Equal(esperado, resultado);
    }

    [Fact]
    public void PerguntarVelocidadeReproducao_InputNulo_LancaArgumentNullException()
    {
        using var saida = new StringWriter();

        Assert.Throws<ArgumentNullException>(
            () => NarrativaDePartidaConsole.PerguntarVelocidadeReproducao(null!, saida));
    }

    // ──────────────────────────────
    // ExibirAsync — velocidades de reproducao (Tarefa 10.12)
    // ──────────────────────────────

    /// <summary>
    /// Fake de atraso: nunca espera de verdade (nenhum <c>Task.Delay</c>/
    /// <c>Thread.Sleep</c> real) — apenas acumula o tempo simulado total,
    /// permitindo comparar a duração total de exibição entre velocidades
    /// diferentes de forma determinística e rápida em teste.
    /// </summary>
    private sealed class AtrasoFake
    {
        public TimeSpan TempoTotalAcumulado { get; private set; } = TimeSpan.Zero;

        public Task Atrasar(TimeSpan intervalo)
        {
            TempoTotalAcumulado += intervalo;
            return Task.CompletedTask;
        }
    }

    [Fact]
    public async Task ExibirAsync_X8ComparadoAX1_MesmoLogComTempoTotalProporcionalmenteMenor()
    {
        var resultado = CriarResultadoFixture();

        var atrasoX1 = new AtrasoFake();
        using var saidaX1 = new StringWriter();
        await NarrativaDePartidaConsole.ExibirAsync(
            resultado, saidaX1, VelocidadeReproducao.X1, atrasoX1.Atrasar);

        var atrasoX8 = new AtrasoFake();
        using var saidaX8 = new StringWriter();
        await NarrativaDePartidaConsole.ExibirAsync(
            resultado, saidaX8, VelocidadeReproducao.X8, atrasoX8.Atrasar);

        // Mesma sequencia/conteudo de linhas — nenhuma linha pulada.
        Assert.Equal(saidaX1.ToString(), saidaX8.ToString());

        // Tempo total de exibicao em X8 e exatamente 1/8 do tempo em X1
        // (mesmo numero de pausas entre linhas em ambos os casos).
        Assert.True(atrasoX8.TempoTotalAcumulado < atrasoX1.TempoTotalAcumulado);
        Assert.Equal(
            atrasoX1.TempoTotalAcumulado.Ticks / 8,
            atrasoX8.TempoTotalAcumulado.Ticks);
    }

    [Theory]
    [InlineData(VelocidadeReproducao.X1, 1)]
    [InlineData(VelocidadeReproducao.X2, 2)]
    [InlineData(VelocidadeReproducao.X4, 4)]
    [InlineData(VelocidadeReproducao.X8, 8)]
    public async Task ExibirAsync_IntervaloEntreLinhasEProporcionalAoFatorDeVelocidade(
        VelocidadeReproducao velocidade,
        int fator)
    {
        var resultado = CriarResultadoFixture();
        var atraso = new AtrasoFake();
        using var saida = new StringWriter();

        await NarrativaDePartidaConsole.ExibirAsync(resultado, saida, velocidade, atraso.Atrasar);

        var log = EventLogFormatter.Formatar(resultado.Eventos);
        var quantidadeDeLinhas = log.Split(Environment.NewLine).Length;
        var esperado = NarrativaDePartidaConsole.IntervaloBaseEntreLinhas / fator * quantidadeDeLinhas;

        Assert.Equal(esperado, atraso.TempoTotalAcumulado);
    }

    [Fact]
    public async Task ExibirAsync_ModoSemRenderizacao_NaoAplicaNenhumAtraso()
    {
        var resultado = CriarResultadoFixture();
        var atraso = new AtrasoFake();
        using var saida = new StringWriter();

        await NarrativaDePartidaConsole.ExibirAsync(
            resultado, saida, VelocidadeReproducao.X1, atraso.Atrasar, modoSemRenderizacao: true);

        Assert.Equal(TimeSpan.Zero, atraso.TempoTotalAcumulado);
        var linhasObtidas = saida.ToString()
            .Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        Assert.Single(linhasObtidas);
        Assert.Equal("Placar final: 1x0", linhasObtidas[0]);
    }

    [Fact]
    public async Task ExibirAsync_ContemMesmoTextoDoEventLogFormatterMaisPlacarFinal()
    {
        var resultado = CriarResultadoFixture();
        var esperadoLog = EventLogFormatter.Formatar(resultado.Eventos);
        var linhasEsperadas = esperadoLog.Split(Environment.NewLine);

        var atraso = new AtrasoFake();
        using var saida = new StringWriter();
        await NarrativaDePartidaConsole.ExibirAsync(
            resultado, saida, VelocidadeReproducao.X4, atraso.Atrasar);

        var linhasObtidas = saida.ToString()
            .Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);

        for (int i = 0; i < linhasEsperadas.Length; i++)
        {
            Assert.Equal(linhasEsperadas[i], linhasObtidas[i]);
        }

        Assert.Equal("Placar final: 1x0", linhasObtidas[^1]);
        Assert.Equal(linhasEsperadas.Length + 1, linhasObtidas.Length);
    }

    [Fact]
    public async Task ExibirAsync_SaidaNula_LancaArgumentNullException()
    {
        var resultado = CriarResultadoFixture();

        await Assert.ThrowsAsync<ArgumentNullException>(
            () => NarrativaDePartidaConsole.ExibirAsync(resultado, null!, VelocidadeReproducao.X1));
    }

    [Fact]
    public async Task ExibirAsync_SemAtrasoInformado_UsaTaskDelayRealENaoLancaExcecao()
    {
        // Cobre o caminho de producao (atraso = null => Task.Delay real),
        // usando velocidade maxima e um log minimo para manter o teste rapido.
        var resultado = new MatchResult(
            placarFinal: new Score(0, 0),
            eventos: new List<EventoDePartida> { CriarEvento(0L, TipoEvento.ApitoInicial, "Apito inicial!") },
            motivoEncerramento: MotivoEncerramento.TempoNormal,
            totalTicksExecutados: 1,
            duracaoReal: TimeSpan.FromMinutes(90));

        using var saida = new StringWriter();

        await NarrativaDePartidaConsole.ExibirAsync(resultado, saida, VelocidadeReproducao.X8);

        Assert.Contains("Placar final: 0x0", saida.ToString());
    }
}
