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

        foreach (var evento in eventos)
        {
            // Qualquer evento que referencie um jogador conta como participação
            // (garante ausência de estatísticas fantasmas para quem nunca aparece).
            RegistrarParticipacao(evento.AutorId);
            RegistrarParticipacao(evento.AlvoId);
            RegistrarParticipacaoNaPartida(evento.MatchId, evento.AutorId);
            RegistrarParticipacaoNaPartida(evento.MatchId, evento.AlvoId);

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

            // Ordenação defensiva por TimestampTick (hardening preventivo,
            // Sprint 6): o cálculo de posse depende de processar os eventos
            // em ordem cronológica dentro de cada partida. Hoje o log chega
            // sempre na ordem correta (laço síncrono único por partida),
            // mas a função é pública/pura e pode vir a ser alimentada por
            // logs de persistência, replay ou merge de múltiplas fontes,
            // onde a ordem de chegada pode não coincidir com a ordem
            // cronológica — nesse caso, um evento de fechamento (ex.:
            // ApitoFinal) chegando antes de um evento intermediário de
            // Posse zerava/corrompia silenciosamente o segmento pendente.
            foreach (var evento in grupoPartida.OrderBy(e => e.TimestampTick))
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

            foreach (var eventoGol in grupoPartida.Where(e => e.Tipo == TipoEvento.Gol && e.ClubeId is not null))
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
}
