using FutSimulator.CompetitionSystem;
using FutSimulator.Core;
using FutSimulator.Presentation.Text;
using FutSimulator.Season;
using FutSimulator.Stats;
using FutSimulator.World;
using Xunit;

namespace FutSimulator.Tests.Presentation.Text;

/// <summary>
/// Tarefa 10.8 — tela de classificação em texto (<see cref="ClassificacaoConsole"/>):
/// a tabela renderizada reflete exatamente a mesma ordenação já validada por
/// <see cref="CriterioDesempateResolver"/> (Sprint 7) — nenhum critério de
/// desempate próprio é reimplementado aqui, apenas apresentação.
/// </summary>
public class ClassificacaoConsoleTests
{
    private static ClubeParticipante CriarParticipante(string id, string nome, string formacaoNome = "4-4-2")
    {
        var clube = new Clube(
            ClubeId.From(id), nome, "Brasil", "XXX", "#FFF",
            EstadioId.From($"estadio_{id}"), new List<string> { "Brasileirao" });
        var formacao = Formacao.Criar(formacaoNome).Value;
        return new ClubeParticipante(clube, formacao);
    }

    // ──────────────────────────────
    // CA — a tabela renderizada bate com a ordenação já validada nos testes
    // de CriterioDesempateResolver (Sprint 7), fixture conhecida: A e C
    // empatam em pontos(6) e vitórias(2); desempate por saldoDeGols: C(4) > A(2).
    // Ordem final esperada: C, A, B.
    // ──────────────────────────────

    [Fact]
    public void Formatar_FixtureConhecidaDoCriterioDesempateResolver_TabelaReflexaOrdemJaValidada()
    {
        var participanteA = CriarParticipante("a", "Clube A");
        var participanteB = CriarParticipante("b", "Clube B");
        var participanteC = CriarParticipante("c", "Clube C");

        var classificacaoA = new Classificacao(participanteA.Id, pontos: 6, vitorias: 2, empates: 0, derrotas: 1, golsPro: 5, golsContra: 3);
        var classificacaoB = new Classificacao(participanteB.Id, pontos: 6, vitorias: 1, empates: 3, derrotas: 0, golsPro: 4, golsContra: 2);
        var classificacaoC = new Classificacao(participanteC.Id, pontos: 6, vitorias: 2, empates: 0, derrotas: 1, golsPro: 7, golsContra: 3);

        var criterios = new List<string> { "vitorias", "saldoDeGols", "golsPro" };
        var ordenado = CriterioDesempateResolver.Ordenar(
            new[] { classificacaoA, classificacaoB, classificacaoC }, criterios);

        var clubesParticipantes = new Dictionary<ClubeParticipanteId, ClubeParticipante>
        {
            [participanteA.Id] = participanteA,
            [participanteB.Id] = participanteB,
            [participanteC.Id] = participanteC,
        };

        var tabela = ClassificacaoConsole.Formatar(ordenado, clubesParticipantes);
        var linhas = tabela.Split(Environment.NewLine);

        // Cabecalho + 3 clubes.
        Assert.Equal(5, linhas.Length);

        var posicaoC = Array.FindIndex(linhas, l => l.Contains("Clube C"));
        var posicaoA = Array.FindIndex(linhas, l => l.Contains("Clube A"));
        var posicaoB = Array.FindIndex(linhas, l => l.Contains("Clube B"));

        Assert.True(posicaoC < posicaoA);
        Assert.True(posicaoA < posicaoB);
        Assert.StartsWith("1", linhas[posicaoC].TrimStart());
        Assert.StartsWith("2", linhas[posicaoA].TrimStart());
        Assert.StartsWith("3", linhas[posicaoB].TrimStart());
    }

    // ──────────────────────────────
    // CA — clube sem nenhum jogo disputado ainda aparece com zeros, sem
    // exceção (Classificacao.Inicial já garante essa invariante).
    // ──────────────────────────────

    [Fact]
    public void Formatar_ClubeSemNenhumJogoDisputado_ApareceComZerosSemExcecao()
    {
        var participanteJogou = CriarParticipante("x", "Clube Que Jogou");
        var participanteSemJogo = CriarParticipante("y", "Clube Sem Jogo");

        var classificacaoComJogo = new Classificacao(participanteJogou.Id, pontos: 3, vitorias: 1, empates: 0, derrotas: 0, golsPro: 2, golsContra: 0);
        var classificacaoZerada = Classificacao.Inicial(participanteSemJogo.Id);

        var clubesParticipantes = new Dictionary<ClubeParticipanteId, ClubeParticipante>
        {
            [participanteJogou.Id] = participanteJogou,
            [participanteSemJogo.Id] = participanteSemJogo,
        };

        var excecao = Record.Exception(() =>
            ClassificacaoConsole.Formatar(
                new[] { classificacaoComJogo, classificacaoZerada }, clubesParticipantes));

        Assert.Null(excecao);

        var tabela = ClassificacaoConsole.Formatar(
            new[] { classificacaoComJogo, classificacaoZerada }, clubesParticipantes);

        var linhaZerada = tabela.Split(Environment.NewLine)
            .Single(l => l.Contains("Clube Sem Jogo"));

        Assert.Contains("Clube Sem Jogo", linhaZerada);
        // P V E D GP GC SG todos zero para o clube sem jogos disputados.
        var numeros = linhaZerada
            .Substring(linhaZerada.IndexOf("Clube Sem Jogo", StringComparison.Ordinal) + "Clube Sem Jogo".Length)
            .Split(' ', StringSplitOptions.RemoveEmptyEntries);
        Assert.All(numeros, n => Assert.Equal(0, int.Parse(n)));
    }

    [Fact]
    public void Formatar_ListaVazia_ProduzApenasCabecalhoSemExcecao()
    {
        var tabela = ClassificacaoConsole.Formatar(
            Array.Empty<Classificacao>(), new Dictionary<ClubeParticipanteId, ClubeParticipante>());

        Assert.Contains("Classificacao Brasileirao", tabela);
    }

    [Fact]
    public void Formatar_ArgumentosNulos_LancaArgumentNullException()
    {
        var clubesParticipantes = new Dictionary<ClubeParticipanteId, ClubeParticipante>();

        Assert.Throws<ArgumentNullException>(() =>
            ClassificacaoConsole.Formatar(null!, clubesParticipantes));
        Assert.Throws<ArgumentNullException>(() =>
            ClassificacaoConsole.Formatar(Array.Empty<Classificacao>(), null!));
    }
}
