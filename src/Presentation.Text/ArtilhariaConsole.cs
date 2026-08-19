using FutSimulator.Core;
using FutSimulator.MatchEngine;
using FutSimulator.Stats;
using FutSimulator.World;

namespace FutSimulator.Presentation.Text;

/// <summary>
/// Tarefa 10.10 — tela de artilharia e estatísticas de temporada em texto:
/// formata os rankings de <see cref="SeasonRankingJogadores.Derivar"/>
/// (Sprint 9, RF-08) em uma tabela textual (top N configurável, padrão 10).
/// Nenhuma lógica de ranking é reimplementada aqui — apenas apresentação do
/// resultado já derivado pela agregação canônica de
/// <see cref="EstatisticaAggregator.DerivarEstatisticasJogadores"/>.
/// </summary>
/// <remarks>
/// <para>
/// Acionável a qualquer momento do laço interativo (Tarefa 10.3), inclusive
/// antes do fim da temporada: o log acumulado de
/// <see cref="EstatisticaAggregator.EventosAcumulados"/> é consistente com o
/// que já foi disputado até aquele ponto — ranking parcial, nunca uma
/// projeção nem exceção por temporada incompleta.
/// </para>
/// <para>
/// <b>Limitação conhecida (desde a Sprint 6/9, RN — nunca escondida do
/// usuário):</b> <see cref="EstatisticaJogador.Assistencias"/> permanece
/// estruturalmente zerada — o log de eventos ainda não carrega o vínculo
/// explícito Passe→Gol. A tela documenta essa limitação explicitamente antes
/// de exibir o ranking de assistências, em vez de omitir a coluna ou o aviso.
/// </para>
/// </remarks>
public static class ArtilhariaConsole
{
    /// <summary>Top N padrão exibido em cada ranking quando não especificado.</summary>
    public const int TopNPadrao = 10;

    /// <summary>
    /// Deriva os rankings de jogadores via <see cref="SeasonRankingJogadores.Derivar"/>
    /// sobre o log acumulado da temporada e escreve a tabela textual em
    /// <paramref name="saida"/>.
    /// </summary>
    /// <exception cref="ArgumentNullException">
    /// Quando <paramref name="eventosAcumulados"/> ou <paramref name="saida"/> é nulo.
    /// </exception>
    public static void Exibir(
        IReadOnlyList<EventoDePartida> eventosAcumulados,
        TextWriter saida,
        IReadOnlyDictionary<JogadorId, Jogador>? jogadores = null,
        int topN = TopNPadrao)
    {
        ArgumentNullException.ThrowIfNull(eventosAcumulados);
        ArgumentNullException.ThrowIfNull(saida);

        var ranking = SeasonRankingJogadores.Derivar(eventosAcumulados);

        saida.WriteLine(Formatar(ranking, jogadores, topN));
    }

    /// <summary>
    /// Função pura de formatação (facilita testes sem <see cref="TextWriter"/>):
    /// dado um <see cref="SeasonRankingJogadores"/> já derivado, produz a
    /// tabela textual completa (artilharia, assistências, cartões, minutos).
    /// Log vazio (nenhuma partida disputada) produz apenas os cabeçalhos das
    /// seções, sem exceção.
    /// </summary>
    /// <exception cref="ArgumentNullException">
    /// Quando <paramref name="ranking"/> é o valor padrão de um record struct
    /// não é possível verificar nulidade (record struct); apenas
    /// <paramref name="jogadores"/> nulo é aceito como ausência de nomes.
    /// </exception>
    public static string Formatar(
        SeasonRankingJogadores ranking,
        IReadOnlyDictionary<JogadorId, Jogador>? jogadores = null,
        int topN = TopNPadrao)
    {
        var linhas = new List<string>
        {
            "=== Artilharia e Estatisticas de Temporada ===",
            "",
        };

        AdicionarSecao(linhas, "Artilharia (Gols)", ranking.Artilharia, e => e.Gols, jogadores, topN);
        linhas.Add("");

        linhas.Add(
            "AVISO: o ranking de assistencias esta estruturalmente zerado nesta " +
            "versao (limitacao conhecida desde a Sprint 6/9 — o log de eventos " +
            "ainda nao carrega o vinculo explicito Passe->Gol). Exibido mesmo " +
            "assim, para nunca esconder essa limitacao do usuario.");
        AdicionarSecao(linhas, "Assistencias", ranking.Assistencias, e => e.Assistencias, jogadores, topN);
        linhas.Add("");

        AdicionarSecao(linhas, "Cartoes Amarelos", ranking.CartoesAmarelos, e => e.CartoesAmarelos, jogadores, topN);
        linhas.Add("");

        AdicionarSecao(linhas, "Cartoes Vermelhos", ranking.CartoesVermelhos, e => e.CartoesVermelhos, jogadores, topN);
        linhas.Add("");

        AdicionarSecao(linhas, "Minutos Jogados", ranking.MinutosJogados, e => e.MinutosJogados, jogadores, topN);

        return string.Join(Environment.NewLine, linhas);
    }

    private static void AdicionarSecao(
        List<string> linhas,
        string titulo,
        IReadOnlyList<EstatisticaJogador> entradas,
        Func<EstatisticaJogador, int> obterValor,
        IReadOnlyDictionary<JogadorId, Jogador>? jogadores,
        int topN)
    {
        linhas.Add($"--- {titulo} ---");

        if (entradas.Count == 0)
        {
            linhas.Add("(nenhum registro ate o momento)");
            return;
        }

        linhas.Add($"{"Pos",-4}{"Jogador",-25}{"Valor",6}");

        int quantidade = Math.Min(topN, entradas.Count);
        for (int i = 0; i < quantidade; i++)
        {
            var entrada = entradas[i];
            var nomeJogador = jogadores is not null && jogadores.TryGetValue(entrada.JogadorId, out var jogador)
                ? jogador.Nome
                : entrada.JogadorId.Value.ToString();

            linhas.Add($"{i + 1,-4}{nomeJogador,-25}{obterValor(entrada),6}");
        }
    }
}
