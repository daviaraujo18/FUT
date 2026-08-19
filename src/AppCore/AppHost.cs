using FutSimulator.CompetitionSystem;
using FutSimulator.Core;
using FutSimulator.DataLoader;
using FutSimulator.Debug;
using FutSimulator.MatchEngine;
using FutSimulator.Season;
using FutSimulator.Stats;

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

    /// <summary>
    /// Barramento de eventos compartilhado por toda a temporada (ADR-007).
    /// </summary>
    /// <remarks>
    /// BF9-13 (fiação única): encaminha para o mesmo <see cref="IEventBus"/>
    /// "corrente" de <see cref="SeasonLoopOrquestrador"/> — o orquestrador
    /// recebe exatamente esta instância no construtor (montada aqui, no
    /// <see cref="CompositionRoot.Build(WorldData, int)"/>) e nunca cria a sua
    /// própria em paralelo. Após uma chamada a
    /// <see cref="App.SeasonLoopOrquestrador.IniciarNovaTemporada"/> (RF-01),
    /// passa a refletir o bus fresco da nova temporada — nunca fica
    /// desconectado/vazio no fluxo real (BF9-13).
    /// </remarks>
    public IEventBus EventBus => SeasonLoopOrquestrador.EventBus;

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

    /// <summary>
    /// Acumulador de estatísticas da temporada (Sprint 6, Tarefa 9.4): já
    /// assinado ao <see cref="EventBus"/> desde o início da temporada (Draft),
    /// acumula o log completo de <c>EventoDePartida</c> de toda a execução de
    /// forma consultável — via <see cref="EstatisticaAggregator.EventosAcumulados"/>
    /// (segmentado por <c>MatchId</c>, L15/ADR-009) e
    /// <see cref="EstatisticaAggregator.EstatisticasJogadores"/> (RN-09,
    /// RF-20). O <c>SeasonLoopOrquestrador</c> reaproveita 100% esta
    /// acumulação, sem duplicá-la.
    /// </summary>
    /// <remarks>
    /// BF9-13 (fiação única): encaminha para
    /// <see cref="App.SeasonLoopOrquestrador.EstatisticaAggregator"/> — mesma
    /// justificativa de <see cref="EventBus"/>.
    /// </remarks>
    public EstatisticaAggregator EstatisticaAggregator => SeasonLoopOrquestrador.EstatisticaAggregator;

    /// <summary>
    /// Inspetor de debug da temporada (Sprint 6, Tarefa 9.7): já assinado ao
    /// <see cref="EventBus"/> desde o início da temporada (Draft), acumula os
    /// metadados de decisão da Utility AI de toda a execução quando as
    /// partidas rodam com <c>modoDebug = true</c> (RF-28) — mesmo padrão de
    /// assinatura do <see cref="EstatisticaAggregator"/> (Tarefa 9.4).
    /// Consumido por <c>RelatorioDebugTemporada</c> no encerramento do loop
    /// (L17 — primeiro consumidor real de produção do módulo <c>Debug</c>).
    /// </summary>
    /// <remarks>
    /// BF9-13 (fiação única): encaminha para
    /// <see cref="App.SeasonLoopOrquestrador.InspectorDebug"/> — mesma
    /// justificativa de <see cref="EventBus"/>.
    /// </remarks>
    public DebugInspector InspectorDebug => SeasonLoopOrquestrador.InspectorDebug;

    /// <summary>
    /// BF9-13 — orquestrador do loop completo de temporada, montado por
    /// <see cref="CompositionRoot.Build(WorldData, int)"/> com a MESMA fiação
    /// de dependências reais (Draft, Team Setup, Match Engine, competições) e
    /// com <see cref="EventBus"/>/<see cref="EstatisticaAggregator"/>/
    /// <see cref="InspectorDebug"/> deste próprio <see cref="AppHost"/> como
    /// conjunto inicial "corrente" — única fonte de verdade destes três
    /// componentes: nenhum consumidor de <see cref="AppHost"/> observa um
    /// acumulador desconectado da execução real (RF-01, rejogabilidade via
    /// <see cref="App.SeasonLoopOrquestrador.IniciarNovaTemporada"/> incluída).
    /// </summary>
    public SeasonLoopOrquestrador SeasonLoopOrquestrador { get; }

    internal AppHost(
        IRandomEngine seasonRandomEngine,
        WorldData worldData,
        IMatchEngine matchEngine,
        IMatchSetupService matchSetupService,
        RodadaOrquestrador rodadaOrquestrador,
        CompetitionOrquestrador competitionOrquestrador,
        SeasonLoopOrquestrador seasonLoopOrquestrador)
    {
        SeasonRandomEngine = seasonRandomEngine ?? throw new ArgumentNullException(nameof(seasonRandomEngine));
        WorldData = worldData ?? throw new ArgumentNullException(nameof(worldData));
        MatchEngine = matchEngine ?? throw new ArgumentNullException(nameof(matchEngine));
        MatchSetupService = matchSetupService ?? throw new ArgumentNullException(nameof(matchSetupService));
        RodadaOrquestrador = rodadaOrquestrador ?? throw new ArgumentNullException(nameof(rodadaOrquestrador));
        CompetitionOrquestrador = competitionOrquestrador ?? throw new ArgumentNullException(nameof(competitionOrquestrador));
        SeasonLoopOrquestrador = seasonLoopOrquestrador ?? throw new ArgumentNullException(nameof(seasonLoopOrquestrador));
    }
}
