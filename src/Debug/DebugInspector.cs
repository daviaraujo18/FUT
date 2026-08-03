using FutSimulator.Core;
using FutSimulator.MatchEngine;

namespace FutSimulator.Debug;

/// <summary>
/// Um único candidato avaliado pela Utility AI para uma decisão, com seu
/// score (RF-28). Espelha o conteúdo serializado em
/// <c>EventoDePartida.Metadata["candidatos"]</c>.
/// </summary>
/// <param name="Acao">Nome da ação candidata (ex.: "Passe", "Finalizar").</param>
/// <param name="Score">Score calculado pela Utility AI para esta ação (0-1).</param>
public readonly record struct AcaoCandidataScore(string Acao, double Score);

/// <summary>
/// Representa uma decisão de jogador completamente inspecionável: todos os
/// <see cref="AcaoCandidataScore"/> avaliados, a ação vencedora, seu score,
/// o fator dominante e o atributo-chave associado (RF-28, RN-05).
/// </summary>
public sealed record DecisaoDebugInfo(
    ulong MatchId,
    long TimestampTick,
    TipoEvento TipoEvento,
    JogadorId? AutorId,
    IReadOnlyList<AcaoCandidataScore> Candidatos,
    string AcaoEscolhida,
    double ScoreVencedor,
    string FatoresDominantes,
    string AtributoChave);

/// <summary>
/// Resultado de uma consulta ao <see cref="DebugInspector"/>. Distingue
/// explicitamente "nenhum dado disponível porque a partida não rodou em
/// modoDebug" de "modoDebug ativo, mas nenhuma decisão bate com o filtro"
/// (RF-28, critério de aceite: nunca falhar silenciosamente).
/// </summary>
public sealed record DebugConsultaResultado(
    bool Disponivel,
    string? Mensagem,
    IReadOnlyList<DecisaoDebugInfo> Decisoes)
{
    public static DebugConsultaResultado Indisponivel() => new(
        Disponivel: false,
        Mensagem: "Metadados de debug indisponíveis: a partida não foi executada com modoDebug=true.",
        Decisoes: Array.Empty<DecisaoDebugInfo>());

    public static DebugConsultaResultado ComDados(IReadOnlyList<DecisaoDebugInfo> decisoes) => new(
        Disponivel: true,
        Mensagem: null,
        Decisoes: decisoes);
}

/// <summary>
/// Assinante read-only do <see cref="IEventBus"/> (RF-22, RN-09) que expõe,
/// para qualquer decisão de jogador registrada durante a partida, a lista
/// completa de candidatos avaliados pela Utility AI com seus scores e o
/// fator vencedor (RF-28, RN-05). Nunca acessa <c>MatchState</c> diretamente
/// — toda a informação é derivada exclusivamente de
/// <see cref="EventoDePartida.Metadata"/>, já publicado pela Match Engine
/// desde a Sprint 5 (Tarefas 5.2/5.12) quando a partida roda com
/// <c>modoDebug = true</c>.
/// </summary>
public sealed class DebugInspector : IEventBusSubscriber
{
    private const string ChaveCandidatos = "candidatos";
    private const string ChaveAcaoEscolhida = "acao_escolhida";
    private const string ChaveScoreVencedor = "score_vencedor";
    private const string ChaveFatoresDominantes = "fatores_dominantes";
    private const string ChaveAtributoChave = "atributo_chave";

    // Protegido por _lock (Bug 1 do Bug Finder, Sprint 6): mesmo risco de
    // corrupção sob concorrência do EstatisticaAggregator/ClassificacaoCalculator
    // — partidas paralelas (Task.WhenAll, Tarefa 6.7) publicam eventos
    // concorrentemente a partir de múltiplas threads; List<T> não é thread-safe.
    private readonly List<EventoDePartida> _eventosAcumulados = new();
    private readonly object _lock = new();
    private readonly Action<EventoDePartida> _handlerEventoDePartida;

    public DebugInspector()
    {
        _handlerEventoDePartida = OnEventoDePartida;
    }

    /// <summary>
    /// Indica se ao menos um evento acumulado até o momento carrega os
    /// metadados de decisão da Utility AI — ou seja, se a partida foi
    /// executada com <c>modoDebug = true</c>.
    /// </summary>
    public bool ModoDebugAtivo => ObterSnapshotEventos().Any(TemMetadataDeDecisao);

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
    /// Consulta todas as decisões inspecionáveis acumuladas até o momento.
    /// </summary>
    /// <param name="matchId">
    /// Quando informado, restringe a consulta às decisões da partida
    /// identificada (Bug 🟠 do Bug Finder, Sprint 6: um único
    /// <see cref="DebugInspector"/> assinado a múltiplas partidas
    /// concorrentes — <c>Task.WhenAll</c>, Tarefa 6.7 — acumula decisões de
    /// todas elas; sem esse filtro, as consultas misturam partidas
    /// diferentes de forma lógica, mesmo com o log tecnicamente correto e
    /// protegido por lock contra corrupção de <c>List&lt;T&gt;</c>).
    /// </param>
    public DebugConsultaResultado ConsultarTodasDecisoes(ulong? matchId = null)
    {
        var snapshot = FiltrarPorPartida(ObterSnapshotEventos(), matchId);
        if (!snapshot.Any(TemMetadataDeDecisao))
            return DebugConsultaResultado.Indisponivel();

        return DebugConsultaResultado.ComDados(DerivarDecisoes(snapshot));
    }

    /// <summary>
    /// Consulta decisões inspecionáveis de um jogador específico (por autor).
    /// </summary>
    /// <param name="jogadorId">Identificador do jogador autor da decisão.</param>
    /// <param name="matchId">
    /// Quando informado, restringe a consulta às decisões da partida
    /// identificada (isolamento por partida — ver <see cref="ConsultarTodasDecisoes"/>).
    /// </param>
    public DebugConsultaResultado ConsultarPorJogador(JogadorId jogadorId, ulong? matchId = null)
    {
        var snapshot = FiltrarPorPartida(ObterSnapshotEventos(), matchId);
        if (!snapshot.Any(TemMetadataDeDecisao))
            return DebugConsultaResultado.Indisponivel();

        var decisoes = DerivarDecisoes(snapshot)
            .Where(d => d.AutorId == jogadorId)
            .ToList();

        return DebugConsultaResultado.ComDados(decisoes);
    }

    /// <summary>
    /// Consulta decisões inspecionáveis registradas em um tick específico
    /// (<see cref="EventoDePartida.TimestampTick"/>).
    /// </summary>
    /// <param name="timestampTick">Tick de referência.</param>
    /// <param name="matchId">
    /// Quando informado, restringe a consulta às decisões da partida
    /// identificada (isolamento por partida — ver <see cref="ConsultarTodasDecisoes"/>).
    /// Sem esse filtro, duas partidas concorrentes podem ter decisões no
    /// mesmo tick relativo, retornando decisões misturadas de ambas.
    /// </param>
    public DebugConsultaResultado ConsultarPorTick(long timestampTick, ulong? matchId = null)
    {
        var snapshot = FiltrarPorPartida(ObterSnapshotEventos(), matchId);
        if (!snapshot.Any(TemMetadataDeDecisao))
            return DebugConsultaResultado.Indisponivel();

        var decisoes = DerivarDecisoes(snapshot)
            .Where(d => d.TimestampTick == timestampTick)
            .ToList();

        return DebugConsultaResultado.ComDados(decisoes);
    }

    /// <summary>
    /// Consulta decisões inspecionáveis cuja ação vencedora corresponda ao
    /// nome informado (ex.: "Passe", "Finalizar"), sem diferenciar
    /// maiúsculas/minúsculas.
    /// </summary>
    /// <param name="acaoEscolhida">Nome da ação vencedora.</param>
    /// <param name="matchId">
    /// Quando informado, restringe a consulta às decisões da partida
    /// identificada (isolamento por partida — ver <see cref="ConsultarTodasDecisoes"/>).
    /// </param>
    public DebugConsultaResultado ConsultarPorTipoAcao(string acaoEscolhida, ulong? matchId = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(acaoEscolhida);

        var snapshot = FiltrarPorPartida(ObterSnapshotEventos(), matchId);
        if (!snapshot.Any(TemMetadataDeDecisao))
            return DebugConsultaResultado.Indisponivel();

        var decisoes = DerivarDecisoes(snapshot)
            .Where(d => string.Equals(d.AcaoEscolhida, acaoEscolhida, StringComparison.OrdinalIgnoreCase))
            .ToList();

        return DebugConsultaResultado.ComDados(decisoes);
    }

    /// <summary>
    /// Consulta todas as decisões inspecionáveis de uma única partida,
    /// isolando-as de quaisquer outras partidas concorrentes cujos eventos
    /// tenham sido acumulados pelo mesmo <see cref="DebugInspector"/> (Bug 🟠,
    /// Bug Finder Sprint 6 — atalho equivalente a
    /// <c>ConsultarTodasDecisoes(matchId)</c>, com nome explícito para o
    /// caso de uso mais comum de inspeção por partida).
    /// </summary>
    public DebugConsultaResultado ConsultarPorPartida(ulong matchId) =>
        ConsultarTodasDecisoes(matchId);

    /// <summary>
    /// Filtra o snapshot de eventos por <see cref="EventoDePartida.MatchId"/>
    /// quando um <paramref name="matchId"/> é informado; caso contrário,
    /// retorna o snapshot completo (comportamento de compatibilidade para
    /// uso com uma única partida).
    /// </summary>
    private static IReadOnlyList<EventoDePartida> FiltrarPorPartida(
        IReadOnlyList<EventoDePartida> eventos, ulong? matchId) =>
        matchId is { } id
            ? eventos.Where(e => e.MatchId == id).ToList()
            : eventos;

    private static bool TemMetadataDeDecisao(EventoDePartida evento) =>
        evento.Metadata is not null && evento.Metadata.ContainsKey(ChaveCandidatos);

    private static List<DecisaoDebugInfo> DerivarDecisoes(IReadOnlyList<EventoDePartida> eventos)
    {
        var decisoes = new List<DecisaoDebugInfo>();

        foreach (var evento in eventos)
        {
            if (!TemMetadataDeDecisao(evento))
                continue;

            var metadata = evento.Metadata!;

            var candidatos = ExtrairCandidatos(metadata[ChaveCandidatos]);
            string acaoEscolhida = ExtrairString(metadata, ChaveAcaoEscolhida);
            double scoreVencedor = ExtrairDouble(metadata, ChaveScoreVencedor);
            string fatoresDominantes = ExtrairString(metadata, ChaveFatoresDominantes);
            string atributoChave = ExtrairString(metadata, ChaveAtributoChave);

            decisoes.Add(new DecisaoDebugInfo(
                evento.MatchId,
                evento.TimestampTick,
                evento.Tipo,
                evento.AutorId,
                candidatos,
                acaoEscolhida,
                scoreVencedor,
                fatoresDominantes,
                atributoChave));
        }

        return decisoes;
    }

    private static IReadOnlyList<AcaoCandidataScore> ExtrairCandidatos(object valor)
    {
        var resultado = new List<AcaoCandidataScore>();

        if (valor is not IEnumerable<object> lista)
            return resultado;

        foreach (var item in lista)
        {
            if (item is not IDictionary<string, object> candidato)
                continue;

            string acao = ExtrairString(candidato, "acao");
            double score = ExtrairDouble(candidato, "score");
            resultado.Add(new AcaoCandidataScore(acao, score));
        }

        return resultado;
    }

    private static string ExtrairString(IDictionary<string, object> metadata, string chave) =>
        metadata.TryGetValue(chave, out var valor) && valor is not null
            ? valor.ToString() ?? string.Empty
            : string.Empty;

    private static double ExtrairDouble(IDictionary<string, object> metadata, string chave) =>
        metadata.TryGetValue(chave, out var valor) && valor is IConvertible
            ? Convert.ToDouble(valor)
            : 0.0;
}
