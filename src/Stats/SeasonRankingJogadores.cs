using FutSimulator.Core;
using FutSimulator.MatchEngine;

namespace FutSimulator.Stats;

/// <summary>
/// Entrada individual de um ranking de jogadores: o jogador e o valor pelo
/// qual o ranking está ordenado (gols, assistências, cartões ou minutos,
/// conforme o ranking em questão).
/// </summary>
public readonly record struct RankingJogadorEntrada(JogadorId JogadorId, int Valor);

/// <summary>
/// Ranking final de jogadores de uma temporada completa (Tarefa 9.2),
/// derivado do log agregado de <c>EventoDePartida</c> de todas as partidas
/// da temporada via <see cref="EstatisticaAggregator.DerivarEstatisticasJogadores"/>
/// (RN-09 — estatísticas derivadas exclusivamente do log de eventos).
/// </summary>
/// <remarks>
/// <para>
/// Função pura e idempotente (RN-09, RN-30): dado o mesmo log completo de
/// eventos, <see cref="Derivar"/> produz sempre o mesmo resultado, incluindo
/// a mesma ordem — os empates são resolvidos por <c>JogadorId</c> ascendente,
/// nunca pela ordem de inserção do dicionário retornado por
/// <c>DerivarEstatisticasJogadores</c>, que não é garantida.
/// </para>
/// <para>
/// <c>RankingAssistencias</c> é retornado sempre vazio: <c>EstatisticaJogador.Assistencias</c>
/// permanece estruturalmente zerada desde a Sprint 6 (o vínculo Passe→Gol não
/// existe no log de eventos da Match Engine). Como nenhum jogador tem
/// assistências &gt; 0, nenhum jogador entra nesse ranking — mesma regra de
/// "sem estatísticas fantasmas" aplicada aos demais rankings. Resolver essa
/// limitação está fora do escopo desta tarefa (reabriria a Match Engine).
/// </para>
/// </remarks>
public sealed class SeasonRankingJogadores
{
    public IReadOnlyList<RankingJogadorEntrada> RankingArtilharia { get; }
    public IReadOnlyList<RankingJogadorEntrada> RankingAssistencias { get; }
    public IReadOnlyList<RankingJogadorEntrada> RankingCartoesAmarelos { get; }
    public IReadOnlyList<RankingJogadorEntrada> RankingCartoesVermelhos { get; }
    public IReadOnlyList<RankingJogadorEntrada> RankingMinutosJogados { get; }

    private SeasonRankingJogadores(
        IReadOnlyList<RankingJogadorEntrada> rankingArtilharia,
        IReadOnlyList<RankingJogadorEntrada> rankingAssistencias,
        IReadOnlyList<RankingJogadorEntrada> rankingCartoesAmarelos,
        IReadOnlyList<RankingJogadorEntrada> rankingCartoesVermelhos,
        IReadOnlyList<RankingJogadorEntrada> rankingMinutosJogados)
    {
        RankingArtilharia = rankingArtilharia;
        RankingAssistencias = rankingAssistencias;
        RankingCartoesAmarelos = rankingCartoesAmarelos;
        RankingCartoesVermelhos = rankingCartoesVermelhos;
        RankingMinutosJogados = rankingMinutosJogados;
    }

    /// <summary>
    /// Deriva os rankings finais de temporada a partir do log completo de
    /// <c>EventoDePartida</c> de toda a temporada (todas as partidas de
    /// todos os torneios já disputados).
    /// </summary>
    /// <param name="eventos">Log completo de eventos da temporada, em ordem cronológica.</param>
    /// <param name="duracaoTotalMinutos">
    /// Repassado a <see cref="EstatisticaAggregator.DerivarEstatisticasJogadores"/>
    /// como duração padrão de partida (bom senso — mesma limitação de
    /// substituições incompletas herdada da Sprint 6).
    /// </param>
    public static SeasonRankingJogadores Derivar(
        IReadOnlyList<EventoDePartida> eventos,
        int duracaoTotalMinutos = 90)
    {
        ArgumentNullException.ThrowIfNull(eventos);

        var estatisticas = EstatisticaAggregator.DerivarEstatisticasJogadores(eventos, duracaoTotalMinutos);

        return new SeasonRankingJogadores(
            rankingArtilharia: Ordenar(estatisticas.Values, e => e.Gols),
            rankingAssistencias: Ordenar(estatisticas.Values, e => e.Assistencias),
            rankingCartoesAmarelos: Ordenar(estatisticas.Values, e => e.CartoesAmarelos),
            rankingCartoesVermelhos: Ordenar(estatisticas.Values, e => e.CartoesVermelhos),
            rankingMinutosJogados: Ordenar(estatisticas.Values, e => e.MinutosJogados));
    }

    /// <summary>
    /// Ordena por valor decrescente e, em caso de empate, por
    /// <c>JogadorId</c> ascendente (critério de desempate determinístico
    /// explícito — RN-09, RN-30). Jogadores com valor zero são excluídos:
    /// mesma regra de "sem estatísticas fantasmas" já aplicada a
    /// <c>EstatisticaJogador</c>/<c>EstatisticaAggregator</c> desde a Sprint 6.
    /// </summary>
    private static IReadOnlyList<RankingJogadorEntrada> Ordenar(
        IEnumerable<EstatisticaJogador> estatisticas,
        Func<EstatisticaJogador, int> seletorValor)
    {
        return estatisticas
            .Where(e => seletorValor(e) > 0)
            .Select(e => new RankingJogadorEntrada(e.JogadorId, seletorValor(e)))
            .OrderByDescending(entrada => entrada.Valor)
            .ThenBy(entrada => entrada.JogadorId.Value)
            .ToList();
    }
}
