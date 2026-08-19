using FutSimulator.App;
using FutSimulator.Core;
using FutSimulator.DataLoader;
using FutSimulator.Draft;
using FutSimulator.Presentation.Text;
using FutSimulator.Season;
using FutSimulator.World;
using Xunit;

namespace FutSimulator.Tests.Presentation.Text;

/// <summary>
/// Tarefa 10.6 (RF-11, RF-01) — tela de seleção de clube
/// (<see cref="SelecaoDeClubeConsole"/>) e implementação real de
/// <see cref="IUserInputStub"/> para console (<see cref="ConsoleUserInput"/>):
/// listagem/captura de escolha e encadeamento com o Draft (Sprint 2,
/// <see cref="IDraftOrchestrator"/>) — nenhuma lógica de sorteio/escolha do
/// Draft nem de validação de índice é reimplementada, apenas reaproveitada.
/// </summary>
public class SelecaoDeClubeConsoleTests
{
    // ──────────────────────────────
    // Helpers — mesmo padrão de tests/Draft/DraftOrchestratorTests.cs
    // (CriarCenarioDraft): pool grande o suficiente por posição para
    // suportar múltiplos clubes sem colisão de candidatos.
    // ──────────────────────────────

    private static Clube CriarClube(string id, string nome) => new(
        ClubeId.From(id), nome, "Brasil", "XXX", "#FFF",
        EstadioId.From($"estadio_{id}"), new List<string> { "Brasileirao" });

    private static Jogador CriarJogador(string id, string nome, Posicao posicao, ClubeId clubeOrigem) => new(
        JogadorId.From(id), nome, 25, "Brasil", posicao, new List<Posicao>(),
        new AtributosTecnicos(70, 65, 60, 55, 50, 75),
        new AtributosFisicos(70, 65, 60, 55),
        new AtributosMentais(70, 65, 60, 55),
        clubeOrigem);

    private static (WorldData worldData, IReadOnlyList<Clube> clubes) CriarMundoParaDraft(int numeroDeClubes)
    {
        var clubes = new List<Clube>();
        for (int i = 0; i < numeroDeClubes; i++)
        {
            clubes.Add(CriarClube($"c{i:D3}", $"Clube {i}"));
        }

        // 80 jogadores por posição, distribuídos entre os clubes — mesma
        // margem de segurança já usada por DraftOrchestratorTests para
        // evitar colisão de candidatos entre clubes.
        var jogadores = new List<Jogador>();
        int jogadorIdx = 0;
        foreach (Posicao pos in Enum.GetValues<Posicao>())
        {
            for (int i = 0; i < 80; i++)
            {
                var clubeOrigem = clubes[i % clubes.Count].Id;
                jogadores.Add(CriarJogador($"j{jogadorIdx:D5}", $"Jogador {jogadorIdx}", pos, clubeOrigem));
                jogadorIdx++;
            }
        }

        var worldData = new WorldData(clubes, jogadores, new List<Estadio>(), new List<CompetitionConfig>());
        return (worldData, clubes);
    }

    private sealed class FilaDeComandosFake : IUserInputStub
    {
        private readonly Queue<int> _comandos;
        private readonly int _valorPadrao;

        public FilaDeComandosFake(IEnumerable<int> comandos, int valorPadrao = 0)
        {
            _comandos = new Queue<int>(comandos);
            _valorPadrao = valorPadrao;
        }

        public int EscolherIndice(int indiceMin, int indiceMax)
            => _comandos.Count > 0 ? _comandos.Dequeue() : _valorPadrao;
    }

    // ──────────────────────────────
    // SelecaoDeClubeConsole.SelecionarClube
    // ──────────────────────────────

    [Fact]
    public void SelecionarClube_IndiceValido_RetornaClubeCorrespondente()
    {
        var (_, clubes) = CriarMundoParaDraft(4);
        using var saida = new StringWriter();

        var escolhido = SelecaoDeClubeConsole.SelecionarClube(clubes, new FilaDeComandosFake(new[] { 2 }), saida);

        Assert.Equal(clubes[2].Id, escolhido.Id);
        Assert.Contains("Clube 0", saida.ToString());
        Assert.Contains("Clube 3", saida.ToString());
    }

    [Fact]
    public void SelecionarClube_ListaVazia_LancaArgumentException()
    {
        using var saida = new StringWriter();

        Assert.Throws<ArgumentException>(() =>
            SelecaoDeClubeConsole.SelecionarClube(new List<Clube>(), new FilaDeComandosFake(new[] { 0 }), saida));
    }

    // ──────────────────────────────
    // ConsoleUserInput — implementação real de IUserInputStub (CA1/CA3):
    // índice fora do intervalo é rejeitado com nova tentativa, nunca lança
    // exceção não tratada; EOF é a única condição que propaga exceção
    // (não pode ser resolvida com retentativa).
    // ──────────────────────────────

    [Fact]
    public void ConsoleUserInput_EscolherIndice_ValorInvalido_TentaNovamenteAteEscolhaValida()
    {
        // "abc" (não numérico), "9" (fora do intervalo [0,3)), "-1" (fora do
        // intervalo) e finalmente "1" (válido) — nenhuma exceção é lançada.
        using var entrada = new StringReader("abc\n9\n-1\n1\n");
        using var saida = new StringWriter();
        var input = new ConsoleUserInput(entrada, saida);

        var indice = input.EscolherIndice(0, 3);

        Assert.Equal(1, indice);
        Assert.Contains("invalida", saida.ToString());
    }

    [Fact]
    public void ConsoleUserInput_EscolherIndice_PrimeiraEntradaValida_NaoTentaNovamente()
    {
        using var entrada = new StringReader("0\n");
        using var saida = new StringWriter();
        var input = new ConsoleUserInput(entrada, saida);

        var indice = input.EscolherIndice(0, 5);

        Assert.Equal(0, indice);
        Assert.DoesNotContain("invalida", saida.ToString());
    }

    [Fact]
    public void ConsoleUserInput_EscolherIndice_EntradaEncerrada_LancaInvalidOperationException()
    {
        using var entrada = new StringReader(string.Empty);
        using var saida = new StringWriter();
        var input = new ConsoleUserInput(entrada, saida);

        Assert.Throws<InvalidOperationException>(() => input.EscolherIndice(0, 3));
    }

    // ──────────────────────────────
    // SelecaoDeClubeConsole.IniciarFluxoDeTemporada — encadeamento
    // seleção de clube → Draft (CA2), fluxo ponta a ponta com input fake
    // (não interativo) sem travar (CA3).
    // ──────────────────────────────

    [Fact]
    public void IniciarFluxoDeTemporada_ComInputFake_RodaPontaAPontaSemTravar()
    {
        var (worldData, clubes) = CriarMundoParaDraft(4);
        var appHost = CompositionRoot.Build(worldData, seed: 12345);
        var formacao = Formacao.Criar("4-4-2").Value;
        using var saida = new StringWriter();

        // Fila fake: primeiro comando escolhe o clube de índice 1; os
        // comandos seguintes (todos os slots do Draft para o clube do
        // usuário) sempre retornam 0 (primeiro candidato) via valorPadrao —
        // mesmo contrato de IUserInputStub já usado pelo Draft desde a
        // Sprint 2, nunca uma interface nova.
        var userInput = new FilaDeComandosFake(new[] { 1 });

        var resultado = SelecaoDeClubeConsole.IniciarFluxoDeTemporada(
            appHost, seed: 12345, formacao, userInput, saida);

        Assert.Equal(SeasonState.EmAndamento, resultado.Temporada.Estado);
        Assert.Equal(4, resultado.Draft.Clubes.Count);
        Assert.All(resultado.Draft.Clubes, clube => Assert.True(clube.Elenco.Count > 0));

        var clubeDoUsuario = resultado.Draft.Clubes.Single(c => c.Id == resultado.UsuarioClubeId);
        Assert.Equal(clubes[1].Id, clubeDoUsuario.Clube.Id);

        Assert.Contains("Draft concluido", saida.ToString());
    }

    [Fact]
    public void IniciarFluxoDeTemporada_ComConsoleUserInputReal_RodaPontaAPontaSemTravar()
    {
        // Reforça CA3 com a implementação REAL (ConsoleUserInput), não
        // apenas com o fake: "1" seleciona o clube de índice 1, e "0"
        // repetido responde a cada slot do Draft do clube do usuário.
        var (worldData, clubes) = CriarMundoParaDraft(4);
        var appHost = CompositionRoot.Build(worldData, seed: 777);
        var formacao = Formacao.Criar("4-4-2").Value;

        var linhas = string.Join('\n', new[] { "1" }.Concat(Enumerable.Repeat("0", 20)));
        using var entrada = new StringReader(linhas);
        using var saida = new StringWriter();
        var userInput = new ConsoleUserInput(entrada, saida);

        var resultado = SelecaoDeClubeConsole.IniciarFluxoDeTemporada(
            appHost, seed: 777, formacao, userInput, saida);

        Assert.Equal(SeasonState.EmAndamento, resultado.Temporada.Estado);
        Assert.Equal(clubes[1].Id, resultado.Draft.Clubes.Single(c => c.Id == resultado.UsuarioClubeId).Clube.Id);
    }
}
