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

    private readonly List<EventoDePartida> _eventosAcumulados = new();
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
    public bool ModoDebugAtivo => _eventosAcumulados.Any(TemMetadataDeDecisao);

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
    /// Consulta todas as decisões inspecionáveis acumuladas até o momento.
    /// </summary>
    public DebugConsultaResultado ConsultarTodasDecisoes()
    {
        if (!ModoDebugAtivo)
            return DebugConsultaResultado.Indisponivel();

        return DebugConsultaResultado.ComDados(DerivarDecisoes(_eventosAcumulados));
    }

    /// <summary>
    /// Consulta decisões inspecionáveis de um jogador específico (por autor).
    /// </summary>
    public DebugConsultaResultado ConsultarPorJogador(JogadorId jogadorId)
    {
        if (!ModoDebugAtivo)
            return DebugConsultaResultado.Indisponivel();

        var decisoes = DerivarDecisoes(_eventosAcumulados)
            .Where(d => d.AutorId == jogadorId)
            .ToList();

        return DebugConsultaResultado.ComDados(decisoes);
    }

    /// <summary>
    /// Consulta decisões inspecionáveis registradas em um tick específico
    /// (<see cref="EventoDePartida.TimestampTick"/>).
    /// </summary>
    public DebugConsultaResultado ConsultarPorTick(long timestampTick)
    {
        if (!ModoDebugAtivo)
            return DebugConsultaResultado.Indisponivel();

        var decisoes = DerivarDecisoes(_eventosAcumulados)
            .Where(d => d.TimestampTick == timestampTick)
            .ToList();

        return DebugConsultaResultado.ComDados(decisoes);
    }

    /// <summary>
    /// Consulta decisões inspecionáveis cuja ação vencedora corresponda ao
    /// nome informado (ex.: "Passe", "Finalizar"), sem diferenciar
    /// maiúsculas/minúsculas.
    /// </summary>
    public DebugConsultaResultado ConsultarPorTipoAcao(string acaoEscolhida)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(acaoEscolhida);

        if (!ModoDebugAtivo)
            return DebugConsultaResultado.Indisponivel();

        var decisoes = DerivarDecisoes(_eventosAcumulados)
            .Where(d => string.Equals(d.AcaoEscolhida, acaoEscolhida, StringComparison.OrdinalIgnoreCase))
            .ToList();

        return DebugConsultaResultado.ComDados(decisoes);
    }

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
