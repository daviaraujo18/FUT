using FutSimulator.Core;
using FutSimulator.MatchEngine;
using FutSimulator.Season;

namespace FutSimulator.CompetitionSystem;

/// <summary>
/// Orquestra a execução de todos os <see cref="Confronto"/>s de uma
/// <see cref="Rodada"/> sobre a mesma <see cref="IMatchEngine"/> (RF-21,
/// headless), preparando cada partida via <see cref="IMatchSetupService.PrepararPartida"/>
/// (reaproveitando o <c>contextoId</c> — ADR-009 — para nunca colidir
/// <c>MatchId</c>/<c>matchSeed</c> entre confrontos, rodadas ou competições
/// diferentes).
/// </summary>
/// <remarks>
/// <para>
/// A execução pode ser sequencial (<see cref="ExecutarSequencial"/>) ou
/// paralela (<see cref="ExecutarParalela"/>, via <c>Task.WhenAll</c>,
/// reaproveitando o padrão já validado na Tarefa 6.7/<c>ReplayParaleloTests</c>
/// — ADR-005) — ambas produzem exatamente os mesmos <see cref="MatchResult"/>s
/// por <see cref="Confronto"/>, pois cada partida deriva seu <c>matchSeed</c>
/// exclusivamente do seed mestre da temporada, do <c>contextoId</c> e de seu
/// próprio índice dentro da rodada (L2) — nunca da ordem ou do momento em que
/// é executada.
/// </para>
/// <para>
/// Cada partida publica seus eventos com <c>MatchId</c> igual ao seu próprio
/// <c>matchSeed</c> (ADR-009), permitindo que qualquer assinante de vida
/// longa do <see cref="IEventBus"/> (<c>Stats</c>, <c>Debug</c>) compartilhado
/// entre todos os confrontos da rodada segmente corretamente por partida
/// (L15) — este orquestrador não precisa (e não deve) implementar nenhuma
/// lógica adicional de segmentação: basta garantir que cada confronto recebe
/// um <c>MatchId</c> distinto, o que já é responsabilidade do
/// <see cref="IMatchSetupService"/> (ADR-009).
/// </para>
/// <para>
/// Nunca acessa <c>MatchState</c> ou qualquer tipo <c>internal</c> da
/// <c>MatchEngine</c> (RN-06/RN-09) — consome exclusivamente as fachadas
/// públicas <see cref="IMatchEngine"/>/<see cref="IMatchSetupService"/> e os
/// tipos públicos <see cref="MatchResult"/>/<see cref="Confronto"/>.
/// </para>
/// </remarks>
public sealed class RodadaOrquestrador
{
    private readonly IMatchEngine _matchEngine;
    private readonly IMatchSetupService _matchSetupService;

    public RodadaOrquestrador(IMatchEngine matchEngine, IMatchSetupService matchSetupService)
    {
        _matchEngine = matchEngine ?? throw new ArgumentNullException(nameof(matchEngine));
        _matchSetupService = matchSetupService ?? throw new ArgumentNullException(nameof(matchSetupService));
    }

    /// <summary>Resultado da execução de um único <see cref="Confronto"/> da rodada.</summary>
    public readonly record struct ResultadoConfronto(Confronto Confronto, MatchResult Resultado);

    /// <summary>
    /// Executa todos os confrontos da rodada sequencialmente, um após o
    /// outro, sobre a mesma <see cref="IMatchEngine"/>.
    /// </summary>
    /// <param name="rodada">Rodada cujos confrontos serão executados.</param>
    /// <param name="clubesParticipantes">
    /// Mapa de <see cref="ClubeParticipanteId"/> para <see cref="ClubeParticipante"/>
    /// contendo, no mínimo, todos os clubes mandantes/visitantes dos confrontos da rodada.
    /// </param>
    /// <param name="seasonEngine">Motor de aleatoriedade mestre da temporada (ADR-006).</param>
    /// <param name="eventBus">
    /// Barramento de eventos compartilhado entre todas as partidas da rodada —
    /// o mesmo padrão de assinante de vida longa endereçado por L15/ADR-009.
    /// </param>
    /// <param name="contextoId">
    /// Identificador estável da competição, repassado a <see cref="IMatchSetupService.PrepararPartida"/>
    /// para evitar colisão de <c>MatchId</c>/<c>matchSeed</c> entre competições
    /// diferentes (ADR-009). Combinado internamente com o índice da rodada.
    /// </param>
    /// <param name="modoDebug">Repassado sem alteração à Match Engine (RF-28).</param>
    /// <returns>Um <see cref="ResultadoConfronto"/> por confronto, na mesma ordem de <see cref="Rodada.Confrontos"/>.</returns>
    public IReadOnlyList<ResultadoConfronto> ExecutarSequencial(
        Rodada rodada,
        IReadOnlyDictionary<ClubeParticipanteId, ClubeParticipante> clubesParticipantes,
        IRandomEngine seasonEngine,
        IEventBus eventBus,
        string contextoId = "",
        bool modoDebug = false)
    {
        ValidarArgumentosComuns(rodada, clubesParticipantes, seasonEngine, eventBus);

        var resultados = new ResultadoConfronto[rodada.Confrontos.Count];
        for (int i = 0; i < rodada.Confrontos.Count; i++)
        {
            resultados[i] = ExecutarConfronto(rodada, i, clubesParticipantes, seasonEngine, eventBus, contextoId, modoDebug);
        }

        return resultados;
    }

    /// <summary>
    /// Executa todos os confrontos da rodada em paralelo (<c>Task.WhenAll</c>,
    /// ADR-005), reaproveitando o mesmo padrão validado na Tarefa 6.7
    /// (<c>ReplayParaleloTests</c>). Produz exatamente os mesmos resultados
    /// que <see cref="ExecutarSequencial"/> para os mesmos argumentos, pois
    /// cada partida depende apenas do seu próprio <c>matchSeed</c> (derivado
    /// de forma independente da ordem/paralelismo de execução — L2).
    /// </summary>
    /// <remarks>
    /// Parâmetros idênticos a <see cref="ExecutarSequencial"/>. O resultado é
    /// devolvido sempre na mesma ordem de <see cref="Rodada.Confrontos"/>,
    /// independentemente da ordem real de conclusão das tasks.
    /// </remarks>
    public IReadOnlyList<ResultadoConfronto> ExecutarParalela(
        Rodada rodada,
        IReadOnlyDictionary<ClubeParticipanteId, ClubeParticipante> clubesParticipantes,
        IRandomEngine seasonEngine,
        IEventBus eventBus,
        string contextoId = "",
        bool modoDebug = false)
    {
        ValidarArgumentosComuns(rodada, clubesParticipantes, seasonEngine, eventBus);

        var tasks = new Task<ResultadoConfronto>[rodada.Confrontos.Count];
        for (int i = 0; i < rodada.Confrontos.Count; i++)
        {
            int indice = i;
            tasks[indice] = Task.Run(() =>
                ExecutarConfronto(rodada, indice, clubesParticipantes, seasonEngine, eventBus, contextoId, modoDebug));
        }

        Task.WhenAll(tasks).GetAwaiter().GetResult();

        return tasks.Select(t => t.Result).ToList();
    }

    private ResultadoConfronto ExecutarConfronto(
        Rodada rodada,
        int indiceNaRodada,
        IReadOnlyDictionary<ClubeParticipanteId, ClubeParticipante> clubesParticipantes,
        IRandomEngine seasonEngine,
        IEventBus eventBus,
        string contextoId,
        bool modoDebug)
    {
        var confronto = rodada.Confrontos[indiceNaRodada];

        var mandante = ObterClube(clubesParticipantes, confronto.MandanteId);
        var visitante = ObterClube(clubesParticipantes, confronto.VisitanteId);

        // Combina o contextoId da competição (ADR-009) com o índice da
        // rodada — evita colisão de MatchId/matchSeed não só entre
        // competições diferentes, mas também entre rodadas diferentes da
        // mesma competição que eventualmente reutilizem o mesmo índice de
        // confronto dentro da rodada.
        var chaveDeContexto = string.IsNullOrEmpty(contextoId)
            ? $"rodada_{rodada.Indice}"
            : $"{contextoId}_rodada_{rodada.Indice}";

        var setupResult = _matchSetupService.PrepararPartida(
            mandante,
            visitante,
            indiceNaRodada,
            seasonEngine,
            contextoId: chaveDeContexto);

        if (setupResult.IsFailure)
        {
            throw new InvalidOperationException(
                $"Falha ao preparar o confronto {confronto.Id.Value} da rodada {rodada.Indice}: {setupResult.Error.Message}");
        }

        var request = setupResult.Value;
        var matchRandomEngine = CriarMatchRandomEngine(request.MatchSeed);

        confronto.IniciarPartida();

        var resultado = _matchEngine.ExecutarPartida(
            request,
            mandante.Formacao,
            visitante.Formacao,
            matchRandomEngine,
            eventBus,
            modoDebug: modoDebug);

        confronto.RegistrarResultado(resultado);

        return new ResultadoConfronto(confronto, resultado);
    }

    private static ClubeParticipante ObterClube(
        IReadOnlyDictionary<ClubeParticipanteId, ClubeParticipante> clubesParticipantes, ClubeParticipanteId id)
    {
        if (!clubesParticipantes.TryGetValue(id, out var clube))
        {
            throw new ArgumentException(
                $"Clube participante {id.Value} não encontrado em '{nameof(clubesParticipantes)}'.",
                nameof(clubesParticipantes));
        }

        return clube;
    }

    private static void ValidarArgumentosComuns(
        Rodada rodada,
        IReadOnlyDictionary<ClubeParticipanteId, ClubeParticipante> clubesParticipantes,
        IRandomEngine seasonEngine,
        IEventBus eventBus)
    {
        ArgumentNullException.ThrowIfNull(rodada);
        ArgumentNullException.ThrowIfNull(clubesParticipantes);
        ArgumentNullException.ThrowIfNull(seasonEngine);
        ArgumentNullException.ThrowIfNull(eventBus);
    }

    /// <summary>
    /// Deriva o <see cref="IRandomEngine"/> que efetivamente conduz a partida
    /// a partir do <c>matchSeed</c> de 64 bits já derivado por
    /// <see cref="IMatchSetupService.PrepararPartida"/> — mesmo algoritmo
    /// usado em <c>ReplayParaleloTests</c> (Tarefa 6.7) e em
    /// <c>MataMataOrquestrador</c>: toda a aleatoriedade da partida depende
    /// exclusivamente do <c>matchSeed</c>, nunca de estado externo
    /// compartilhado entre execuções.
    /// </summary>
    private static IRandomEngine CriarMatchRandomEngine(ulong matchSeed)
    {
        int seed = unchecked((int)(matchSeed ^ (matchSeed >> 32)));
        return new RandomEngine(seed);
    }
}
