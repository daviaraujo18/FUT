using System.Globalization;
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
    // Protegido por _lock (Bug 1 do Bug Finder, Sprint 6): partidas paralelas
    // (Task.WhenAll, Tarefa 6.7) publicam eventos concorrentemente a partir de
    // múltiplas threads; List<T> não é thread-safe e perdia ~15-20% dos
    // eventos sob publicação concorrente real.
    private readonly List<EventoDePartida> _eventosAcumulados = new();
    private readonly object _lock = new();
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
        DerivarEstatisticasJogadores(ObterSnapshotEventos());

    /// <summary>
    /// Cópia consistente, sob lock, do log de <c>EventoDePartida</c> acumulado
    /// até o momento via assinatura do <see cref="IEventBus"/> (somente
    /// leitura). Tarefa 9.4: permite ao <c>SeasonLoopOrquestrador</c>/consumidores
    /// consultar o log completo da temporada e filtrá-lo por <c>MatchId</c>
    /// (L15/ADR-009) reaproveitando 100% a acumulação já existente deste tipo
    /// (RN-09) — nenhuma reimplementação de agregação, apenas exposição do
    /// estado interno já protegido por lock.
    /// </summary>
    public IReadOnlyList<EventoDePartida> EventosAcumulados => ObterSnapshotEventos();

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
    /// interno da partida. Protegido por lock — assinado por múltiplas
    /// partidas rodando em paralelo (Tarefa 6.7, ADR-005).
    /// </summary>
    private void OnEventoDePartida(EventoDePartida evento)
    {
        lock (_lock)
        {
            _eventosAcumulados.Add(evento);
        }
    }

    /// <summary>
    /// Cópia consistente do log acumulado até o momento, tomada sob lock,
    /// para derivação segura fora da seção crítica.
    /// </summary>
    private IReadOnlyList<EventoDePartida> ObterSnapshotEventos()
    {
        lock (_lock)
        {
            return _eventosAcumulados.ToList();
        }
    }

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

        // Bug 3 (Bug Finder, Sprint 6): minutos jogados são acumulados
        // POR PARTIDA (MatchId) e depois somados entre partidas — nunca
        // aplicados uma única vez para o log inteiro, já que o log pode
        // acumular eventos de múltiplas partidas de uma temporada (o
        // EstatisticaAggregator é um IEventBusSubscriber de vida longa).
        var minutosExplicitosPorPartida = new Dictionary<(ulong MatchId, JogadorId Jogador), int>();
        var jogadoresPorPartida = new Dictionary<ulong, HashSet<JogadorId>>();

        EstatisticaJogador ObterOuCriar(JogadorId id) =>
            estatisticas.TryGetValue(id, out var existente) ? existente : EstatisticaJogador.Inicial(id);

        void RegistrarParticipacao(JogadorId? id)
        {
            if (id is { } jogadorId && !estatisticas.ContainsKey(jogadorId))
                estatisticas[jogadorId] = EstatisticaJogador.Inicial(jogadorId);
        }

        void RegistrarParticipacaoNaPartida(ulong matchId, JogadorId? id)
        {
            if (id is not { } jogadorId)
                return;

            if (!jogadoresPorPartida.TryGetValue(matchId, out var jogadoresDaPartida))
            {
                jogadoresDaPartida = new HashSet<JogadorId>();
                jogadoresPorPartida[matchId] = jogadoresDaPartida;
            }

            jogadoresDaPartida.Add(jogadorId);
        }

        // Iteração em ORDEM CANÔNICA (ver EmOrdemCanonica): a derivação é
        // sensível a ordem apenas para minutos por substituição (último
        // evento de substituição do jogador vence), então processar o log
        // sempre na mesma ordem canônica — independente da ordem de chegada —
        // garante RN-09 (resumo independe da ordem do log) e RN-30
        // (determinismo) também para essa métrica.
        foreach (var evento in EmOrdemCanonica(eventos))
        {
            // Qualquer evento que referencie um jogador conta como participação
            // (garante ausência de estatísticas fantasmas para quem nunca aparece).
            RegistrarParticipacao(evento.AutorId);
            RegistrarParticipacao(evento.AlvoId);
            RegistrarParticipacaoNaPartida(evento.MatchId, evento.AutorId);
            RegistrarParticipacaoNaPartida(evento.MatchId, evento.AlvoId);

            switch (evento.Tipo)
            {
                // Correção pós-Sprint 9 (Bug Finder, BF9-9): gols marcados em
                // disputa de pênaltis (TipoEvento.Gol com Metadata["tipo"] ==
                // "penalti_disputa", anexado SEMPRE pelo KnockoutRulesHandler)
                // não contam para a artilharia (padrão de futebol: o placar da
                // disputa é separado do placar da partida). O jogador ainda
                // registra participação nos minutos jogados (evento segue no
                // log), apenas o gol de disputa é excluído da contagem.
                case TipoEvento.Gol when evento.AutorId is { } autorGol && !EhGolDeDisputaDePenaltis(evento):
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
                        minutosExplicitosPorPartida[(evento.MatchId, jogadorSaida)] =
                            (int)Math.Round(minutoSaida, MidpointRounding.AwayFromZero);

                    if (evento.Metadata is { } metadata
                        && metadata.TryGetValue("jogador_entrada", out var valorEntrada)
                        && valorEntrada is string textoEntrada
                        && Guid.TryParse(textoEntrada, out var guidEntrada))
                    {
                        var jogadorEntrada = new JogadorId(guidEntrada);
                        RegistrarParticipacao(jogadorEntrada);
                        RegistrarParticipacaoNaPartida(evento.MatchId, jogadorEntrada);
                        int minutosRestantes = (int)Math.Round(
                            Math.Max(0, duracaoTotalMinutos - minutoSaida),
                            MidpointRounding.AwayFromZero);
                        minutosExplicitosPorPartida[(evento.MatchId, jogadorEntrada)] = minutosRestantes;
                    }

                    break;
            }
        }

        // Minutos jogados: por partida, explícitos (substituição) sobrepõem o
        // padrão de duração total (bom senso — ainda não há substituições
        // completas); o total do jogador é a SOMA dos minutos de cada
        // partida em que ele participou (Bug 3) — nunca um valor fixo
        // aplicado uma única vez ao log inteiro.
        foreach (var jogadorId in estatisticas.Keys.ToList())
        {
            int totalMinutos = 0;

            foreach (var (matchId, jogadoresDaPartida) in jogadoresPorPartida)
            {
                if (!jogadoresDaPartida.Contains(jogadorId))
                    continue;

                totalMinutos += minutosExplicitosPorPartida.TryGetValue((matchId, jogadorId), out var minutosSubstituicao)
                    ? minutosSubstituicao
                    : duracaoTotalMinutos;
            }

            estatisticas[jogadorId] = estatisticas[jogadorId].ComMinutosJogados(totalMinutos);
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

        foreach (var evento in eventos)
        {
            if (evento.ClubeId is { } clubeId && !estatisticas.ContainsKey(clubeId))
                estatisticas[clubeId] = EstatisticaClube.Inicial(clubeId);

            switch (evento.Tipo)
            {
                // Mesma correção de BF9-9 do DerivarEstatisticasJogadores: gols
                // de disputa de pênaltis não contam como gols pró de clube.
                case TipoEvento.Gol when evento.ClubeId is { } clubeGol && !EhGolDeDisputaDePenaltis(evento):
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
            }
        }

        // Gols contra (Bug 2 — Bug Finder, Sprint 6) e Posse (Bug 4 original +
        // achado novo de concorrência intercalada — Bug Finder, Sprint 6):
        // ambos calculados POR PARTIDA, agrupando os eventos por MatchId
        // (mesmo padrão) — nunca com estado "global" compartilhado entre
        // partidas diferentes. O log pode acumular eventos de múltiplas
        // partidas rodando em paralelo (Tarefa 6.7, ADR-005), o que faz com
        // que eventos de MatchId distintos cheguem INTERCALADOS no log
        // compartilhado (A, B, A, B, ...) — não apenas em blocos sequenciais
        // (partida 1 termina, depois partida 2 começa). Um cálculo de posse
        // com "último clube com posse"/"último timestamp" únicos e globais
        // comparava, a cada alternância de MatchId entre eventos
        // consecutivos, timestamps de partidas diferentes (cada uma reinicia
        // do zero) — zerando/corrompendo silenciosamente o resultado. A
        // correção agrupa por MatchId e processa cada partida com seu
        // próprio estado local de posse, isolado das demais.
        var eventosPorPartida = eventos.GroupBy(e => e.MatchId).ToList();
        foreach (var grupoPartida in eventosPorPartida)
        {
            ClubeParticipanteId? clubePosseAnterior = null;
            long timestampPosseAnterior = 0;
            EventoDePartida? ultimoEventoDaPartida = null;

            // Ordenação defensiva CANÔNICA por TimestampTick (hardening
            // preventivo, Sprint 6 + correção pós-Sprint 9 — família BF9-2):
            // o cálculo de posse depende de processar os eventos em ordem
            // cronológica dentro de cada partida. Hoje o log chega sempre na
            // ordem correta (laço síncrono único por partida), mas a função é
            // pública/pura e pode vir a ser alimentada por logs de
            // persistência, replay ou merge de múltiplas fontes, onde a ordem
            // de chegada pode não coincidir com a ordem cronológica — nesse
            // caso, um evento de fechamento (ex.: ApitoFinal) chegando antes
            // de um evento intermediário de Posse zerava/corrompia
            // silenciosamente o segmento pendente. Desde o BF9-5 (ClubeId
            // populado na origem), dois eventos Posse de clubes DIFERENTES no
            // mesmo TimestampTick tornaram a posse sensível ao desempate do
            // OrderBy estável (ordem de chegada); EmOrdemCanonica substitui
            // esse desempate por uma chave determinística derivada apenas dos
            // dados do evento — o log original e qualquer permutação dele
            // produzem a MESMA sequência de agregação (RN-09/RN-30).
            foreach (var evento in EmOrdemCanonica(grupoPartida))
            {
                if (evento.Tipo == TipoEvento.Posse && evento.ClubeId is { } clubePosseAtual)
                {
                    if (clubePosseAnterior is { } anterior)
                    {
                        long ticks = evento.TimestampTick - timestampPosseAnterior;
                        if (ticks > 0)
                            estatisticas[anterior] = ObterOuCriar(anterior).AcumularPosse(ticks);
                    }

                    clubePosseAnterior = clubePosseAtual;
                    timestampPosseAnterior = evento.TimestampTick;
                }

                ultimoEventoDaPartida = evento;
            }

            // Fecha o segmento de posse pendente no último evento DESTA
            // partida (nunca no último evento do log inteiro, nem no
            // primeiro evento de outra partida — o que geraria delta
            // negativo ou misturaria bases de tempo diferentes).
            if (clubePosseAnterior is { } clubeFechamento && ultimoEventoDaPartida is { } ultimo)
            {
                long ticksFechamento = ultimo.TimestampTick - timestampPosseAnterior;
                if (ticksFechamento > 0)
                    estatisticas[clubeFechamento] = ObterOuCriar(clubeFechamento).AcumularPosse(ticksFechamento);
            }
        }

        foreach (var grupoPartida in eventosPorPartida)
        {
            var clubesDaPartida = grupoPartida
                .Where(e => e.ClubeId is not null)
                .Select(e => e.ClubeId!.Value)
                .Distinct()
                .ToList();

            foreach (var eventoGol in grupoPartida.Where(e =>
                e.Tipo == TipoEvento.Gol && e.ClubeId is not null && !EhGolDeDisputaDePenaltis(e)))
            {
                var clubeMarcador = eventoGol.ClubeId!.Value;
                foreach (var outroClube in clubesDaPartida.Where(c => !c.Equals(clubeMarcador)))
                    estatisticas[outroClube] = estatisticas[outroClube].RegistrarGolContra();
            }
        }

        // Posse aproximada: percentual sobre o total de ticks acumulados por
        // todos os clubes com pelo menos uma janela de posse detectada.
        var clubes = estatisticas.Keys.ToList();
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

    /// <summary>
    /// Ordem canônica de agregação (RN-09/RN-30 — família BF9-2): ordena os
    /// eventos por <see cref="EventoDePartida.TimestampTick"/> e desempata por
    /// uma chave composta derivada EXCLUSIVAMENTE dos dados do próprio evento
    /// (<c>MatchId</c>, <c>Tipo</c>, <c>ClubeId</c>, <c>AutorId</c>, <c>AlvoId</c>,
    /// <c>PosX</c>, <c>PosY</c>, <c>Descricao</c> em ordem ordinal e metadata
    /// serializada em ordem canônica de chave) — NUNCA pela posição de chegada
    /// no log. Qualquer permutação do MESMO multiconjunto de eventos produz a
    /// MESMA sequência canônica; logo as agregações sensíveis a ordem (posse
    /// por clube, minutos por substituição) independem da ordem de chegada
    /// (RN-09) e são determinísticas (RN-30).
    ///
    /// <para>
    /// Eventos com chave totalmente idêntica são indistinguíveis para a
    /// agregação (ex.: dois <c>Posse</c> do mesmo clube no mesmo tick produzem
    /// delta zero em qualquer ordem relativa) — sua ordem relativa é
    /// irrelevante e, portanto, não entra na chave.
    /// </para>
    ///
    /// <para>
    /// <b>Critério canônico da família BF9-2:</b> exposto publicamente (Tarefa
    /// 10.5) para que <c>Debug.EventLogFormatter</c> aplique o MESMO desempate,
    /// tornando o texto de apresentação independente da ordem de chegada em
    /// ticks empatados — reaproveitado diretamente, nunca duplicado por
    /// cópia-e-cola.
    /// </para>
    /// </summary>
    public static IEnumerable<EventoDePartida> EmOrdemCanonica(IEnumerable<EventoDePartida> eventos)
    {
        return eventos
            .OrderBy(e => e.TimestampTick)
            .ThenBy(e => e.MatchId)
            .ThenBy(e => (int)e.Tipo)
            .ThenBy(e => e.ClubeId?.Value ?? Guid.Empty)
            .ThenBy(e => e.AutorId?.Value ?? Guid.Empty)
            .ThenBy(e => e.AlvoId?.Value ?? Guid.Empty)
            .ThenBy(e => e.PosX)
            .ThenBy(e => e.PosY)
            .ThenBy(e => e.Descricao, StringComparer.Ordinal)
            .ThenBy(e => SerializarMetadata(e.Metadata));
    }

    /// <summary>
    /// Serializa o metadata em ordem canônica de chave (ordinal) e valores em
    /// cultura invariante, para uso como último critério do desempate canônico
    /// (<see cref="EmOrdemCanonica"/>). Dois eventos com metadata idêntica
    /// serializam para a mesma string (chave não distingue); metadata nulo ou
    /// vazio serializa para vazio.
    /// </summary>
    private static string SerializarMetadata(IReadOnlyDictionary<string, object>? metadata)
    {
        if (metadata is null || metadata.Count == 0)
            return string.Empty;

        return string.Join("|",
            metadata
                .OrderBy(kv => kv.Key, StringComparer.Ordinal)
                .Select(kv => $"{kv.Key}={Convert.ToString(kv.Value, CultureInfo.InvariantCulture)}"));
    }

    /// <summary>
    /// Identifica um gol marcado em disputa de pênaltis (mata-mata): evento
    /// <see cref="TipoEvento.Gol"/> cujo metadata contém
    /// <c>["tipo"] == "penalti_disputa"</c> — anexado SEMPRE pelo
    /// <c>KnockoutRulesHandler</c>, mesmo fora do modo debug (correção pós-Sprint 9,
    /// BF9-9). É deliberadamente distinto de um pênalti em jogo normal
    /// (metadata <c>["tipo"] == "penalti"</c>), que conta normalmente.
    /// </summary>
    private static bool EhGolDeDisputaDePenaltis(EventoDePartida evento)
    {
        return evento.Metadata is { } metadata
            && metadata.TryGetValue("tipo", out var tipo)
            && tipo is string texto
            && texto == "penalti_disputa";
    }
}
