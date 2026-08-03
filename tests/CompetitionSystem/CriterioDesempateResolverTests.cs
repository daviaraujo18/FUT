using FutSimulator.CompetitionSystem;
using FutSimulator.Season;
using FutSimulator.Stats;
using Xunit;

namespace FutSimulator.Tests.CompetitionSystem;

/// <summary>
/// Testes de aceite da Tarefa 7.9 (Sprint 7): critérios de desempate
/// declarados via <c>CompetitionConfig.CriteriosDesempate</c> (RN-20,
/// NFR-10) — ordem/lista lidas de configuração, aplicação sequencial, e
/// prova de que a mesma classificação empatada em pontos produz resultados
/// diferentes conforme a ordem de critérios declarada (nada hardcoded).
/// </summary>
public class CriterioDesempateResolverTests
{
    [Fact]
    public void Ordenar_TresClubesEmpatadosEmPontos_ResolveNaOrdemDeclaradaDeVitoriasSaldoGolsPro()
    {
        var clubeA = ClubeParticipanteId.New();
        var clubeB = ClubeParticipanteId.New();
        var clubeC = ClubeParticipanteId.New();

        // Todos com 6 pontos (2V, 0E, 1D), mas número de vitórias distinto entre A/B
        // via jogos extras não computados aqui — simulado diretamente pelos campos.
        var classificacaoA = new Classificacao(clubeA, pontos: 6, vitorias: 2, empates: 0, derrotas: 1, golsPro: 5, golsContra: 3);
        var classificacaoB = new Classificacao(clubeB, pontos: 6, vitorias: 1, empates: 3, derrotas: 0, golsPro: 4, golsContra: 2);
        var classificacaoC = new Classificacao(clubeC, pontos: 6, vitorias: 2, empates: 0, derrotas: 1, golsPro: 7, golsContra: 3);

        var criterios = new List<string> { "vitorias", "saldoDeGols", "golsPro" };

        var ordenado = CriterioDesempateResolver.Ordenar(
            new[] { classificacaoA, classificacaoB, classificacaoC },
            criterios);

        // A e C empatam em pontos(6) e vitórias(2); desempate por saldoDeGols: C(4) > A(2).
        Assert.Equal(new[] { clubeC, clubeA, clubeB }, ordenado.Select(c => c.ClubeId));
    }

    [Fact]
    public void Ordenar_ConfiguracaoAlternativa_OrdemDiferenteDeCriterios_ProduzClassificacaoDiferente()
    {
        var clubeA = ClubeParticipanteId.New();
        var clubeB = ClubeParticipanteId.New();
        var clubeC = ClubeParticipanteId.New();

        var classificacaoA = new Classificacao(clubeA, pontos: 6, vitorias: 2, empates: 0, derrotas: 1, golsPro: 5, golsContra: 3);
        var classificacaoB = new Classificacao(clubeB, pontos: 6, vitorias: 1, empates: 3, derrotas: 0, golsPro: 4, golsContra: 2);
        var classificacaoC = new Classificacao(clubeC, pontos: 6, vitorias: 2, empates: 0, derrotas: 1, golsPro: 7, golsContra: 3);

        var criteriosOrdemPadrao = new List<string> { "vitorias", "saldoDeGols", "golsPro" };
        var criteriosOrdemAlternativa = new List<string> { "golsPro", "saldoDeGols", "vitorias" };

        var classificacoes = new[] { classificacaoA, classificacaoB, classificacaoC };

        var ordenadoPadrao = CriterioDesempateResolver.Ordenar(classificacoes, criteriosOrdemPadrao);
        var ordenadoAlternativo = CriterioDesempateResolver.Ordenar(classificacoes, criteriosOrdemAlternativa);

        // Ordem padrão (vitórias primeiro): B (1 vitória) fica atrás de A/C (2 vitórias cada).
        Assert.Equal(new[] { clubeC, clubeA, clubeB }, ordenadoPadrao.Select(c => c.ClubeId));

        // Ordem alternativa (golsPro primeiro): C(7) > A(5) > B(4), independentemente de vitórias.
        Assert.Equal(new[] { clubeC, clubeA, clubeB }, ordenadoAlternativo.Select(c => c.ClubeId));

        // Prova de que o critério é de fato declarativo: cenário isolado onde a
        // ordem de critério muda a posição relativa entre dois clubes empatados
        // em vitórias mas com saldoDeGols/golsPro invertidos.
        var clubeX = ClubeParticipanteId.New();
        var clubeY = ClubeParticipanteId.New();
        var classificacaoX = new Classificacao(clubeX, pontos: 6, vitorias: 2, empates: 0, derrotas: 1, golsPro: 3, golsContra: 1); // saldo 2, golsPro 3
        var classificacaoY = new Classificacao(clubeY, pontos: 6, vitorias: 2, empates: 0, derrotas: 1, golsPro: 6, golsContra: 5); // saldo 1, golsPro 6

        var criteriosSaldoPrimeiro = new List<string> { "vitorias", "saldoDeGols", "golsPro" };
        var criteriosGolsProPrimeiro = new List<string> { "vitorias", "golsPro", "saldoDeGols" };

        var ordenadoSaldoPrimeiro = CriterioDesempateResolver.Ordenar(new[] { classificacaoX, classificacaoY }, criteriosSaldoPrimeiro);
        var ordenadoGolsProPrimeiro = CriterioDesempateResolver.Ordenar(new[] { classificacaoX, classificacaoY }, criteriosGolsProPrimeiro);

        Assert.Equal(new[] { clubeX, clubeY }, ordenadoSaldoPrimeiro.Select(c => c.ClubeId));
        Assert.Equal(new[] { clubeY, clubeX }, ordenadoGolsProPrimeiro.Select(c => c.ClubeId));
    }

    [Fact]
    public void Ordenar_AplicacaoSequencial_SoAvancaAoProximoCriterioSeHouverEmpateNoAnterior()
    {
        var clubeA = ClubeParticipanteId.New();
        var clubeB = ClubeParticipanteId.New();

        // A tem menos vitórias que B, mas saldoDeGols/golsPro muito maiores —
        // se o critério "vitorias" (primeiro da lista) for respeitado
        // sequencialmente, B deve vir na frente mesmo perdendo em saldo/golsPro.
        var classificacaoA = new Classificacao(clubeA, pontos: 6, vitorias: 1, empates: 3, derrotas: 0, golsPro: 20, golsContra: 1);
        var classificacaoB = new Classificacao(clubeB, pontos: 6, vitorias: 2, empates: 0, derrotas: 1, golsPro: 3, golsContra: 3);

        var criterios = new List<string> { "vitorias", "saldoDeGols", "golsPro" };

        var ordenado = CriterioDesempateResolver.Ordenar(new[] { classificacaoA, classificacaoB }, criterios);

        Assert.Equal(new[] { clubeB, clubeA }, ordenado.Select(c => c.ClubeId));
    }

    [Fact]
    public void Ordenar_PontosSempreCriterioPrimario_IndependenteDosCriteriosDeDesempate()
    {
        var clubeA = ClubeParticipanteId.New();
        var clubeB = ClubeParticipanteId.New();

        var classificacaoA = new Classificacao(clubeA, pontos: 9, vitorias: 1, golsPro: 1, golsContra: 10);
        var classificacaoB = new Classificacao(clubeB, pontos: 6, vitorias: 5, golsPro: 20, golsContra: 0);

        var criterios = new List<string> { "golsPro" }; // Favoreceria B se pontos não fosse primário.

        var ordenado = CriterioDesempateResolver.Ordenar(new[] { classificacaoA, classificacaoB }, criterios);

        Assert.Equal(new[] { clubeA, clubeB }, ordenado.Select(c => c.ClubeId));
    }

    [Fact]
    public void Ordenar_CriterioNaoReconhecido_LancaArgumentExceptionExplicita()
    {
        var clubeA = ClubeParticipanteId.New();
        var classificacaoA = Classificacao.Inicial(clubeA);

        var criterios = new List<string> { "confrontoDireto" };

        var excecao = Assert.Throws<ArgumentException>(
            () => CriterioDesempateResolver.Ordenar(new[] { classificacaoA }, criterios));

        Assert.Contains("confrontoDireto", excecao.Message);
    }

    [Fact]
    public void Ordenar_ListaDeCriteriosVazia_MantemOrdenacaoApenasPorPontos()
    {
        var clubeA = ClubeParticipanteId.New();
        var clubeB = ClubeParticipanteId.New();

        var classificacaoA = new Classificacao(clubeA, pontos: 3);
        var classificacaoB = new Classificacao(clubeB, pontos: 9);

        var ordenado = CriterioDesempateResolver.Ordenar(
            new[] { classificacaoA, classificacaoB },
            criteriosDesempate: Array.Empty<string>());

        Assert.Equal(new[] { clubeB, clubeA }, ordenado.Select(c => c.ClubeId));
    }
}
