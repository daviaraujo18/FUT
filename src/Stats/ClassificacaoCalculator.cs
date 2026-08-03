using FutSimulator.Core;
using FutSimulator.MatchEngine;
using FutSimulator.Season;

namespace FutSimulator.Stats;

/// <summary>
/// Deriva a <see cref="Classificacao"/> de todos os clubes exclusivamente a
/// partir do log de <c>EventoDePartida</c> publicado pelo <see cref="IEventBus"/>
/// e do <c>MatchResult</c> de cada partida encerrada — nunca a partir de
/// acesso direto ao <c>MatchState</c> privado da Match Engine (RF-20, RN-09, RN-06).
/// </summary>
public sealed class ClassificacaoCalculator : IEventBusSubscriber
{
    // Protegido por _lock (Bug 1 do Bug Finder, Sprint 6): mesmo risco de
    // corrupção sob concorrência do EstatisticaAggregator — partidas
    // paralelas (Task.WhenAll, Tarefa 6.7) publicam eventos concorrentemente
    // a partir de múltiplas threads; Dictionary<TKey,TValue> não é thread-safe.
    private readonly Dictionary<ClubeParticipanteId, Classificacao> _classificacoes = new();
    private readonly Dictionary<ClubeParticipanteId, int> _golsAoVivo = new();
    private readonly object _lock = new();
    private readonly Action<EventoDePartida> _handlerEventoDePartida;

    public ClassificacaoCalculator()
    {
        _handlerEventoDePartida = OnEventoDePartida;
    }

    /// <summary>
    /// Classificação atual de todos os clubes já processados, somente leitura.
    /// Retorna uma cópia consistente tomada sob lock.
    /// </summary>
    public IReadOnlyDictionary<ClubeParticipanteId, Classificacao> Classificacoes
    {
        get
        {
            lock (_lock)
            {
                return new Dictionary<ClubeParticipanteId, Classificacao>(_classificacoes);
            }
        }
    }

    /// <inheritdoc/>
    public void Subscribe(IEventBus eventBus)
    {
        ArgumentNullException.ThrowIfNull(eventBus);
        eventBus.Subscribe(_handlerEventoDePartida);
    }

    /// <inheritdoc/>
    public void Unsubscribe(IEventBus eventBus)
    {
        ArgumentNullException.ThrowIfNull(eventBus);
        eventBus.Unsubscribe(_handlerEventoDePartida);
    }

    /// <summary>
    /// Handler read-only: apenas observa eventos <c>Gol</c> do log publicado
    /// pela Match Engine para acompanhamento incremental. Nunca escreve de
    /// volta no barramento nem acessa o estado interno da partida.
    /// </summary>
    private void OnEventoDePartida(EventoDePartida evento)
    {
        if (evento.Tipo != TipoEvento.Gol || evento.ClubeId is not { } clubeId)
            return;

        lock (_lock)
        {
            _golsAoVivo[clubeId] = _golsAoVivo.GetValueOrDefault(clubeId) + 1;
        }
    }

    /// <summary>
    /// Deriva a contagem de gols por clube exclusivamente do log de eventos de
    /// uma partida (eventos <c>Gol</c> com <c>ClubeId</c> preenchido) — usado
    /// para auditar/reconstruir o placar sem depender do <c>MatchState</c>.
    /// </summary>
    public static IReadOnlyDictionary<ClubeParticipanteId, int> DerivarGolsPorClube(
        IReadOnlyList<EventoDePartida> eventos)
    {
        ArgumentNullException.ThrowIfNull(eventos);

        var gols = new Dictionary<ClubeParticipanteId, int>();
        foreach (var evento in eventos)
        {
            if (evento.Tipo != TipoEvento.Gol || evento.ClubeId is not { } clubeId)
                continue;

            gols[clubeId] = gols.GetValueOrDefault(clubeId) + 1;
        }

        return gols;
    }

    /// <summary>
    /// Registra o resultado final de uma partida encerrada, atualizando a
    /// classificação de mandante e visitante exclusivamente a partir do
    /// <c>MatchResult.PlacarFinal</c> publicado — nunca de <c>MatchState.Score</c>.
    /// </summary>
    /// <param name="resultado">Resultado final da partida (placar e log de eventos).</param>
    /// <param name="mandanteId">Clube mandante da partida.</param>
    /// <param name="visitanteId">Clube visitante da partida.</param>
    public void RegistrarResultado(
        MatchResult resultado,
        ClubeParticipanteId mandanteId,
        ClubeParticipanteId visitanteId)
    {
        var golsMandante = resultado.PlacarFinal.Mandante;
        var golsVisitante = resultado.PlacarFinal.Visitante;

        lock (_lock)
        {
            var classificacaoMandante = _classificacoes.GetValueOrDefault(mandanteId, Classificacao.Inicial(mandanteId));
            var classificacaoVisitante = _classificacoes.GetValueOrDefault(visitanteId, Classificacao.Inicial(visitanteId));

            _classificacoes[mandanteId] = classificacaoMandante.RegistrarPartida(golsMandante, golsVisitante);
            _classificacoes[visitanteId] = classificacaoVisitante.RegistrarPartida(golsVisitante, golsMandante);
        }
    }
}
