using FutSimulator.Core;
using FutSimulator.MatchEngine;
using FutSimulator.Season;

namespace FutSimulator.Stats;

/// <summary>
/// Deriva <see cref="EstatisticaJogador"/> e <see cref="EstatisticaClube"/>
/// exclusivamente a partir do log de <c>EventoDePartida</c> (RF-20, RN-09,
/// NFR-05) — nunca a partir de acesso direto ao <c>MatchState</c> privado da
/// Match Engine. As agregações estáticas (<see cref="DerivarEstatisticasJogadores"/>,
/// <see cref="DerivarEstatisticasClubes"/>) são puras: recalcular sobre o
/// mesmo log produz sempre o mesmo resultado (idempotência).
/// </summary>
public sealed class EstatisticaAggregator : IEventBusSubscriber
{
    private readonly List<EventoDePartida> _eventosAcumulados = new();
    private readonly Action<EventoDePartida> _handlerEventoDePartida;

    public EstatisticaAggregator()
    {
        _handlerEventoDePartida = OnEventoDePartida;
    }

    /// <summary>
    /// Estatísticas de jogadores derivadas do log acumulado via assinatura do
    /// <see cref="IEventBus"/> até o momento (somente leitura).
    /// </summary>
    public IReadOnlyDictionary<JogadorId, EstatisticaJogador> EstatisticasJogadores =>
        DerivarEstatisticasJogadores(_eventosAcumulados);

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
    /// Handler read-only: apenas acumula o evento publicado para derivação
    /// posterior. Nunca escreve de volta no barramento nem acessa o estado
    /// interno da partida.
    /// </summary>
    private void OnEventoDePartida(EventoDePartida evento) => _eventosAcumulados.Add(evento);

    /// <summary>
    /// Deriva as estatísticas individuais de todos os jogadores que
    /// aparecerem (como autor ou alvo) em ao menos um evento do log — jogador
    /// sem qualquer participação não aparece no resultado (sem estatísticas
    /// fantasmas).
    /// </summary>
    /// <param name="eventos">Log completo de eventos, em ordem cronológica.</param>
    /// <param name="duracaoTotalMinutos">
    /// Duração total da partida em minutos, usada como minutos jogados padrão
    /// para jogadores sem evento de substituição associado (bom senso — a
    /// Match Engine ainda não emite substituições completas nesta sprint).
    /// </param>
    public static IReadOnlyDictionary<JogadorId, EstatisticaJogador> DerivarEstatisticasJogadores(
        IReadOnlyList<EventoDePartida> eventos,
        int duracaoTotalMinutos = 90)
    {
        ArgumentNullException.ThrowIfNull(eventos);
        if (duracaoTotalMinutos < 0)
            throw new ArgumentOutOfRangeException(nameof(duracaoTotalMinutos), "DuracaoTotalMinutos não pode ser negativo.");

        var estatisticas = new Dictionary<JogadorId, EstatisticaJogador>();
        var minutosExplicitos = new Dictionary<JogadorId, int>();

        EstatisticaJogador ObterOuCriar(JogadorId id) =>
            estatisticas.TryGetValue(id, out var existente) ? existente : EstatisticaJogador.Inicial(id);

        void RegistrarParticipacao(JogadorId? id)
        {
            if (id is { } jogadorId && !estatisticas.ContainsKey(jogadorId))
                estatisticas[jogadorId] = EstatisticaJogador.Inicial(jogadorId);
        }

        foreach (var evento in eventos)
        {
            // Qualquer evento que referencie um jogador conta como participação
            // (garante ausência de estatísticas fantasmas para quem nunca aparece).
            RegistrarParticipacao(evento.AutorId);
            RegistrarParticipacao(evento.AlvoId);

            switch (evento.Tipo)
            {
                case TipoEvento.Gol when evento.AutorId is { } autorGol:
                    estatisticas[autorGol] = ObterOuCriar(autorGol).RegistrarGol();
                    break;

                case TipoEvento.CartaoAmarelo when evento.AutorId is { } autorAmarelo:
                    estatisticas[autorAmarelo] = ObterOuCriar(autorAmarelo).RegistrarCartaoAmarelo();
                    break;

                case TipoEvento.CartaoVermelho when evento.AutorId is { } autorVermelho:
                    estatisticas[autorVermelho] = ObterOuCriar(autorVermelho).RegistrarCartaoVermelho();
                    break;

                case TipoEvento.Falta:
                    if (evento.AutorId is { } autorFalta)
                        estatisticas[autorFalta] = ObterOuCriar(autorFalta).RegistrarFaltaCometida();
                    if (evento.AlvoId is { } alvoFalta)
                        estatisticas[alvoFalta] = ObterOuCriar(alvoFalta).RegistrarFaltaSofrida();
                    break;

                case TipoEvento.Substituicao:
                    double minutoSaida = evento.TimestampTick / 60000.0;

                    if (evento.AlvoId is { } jogadorSaida)
                        minutosExplicitos[jogadorSaida] = (int)Math.Round(minutoSaida, MidpointRounding.AwayFromZero);

                    if (evento.Metadata is { } metadata
                        && metadata.TryGetValue("jogador_entrada", out var valorEntrada)
                        && valorEntrada is string textoEntrada
                        && Guid.TryParse(textoEntrada, out var guidEntrada))
                    {
                        var jogadorEntrada = new JogadorId(guidEntrada);
                        RegistrarParticipacao(jogadorEntrada);
                        int minutosRestantes = (int)Math.Round(
                            Math.Max(0, duracaoTotalMinutos - minutoSaida),
                            MidpointRounding.AwayFromZero);
                        minutosExplicitos[jogadorEntrada] = minutosRestantes;
                    }

                    break;
            }
        }

        // Minutos jogados: explícitos (substituição) sobrepõem o padrão de
        // duração total (bom senso — ainda não há substituições completas).
        foreach (var jogadorId in estatisticas.Keys.ToList())
        {
            int minutos = minutosExplicitos.TryGetValue(jogadorId, out var minutosSubstituicao)
                ? minutosSubstituicao
                : duracaoTotalMinutos;

            estatisticas[jogadorId] = estatisticas[jogadorId].ComMinutosJogados(minutos);
        }

        return estatisticas;
    }

    /// <summary>
    /// Deriva as estatísticas coletivas de todos os clubes que aparecerem
    /// (via <c>EventoDePartida.ClubeId</c>) em ao menos um evento do log.
    /// </summary>
    /// <param name="eventos">Log completo de eventos, em ordem cronológica.</param>
    public static IReadOnlyDictionary<ClubeParticipanteId, EstatisticaClube> DerivarEstatisticasClubes(
        IReadOnlyList<EventoDePartida> eventos)
    {
        ArgumentNullException.ThrowIfNull(eventos);

        var estatisticas = new Dictionary<ClubeParticipanteId, EstatisticaClube>();

        EstatisticaClube ObterOuCriar(ClubeParticipanteId id) =>
            estatisticas.TryGetValue(id, out var existente) ? existente : EstatisticaClube.Inicial(id);

        ClubeParticipanteId? clubePosseAnterior = null;
        long timestampPosseAnterior = 0;

        foreach (var evento in eventos)
        {
            if (evento.ClubeId is { } clubeId && !estatisticas.ContainsKey(clubeId))
                estatisticas[clubeId] = EstatisticaClube.Inicial(clubeId);

            switch (evento.Tipo)
            {
                case TipoEvento.Gol when evento.ClubeId is { } clubeGol:
                    estatisticas[clubeGol] = ObterOuCriar(clubeGol).RegistrarGolPro();
                    break;

                case TipoEvento.Finalizacao when evento.ClubeId is { } clubeFinalizacao:
                    estatisticas[clubeFinalizacao] = ObterOuCriar(clubeFinalizacao).RegistrarFinalizacao();
                    break;

                case TipoEvento.Escanteio when evento.ClubeId is { } clubeEscanteio:
                    estatisticas[clubeEscanteio] = ObterOuCriar(clubeEscanteio).RegistrarEscanteio();
                    break;

                case TipoEvento.Falta when evento.ClubeId is { } clubeFalta:
                    estatisticas[clubeFalta] = ObterOuCriar(clubeFalta).RegistrarFalta();
                    break;

                case TipoEvento.Posse when evento.ClubeId is { } clubePosseAtual:
                    if (clubePosseAnterior is { } anterior)
                    {
                        long ticks = evento.TimestampTick - timestampPosseAnterior;
                        if (ticks > 0)
                            estatisticas[anterior] = ObterOuCriar(anterior).AcumularPosse(ticks);
                    }

                    clubePosseAnterior = clubePosseAtual;
                    timestampPosseAnterior = evento.TimestampTick;
                    break;
            }
        }

        // Fecha o último segmento de posse até o último evento do log.
        if (clubePosseAnterior is { } clubeFinal && eventos.Count > 0)
        {
            long ticksFinais = eventos[^1].TimestampTick - timestampPosseAnterior;
            if (ticksFinais > 0)
                estatisticas[clubeFinal] = ObterOuCriar(clubeFinal).AcumularPosse(ticksFinais);
        }

        // Gols contra: em uma partida de dois clubes, o gol de um é o gol
        // contra do outro. Cálculo feito por diferença sobre o log completo,
        // preservando idempotência (nenhum estado externo é necessário).
        var clubes = estatisticas.Keys.ToList();
        foreach (var clubeId in clubes)
        {
            int golsSofridos = clubes
                .Where(outroId => !outroId.Equals(clubeId))
                .Sum(outroId => estatisticas[outroId].GolsPro);

            estatisticas[clubeId] = estatisticas[clubeId].ComGolsContra(golsSofridos);
        }

        // Posse aproximada: percentual sobre o total de ticks acumulados por
        // todos os clubes com pelo menos uma janela de posse detectada.
        long totalTicks = estatisticas.Values.Sum(e => e.PosseTicksAcumulados);
        if (totalTicks > 0)
        {
            foreach (var clubeId in clubes)
            {
                double percentual = estatisticas[clubeId].PosseTicksAcumulados * 100.0 / totalTicks;
                estatisticas[clubeId] = estatisticas[clubeId].ComPosseAproximadaPercentual(percentual);
            }
        }

        return estatisticas;
    }
}
