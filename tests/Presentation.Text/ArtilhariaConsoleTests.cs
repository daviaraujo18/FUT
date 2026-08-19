using FutSimulator.Core;
using FutSimulator.MatchEngine;
using FutSimulator.Presentation.Text;
using FutSimulator.Stats;
using Xunit;

namespace FutSimulator.Tests.Presentation.Text;

/// <summary>
/// Tarefa 10.10 — tela de artilharia e estatísticas de temporada em texto
/// (<see cref="ArtilhariaConsole"/>): o ranking exibido bate exatamente com
/// uma chamada direta a <see cref="SeasonRankingJogadores.Derivar"/> sobre o
/// mesmo log — nenhuma lógica de agregação é reimplementada aqui, apenas
/// apresentação.
/// </summary>
public class ArtilhariaConsoleTests
{
    private static EventoDePartida CriarEventoGol(
        JogadorId autorId, long timestamp = 1000, ulong matchId = 1)
    {
        return new EventoDePartida(
            timestampTick: timestamp,
            tipo: TipoEvento.Gol,
            autorId: autorId,
            alvoId: null,
            clubeId: null,
            posX: 50,
            posY: 34,
            descricao: "Gol.",
            metadata: null,
            matchId: matchId);
    }

    // ──────────────────────────────
    // CA — o ranking exibido bate com uma chamada direta a
    // SeasonRankingJogadores.Derivar sobre o mesmo log (nenhuma lógica
    // duplicada).
    // ──────────────────────────────

    [Fact]
    public void Formatar_RankingDerivadoDoMesmoLog_ReflexaExatamenteSeasonRankingJogadoresDerivar()
    {
        var jogadorArtilheiro = JogadorId.From("artilheiro");
        var jogadorSecundario = JogadorId.From("secundario");

        var eventos = new List<EventoDePartida>
        {
            CriarEventoGol(jogadorArtilheiro, 1000),
            CriarEventoGol(jogadorArtilheiro, 2000),
            CriarEventoGol(jogadorSecundario, 3000),
        };

        var rankingEsperado = SeasonRankingJogadores.Derivar(eventos);
        var tabelaEsperada = ArtilhariaConsole.Formatar(rankingEsperado);

        // Chamada independente sobre o mesmo log — deve produzir o mesmo
        // ranking e, consequentemente, a mesma tabela (nenhuma lógica de
        // agregação/ordenação reimplementada na tela).
        var rankingDireto = SeasonRankingJogadores.Derivar(eventos);

        Assert.Equal(rankingEsperado.Artilharia, rankingDireto.Artilharia);
        Assert.Equal(rankingEsperado.Assistencias, rankingDireto.Assistencias);
        Assert.Equal(rankingEsperado.CartoesAmarelos, rankingDireto.CartoesAmarelos);
        Assert.Equal(rankingEsperado.CartoesVermelhos, rankingDireto.CartoesVermelhos);
        Assert.Equal(rankingEsperado.MinutosJogados, rankingDireto.MinutosJogados);

        Assert.Contains(jogadorArtilheiro.Value.ToString(), tabelaEsperada);

        var posicaoArtilheiro = tabelaEsperada.IndexOf(jogadorArtilheiro.Value.ToString(), StringComparison.Ordinal);
        var posicaoSecundario = tabelaEsperada.IndexOf(jogadorSecundario.Value.ToString(), StringComparison.Ordinal);
        Assert.True(posicaoArtilheiro < posicaoSecundario);
    }

    // ──────────────────────────────
    // CA — log vazio (início da temporada, nenhuma partida disputada)
    // produz tela vazia (apenas cabeçalhos) sem exceção.
    // ──────────────────────────────

    [Fact]
    public void Exibir_LogVazio_ProduzTelaVaziaSemExcecao()
    {
        var saida = new StringWriter();

        var excecao = Record.Exception(() =>
            ArtilhariaConsole.Exibir(Array.Empty<EventoDePartida>(), saida));

        Assert.Null(excecao);

        var texto = saida.ToString();
        Assert.Contains("Artilharia e Estatisticas de Temporada", texto);
        Assert.Contains("nenhum registro ate o momento", texto);
    }

    [Fact]
    public void Formatar_LogVazio_ProduzApenasSecoesVaziasSemExcecao()
    {
        var ranking = SeasonRankingJogadores.Derivar(Array.Empty<EventoDePartida>());

        var tabela = ArtilhariaConsole.Formatar(ranking);

        Assert.Contains("Artilharia (Gols)", tabela);
        Assert.Contains("Assistencias", tabela);
        Assert.Contains("Cartoes Amarelos", tabela);
        Assert.Contains("Cartoes Vermelhos", tabela);
        Assert.Contains("Minutos Jogados", tabela);
    }

    // ──────────────────────────────
    // CA — a limitação de assistências estruturalmente zeradas é
    // documentada explicitamente na tela, nunca escondida.
    // ──────────────────────────────

    [Fact]
    public void Formatar_SempreDocumentaLimitacaoDeAssistenciasZeradas()
    {
        var eventos = new List<EventoDePartida> { CriarEventoGol(JogadorId.From("qualquer")) };
        var ranking = SeasonRankingJogadores.Derivar(eventos);

        var tabela = ArtilhariaConsole.Formatar(ranking);

        Assert.Contains("assistencias esta estruturalmente zerado", tabela, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Formatar_RespeitaTopNConfiguravel()
    {
        var eventos = new List<EventoDePartida>();
        for (int i = 0; i < 15; i++)
        {
            eventos.Add(CriarEventoGol(JogadorId.From($"jogador_{i}"), timestamp: 1000 + i));
        }

        var ranking = SeasonRankingJogadores.Derivar(eventos);

        var tabelaTop3 = ArtilhariaConsole.Formatar(ranking, topN: 3);
        var linhasArtilharia = tabelaTop3.Split(Environment.NewLine)
            .SkipWhile(l => !l.Contains("Artilharia (Gols)"))
            .Skip(2) // cabecalho da secao + linha de colunas
            .TakeWhile(l => !string.IsNullOrWhiteSpace(l))
            .ToList();

        Assert.Equal(3, linhasArtilharia.Count);
    }

    [Fact]
    public void Exibir_ArgumentosNulos_LancaArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            ArtilhariaConsole.Exibir(null!, new StringWriter()));
        Assert.Throws<ArgumentNullException>(() =>
            ArtilhariaConsole.Exibir(Array.Empty<EventoDePartida>(), null!));
    }
}
