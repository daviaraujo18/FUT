using FutSimulator.Core;
using FutSimulator.MatchEngine;

namespace FutSimulator.Stats;

/// <summary>
/// Rankings finais de jogadores de uma temporada completa (Tarefa 9.2, RF-08):
/// artilharia, assistências, cartões amarelos, cartões vermelhos e minutos
/// jogados — derivados exclusivamente do log agregado de <c>EventoDePartida</c>
/// de toda a temporada via <see cref="EstatisticaAggregator.DerivarEstatisticasJogadores"/>
/// (RN-09, RN-30), nunca de acesso direto ao <c>MatchState</c> da Match Engine
/// (RN-06).
/// </summary>
/// <remarks>
/// <para>
/// Derivação pura e idempotente: dado o mesmo log completo de eventos, produz
/// sempre o mesmo resultado (RN-09, RN-30). Jogador sem nenhuma participação
/// no log não aparece em nenhum ranking (mesmo padrão de
/// <see cref="EstatisticaJogador"/> — sem estatísticas fantasmas).
/// </para>
/// <para>
/// Critério de desempate declarado explicitamente: o valor do ranking é o
/// critério primário em ordem decrescente; em empate, o <see cref="JogadorId"/>
/// (Guid) é o critério secundário em ordem crescente — nunca a ordem de
/// inserção do dicionário de <see cref="EstatisticaAggregator"/>, que não é
/// garantida (RN-30).
/// </para>
/// <para>
/// <b>Limitação conhecida (desde a Sprint 6, fora de escopo da Tarefa 9.2):</b>
/// <see cref="EstatisticaJogador.Assistencias"/> permanece estruturalmente
/// zerada — o log de eventos ainda não carrega o vínculo explícito Passe→Gol.
/// O ranking de assistências existe e é exposto, mas toda entrada apresenta
/// <c>Assistencias = 0</c> até essa limitação ser resolvida em sprint futura
/// (não é escopo desta tarefa reabrir a Match Engine).
/// </para>
/// </remarks>
public readonly record struct SeasonRankingJogadores
{
    /// <summary>Jogadores ordenados por gols (artilharia), do maior para o menor.</summary>
    public IReadOnlyList<EstatisticaJogador> Artilharia { get; }

    /// <summary>
    /// Jogadores ordenados por assistências, do maior para o menor. Limitação
    /// conhecida (Sprint 6): toda entrada apresenta <c>Assistencias = 0</c> —
    /// ver documentação deste tipo.
    /// </summary>
    public IReadOnlyList<EstatisticaJogador> Assistencias { get; }

    /// <summary>Jogadores ordenados por cartões amarelos, do maior para o menor.</summary>
    public IReadOnlyList<EstatisticaJogador> CartoesAmarelos { get; }

    /// <summary>Jogadores ordenados por cartões vermelhos, do maior para o menor.</summary>
    public IReadOnlyList<EstatisticaJogador> CartoesVermelhos { get; }

    /// <summary>Jogadores ordenados por minutos jogados, do maior para o menor.</summary>
    public IReadOnlyList<EstatisticaJogador> MinutosJogados { get; }

    private SeasonRankingJogadores(
        IReadOnlyList<EstatisticaJogador> artilharia,
        IReadOnlyList<EstatisticaJogador> assistencias,
        IReadOnlyList<EstatisticaJogador> cartoesAmarelos,
        IReadOnlyList<EstatisticaJogador> cartoesVermelhos,
        IReadOnlyList<EstatisticaJogador> minutosJogados)
    {
        Artilharia = artilharia;
        Assistencias = assistencias;
        CartoesAmarelos = cartoesAmarelos;
        CartoesVermelhos = cartoesVermelhos;
        MinutosJogados = minutosJogados;
    }

    /// <summary>
    /// Deriva os cinco rankings a partir do log completo de eventos da
    /// temporada inteira, reaproveitando 100% da agregação de
    /// <see cref="EstatisticaAggregator.DerivarEstatisticasJogadores"/> —
    /// nenhuma lógica de agregação é reimplementada aqui (RF-08, RN-09).
    /// </summary>
    /// <param name="eventos">Log completo de <c>EventoDePartida</c> da temporada inteira.</param>
    /// <exception cref="ArgumentNullException">Quando <paramref name="eventos"/> é nulo.</exception>
    public static SeasonRankingJogadores Derivar(IReadOnlyList<EventoDePartida> eventos)
    {
        ArgumentNullException.ThrowIfNull(eventos);

        var estatisticas = EstatisticaAggregator.DerivarEstatisticasJogadores(eventos).Values;

        return new SeasonRankingJogadores(
            OrdenarPor(estatisticas, j => j.Gols),
            OrdenarPor(estatisticas, j => j.Assistencias),
            OrdenarPor(estatisticas, j => j.CartoesAmarelos),
            OrdenarPor(estatisticas, j => j.CartoesVermelhos),
            OrdenarPor(estatisticas, j => j.MinutosJogados));
    }

    /// <summary>
    /// Ordena as estatísticas pelo valor do ranking em ordem decrescente, com
    /// desempate declarado explicitamente (RN-30): em empate, o
    /// <see cref="JogadorId"/> (Guid) em ordem crescente — nunca a ordem de
    /// inserção do dicionário, que não é garantida.
    /// </summary>
    private static IReadOnlyList<EstatisticaJogador> OrdenarPor(
        IEnumerable<EstatisticaJogador> estatisticas,
        Func<EstatisticaJogador, int> obterValor)
    {
        return estatisticas
            .OrderByDescending(obterValor)
            .ThenBy(j => j.JogadorId.Value)
            .ToList();
    }
}
