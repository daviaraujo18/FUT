using FutSimulator.Core;
using FutSimulator.Season;

namespace FutSimulator.Draft;

/// <summary>
/// Serviço responsável por orquestrar o Draft completo para todos os clubes participantes.
/// Iteração por slot posicional (titulares primeiro, depois reservas),
/// escolha (IA para todos os clubes no MVP), montagem do elenco e transição de estado da temporada.
/// </summary>
public interface IDraftOrchestrator
{
    /// <summary>
    /// Executa o Draft completo.
    /// </summary>
    /// <param name="clubes">Lista de clubes participantes (com formação definida).</param>
    /// <param name="temporada">Temporada vigente (deve estar em <see cref="SeasonState.DraftPendente"/>).</param>
    /// <param name="pool">Pool global de jogadores disponíveis para o Draft (imutável).</param>
    /// <param name="randomEngine">RandomEngine mestre para derivação do sub-stream do orchestrator.</param>
    /// <param name="usuarioClubeId">
    /// ID do clube do usuário (opcional). Se definido, o sistema usará <see cref="IUserInputStub"/>
    /// para coletar a escolha do usuário. Se nulo, todos os clubes usam escolha da IA.
    /// </param>
    /// <param name="userInput">
    /// Stub de input do usuário (obrigatório se <paramref name="usuarioClubeId"/> for definido).
    /// </param>
    /// <returns>
    /// Success com <see cref="DraftResult"/> contendo os clubes com elencos preenchidos e o log completo,
    /// ou Failure se alguma etapa do Draft falhar.
    /// </returns>
    Result<DraftResult> ExecutarDraft(
        IReadOnlyList<ClubeParticipante> clubes,
        Temporada temporada,
        DraftPool pool,
        IRandomEngine randomEngine,
        ClubeParticipanteId? usuarioClubeId = null,
        IUserInputStub? userInput = null);
}

/// <summary>
/// Resultado completo do Draft: clubes com elencos preenchidos e log de escolhas.
/// </summary>
public readonly record struct DraftResult(
    IReadOnlyList<ClubeParticipante> Clubes,
    DraftLog Log
);
