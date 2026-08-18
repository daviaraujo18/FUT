using FutSimulator.MatchEngine;
using FutSimulator.Stats;

namespace FutSimulator.Debug;

/// <summary>
/// Converte uma lista de <see cref="EventoDePartida"/> em um log textual
/// legível, ordenado cronologicamente, no formato:
/// <c>[45' 1T] Gol — {Descricao} | Placar: 1x0</c> (RF-29, NFR-05).
/// </summary>
/// <remarks>
/// <para>
/// Reaproveita <see cref="EventoDePartida.Descricao"/> como narrativa do
/// evento em vez de reconstruí-la do zero: a Match Engine já publica
/// descrições legíveis (ex.: "Gol do mandante (...)!") desde a Sprint 4, e o
/// formatter não tem acesso a nomes de jogador/clube — apenas aos IDs brutos
/// em <see cref="EventoDePartida"/> — então reconstruir a narrativa duplicaria
/// informação já existente sem ganho real (RN-06, RN-09: nunca acessa
/// <c>MatchState</c> diretamente, deriva exclusivamente do log de eventos).
/// </para>
/// <para>
/// <b>Minuto e tempo (1T/2T):</b> derivados de <see cref="EventoDePartida.TimestampTick"/>
/// assumindo a convenção de <c>Clock</c> (45min = 2700s por tempo). Eventos de
/// prorrogação/pênaltis (<see cref="TipoEvento.InicioProrrogacao"/>,
/// <see cref="TipoEvento.FimProrrogacao"/>, <see cref="TipoEvento.InicioPenaltis"/>,
/// <see cref="TipoEvento.FimPenaltis"/>) usam uma base de tempo diferente
/// (tempo real acumulado, ver <c>MatchController.IniciarProrrogacao</c>) e por
/// isso recebem as tags "PROR"/"PEN" em vez de "1T"/"2T".
/// </para>
/// <para>
/// <b>Limitação conhecida:</b> eventos do 1º tempo durante o acréscimo (tempo
/// decorrido &gt;= 2700s, antes da virada oficial para o 2º tempo) podem ser
/// exibidos como "2T" por ambiguidade inerente ao modelo de dados — o relógio
/// da partida não é serializado junto de <see cref="EventoDePartida"/>. Débito
/// aceitável para o escopo desta tarefa (P, 2 pontos).
/// </para>
/// <para>
/// <b>Placar:</b> quando a partida roda com <c>modoDebug = true</c>, o evento
/// de <see cref="TipoEvento.Gol"/> traz o placar já computado em
/// <c>Metadata["placar_mandante"]</c>/<c>Metadata["placar_visitante"]</c>
/// (ver <c>MatchController</c>) — usado como fonte autoritativa. Sem
/// <c>modoDebug</c>, o formatter deriva o lado do gol por heurística de texto
/// em <see cref="EventoDePartida.Descricao"/> ("mandante"/"visitante"); quando
/// nenhuma das duas fontes permite identificar o lado (ex.: gol de pênalti em
/// jogo corrido ou em disputa de pênaltis, cuja descrição não menciona o
/// lado), o gol é contabilizado no total mas não altera o placar por lado —
/// limitação aceitável dado que o formatter nunca acessa <c>MatchState</c>.
/// </para>
/// </remarks>
public static class EventLogFormatter
{
    private const int SegundosPorTempo = 2700; // 45 min

    /// <summary>
    /// Formata a lista de eventos em texto legível, ordenado por tempo de
    /// jogo (<see cref="EventoDePartida.TimestampTick"/>), uma linha por
    /// evento.
    /// </summary>
    /// <remarks>
    /// <b>Desempate canônico (BF9-2, Tarefa 10.5):</b> eventos com o mesmo
    /// <see cref="EventoDePartida.TimestampTick"/> são desempatados pelo
    /// MESMO critério canônico completo já usado por
    /// <see cref="EstatisticaAggregator.EmOrdemCanonica"/> (reaproveitado
    /// diretamente, nunca duplicado por cópia-e-cola) — garante que a
    /// narrativa textual exibida ao usuário nunca varie entre duas
    /// formatações do mesmo multiconjunto de eventos, independente da ordem
    /// de chegada (RN-09, RN-30, NFR-05).
    /// </remarks>
    /// <param name="eventos">Eventos da partida (ordem de entrada irrelevante).</param>
    /// <returns>Texto com uma linha por evento, separadas por quebra de linha.</returns>
    public static string Formatar(IEnumerable<EventoDePartida> eventos)
    {
        ArgumentNullException.ThrowIfNull(eventos);

        var ordenados = EstatisticaAggregator.EmOrdemCanonica(eventos).ToList();
        var linhas = new List<string>(ordenados.Count);

        int placarMandante = 0;
        int placarVisitante = 0;

        foreach (var evento in ordenados)
        {
            if (evento.Tipo == TipoEvento.Gol)
            {
                (placarMandante, placarVisitante) = AtualizarPlacar(evento, placarMandante, placarVisitante);
            }

            linhas.Add(FormatarLinha(evento, placarMandante, placarVisitante));
        }

        return string.Join(Environment.NewLine, linhas);
    }

    private static string FormatarLinha(EventoDePartida evento, int placarMandante, int placarVisitante)
    {
        var (minuto, tag) = DerivarMinutoETag(evento.Tipo, evento.TimestampTick);
        string rotulo = RotuloTipoEvento(evento.Tipo);

        return $"[{minuto}' {tag}] {rotulo} — {evento.Descricao} | Placar: {placarMandante}x{placarVisitante}";
    }

    private static (int PlacarMandante, int PlacarVisitante) AtualizarPlacar(
        EventoDePartida evento, int placarMandante, int placarVisitante)
    {
        // Fonte autoritativa: placar já computado pela Match Engine (modoDebug=true).
        if (evento.Metadata is { } metadata
            && metadata.TryGetValue("placar_mandante", out var pm)
            && metadata.TryGetValue("placar_visitante", out var pv)
            && pm is IConvertible && pv is IConvertible)
        {
            return (Convert.ToInt32(pm), Convert.ToInt32(pv));
        }

        // Fallback: heurística de texto sobre a Descricao (sem modoDebug).
        if (evento.Descricao.Contains("mandante", StringComparison.OrdinalIgnoreCase))
            return (placarMandante + 1, placarVisitante);

        if (evento.Descricao.Contains("visitante", StringComparison.OrdinalIgnoreCase))
            return (placarMandante, placarVisitante + 1);

        // Lado indeterminável (ex.: gol de pênalti sem indicação textual do lado) — mantém placar inalterado.
        return (placarMandante, placarVisitante);
    }

    private static (int Minuto, string Tag) DerivarMinutoETag(TipoEvento tipo, long timestampTick)
    {
        long totalSegundos = timestampTick / 1000;

        if (tipo is TipoEvento.InicioProrrogacao or TipoEvento.FimProrrogacao)
            return ((int)(totalSegundos / 60) + 1, "PROR");

        if (tipo is TipoEvento.InicioPenaltis or TipoEvento.FimPenaltis)
            return ((int)(totalSegundos / 60) + 1, "PEN");

        if (totalSegundos < SegundosPorTempo)
            return ((int)(totalSegundos / 60) + 1, "1T");

        long segundosNoSegundoTempo = totalSegundos - SegundosPorTempo;
        return (45 + (int)(segundosNoSegundoTempo / 60) + 1, "2T");
    }

    private static string RotuloTipoEvento(TipoEvento tipo) => tipo switch
    {
        TipoEvento.ApitoInicial => "Apito Inicial",
        TipoEvento.ApitoFinal => "Apito Final",
        TipoEvento.Passe => "Passe",
        TipoEvento.Finalizacao => "Finalização",
        TipoEvento.Gol => "Gol",
        TipoEvento.Defesa => "Defesa",
        TipoEvento.Posse => "Posse de Bola",
        TipoEvento.Falta => "Falta",
        TipoEvento.Substituicao => "Substituição",
        TipoEvento.Impedimento => "Impedimento",
        TipoEvento.Escanteio => "Escanteio",
        TipoEvento.Lateral => "Lateral",
        TipoEvento.TiroDeMeta => "Tiro de Meta",
        TipoEvento.CartaoAmarelo => "Cartão Amarelo",
        TipoEvento.CartaoVermelho => "Cartão Vermelho",
        TipoEvento.Penalti => "Pênalti",
        TipoEvento.InicioSegundoTempo => "Início do 2º Tempo",
        TipoEvento.Acrescimo => "Acréscimo",
        TipoEvento.BolaFora => "Bola Fora",
        TipoEvento.InicioProrrogacao => "Início da Prorrogação",
        TipoEvento.FimProrrogacao => "Fim da Prorrogação",
        TipoEvento.InicioPenaltis => "Início dos Pênaltis",
        TipoEvento.FimPenaltis => "Fim dos Pênaltis",
        // Fallback genérico para tipos futuros ainda não mapeados (não deve quebrar o formatter).
        _ => tipo.ToString()
    };
}
