using FutSimulator.CompetitionSystem;
using FutSimulator.Core;
using FutSimulator.DataLoader;
using FutSimulator.MatchEngine;
using FutSimulator.Season;

namespace FutSimulator.App;

/// <summary>
/// Composição já resolvida de todas as dependências da solution necessárias
/// para orquestrar o loop completo de temporada (Sprint 8) — construída
/// exclusivamente por <see cref="CompositionRoot.Build"/> (Tarefa 8.1).
/// </summary>
/// <remarks>
/// Um mero contêiner de instâncias já fiadas — não contém lógica de negócio
/// própria. As Tarefas 8.2 em diante consomem <see cref="AppHost"/> para
/// orquestrar Draft → Team Setup → rodadas → encerramento sem precisar
/// conhecer como cada dependência é construída.
/// </remarks>
public sealed class AppHost
{
    /// <summary>Motor de aleatoriedade mestre da temporada (ADR-006).</summary>
    public IRandomEngine SeasonRandomEngine { get; }

    /// <summary>Barramento de eventos compartilhado por toda a temporada (ADR-007).</summary>
    public IEventBus EventBus { get; }

    /// <summary>Dados estáticos do mundo (clubes, jogadores, estádios, configs de competição) já carregados.</summary>
    public WorldData WorldData { get; }

    /// <summary>Fachada pública da Match Engine (RN-06/RN-09).</summary>
    public IMatchEngine MatchEngine { get; }

    /// <summary>Serviço de preparação de partida (validação de escalação/IA de auto-preenchimento).</summary>
    public IMatchSetupService MatchSetupService { get; }

    /// <summary>Orquestrador de rodada (Tarefa 7.13) já fiado com <see cref="MatchEngine"/> e <see cref="MatchSetupService"/>.</summary>
    public RodadaOrquestrador RodadaOrquestrador { get; }

    /// <summary>Orquestrador de competição (Tarefa 7.14) já fiado com <see cref="RodadaOrquestrador"/>.</summary>
    public CompetitionOrquestrador CompetitionOrquestrador { get; }

    internal AppHost(
        IRandomEngine seasonRandomEngine,
        IEventBus eventBus,
        WorldData worldData,
        IMatchEngine matchEngine,
        IMatchSetupService matchSetupService,
        RodadaOrquestrador rodadaOrquestrador,
        CompetitionOrquestrador competitionOrquestrador)
    {
        SeasonRandomEngine = seasonRandomEngine ?? throw new ArgumentNullException(nameof(seasonRandomEngine));
        EventBus = eventBus ?? throw new ArgumentNullException(nameof(eventBus));
        WorldData = worldData ?? throw new ArgumentNullException(nameof(worldData));
        MatchEngine = matchEngine ?? throw new ArgumentNullException(nameof(matchEngine));
        MatchSetupService = matchSetupService ?? throw new ArgumentNullException(nameof(matchSetupService));
        RodadaOrquestrador = rodadaOrquestrador ?? throw new ArgumentNullException(nameof(rodadaOrquestrador));
        CompetitionOrquestrador = competitionOrquestrador ?? throw new ArgumentNullException(nameof(competitionOrquestrador));
    }
}
