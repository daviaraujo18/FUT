using FutSimulator.CompetitionSystem;
using FutSimulator.Core;
using FutSimulator.DataLoader;
using FutSimulator.MatchEngine;
using FutSimulator.Season;

namespace FutSimulator.App;

/// <summary>
/// Composition root único da solution (Tarefa 8.1, RF-01, NFR-06): monta as
/// instâncias de <see cref="IRandomEngine"/>, <see cref="IEventBus"/>,
/// carregamento de dados (<c>DataLoader</c>) e os orquestradores já
/// existentes (<see cref="RodadaOrquestrador"/>/<see cref="CompetitionOrquestrador"/>,
/// Sprint 7) com as dependências corretas injetadas.
/// </summary>
/// <remarks>
/// Nenhuma lógica de negócio própria — apenas fiação (wiring). Todo módulo de
/// domínio (<c>Core</c>, <c>DataLoader</c>, <c>World</c>, <c>Season</c>,
/// <c>Draft</c>, <c>MatchEngine</c>, <c>CompetitionSystem</c>, <c>Stats</c>,
/// <c>Persistence</c>) é referenciado apenas através de sua fachada pública;
/// nenhum deles referencia <c>App</c> de volta.
/// </remarks>
public static class CompositionRoot
{
    /// <summary>
    /// Carrega os dados do mundo a partir de <paramref name="worldDataPaths"/>
    /// e monta um <see cref="AppHost"/> com todas as dependências resolvidas
    /// para o loop completo de temporada.
    /// </summary>
    /// <param name="worldDataPaths">Caminhos dos arquivos JSON de dados estáticos do mundo.</param>
    /// <param name="seed">Seed do motor de aleatoriedade mestre da temporada (ADR-006).</param>
    /// <exception cref="InvalidOperationException">
    /// Lançada quando o carregamento dos dados do mundo falha (arquivo
    /// ausente/inválido) — o composition root nunca produz um
    /// <see cref="AppHost"/> parcialmente construído.
    /// </exception>
    public static AppHost Build(WorldDataPaths worldDataPaths, int seed)
    {
        ArgumentNullException.ThrowIfNull(worldDataPaths);

        var worldDataResult = WorldLoader.Load(worldDataPaths);
        if (worldDataResult.IsFailure)
        {
            throw new InvalidOperationException(
                $"Falha ao carregar os dados do mundo: {worldDataResult.Error.Message}");
        }

        return Build(worldDataResult.Value, seed);
    }

    /// <summary>
    /// Monta um <see cref="AppHost"/> a partir de dados do mundo já
    /// carregados — variante usada por testes/cenários que já possuem um
    /// <see cref="WorldData"/> em memória, sem repetir a leitura de disco.
    /// </summary>
    public static AppHost Build(WorldData worldData, int seed)
    {
        ArgumentNullException.ThrowIfNull(worldData);

        IRandomEngine seasonRandomEngine = new RandomEngine(seed);
        IEventBus eventBus = new InProcessEventBus();

        IEscalacaoValidator escalacaoValidator = new EscalacaoValidator();
        IPreMatchValidator preMatchValidator = new PreMatchValidator(escalacaoValidator);
        IIAEscalacaoGenerator iaEscalacaoGenerator = new IAEscalacaoGenerator();
        IIATeamIdentityGenerator iaTeamIdentityGenerator = new IATeamIdentityGenerator();

        IMatchSetupService matchSetupService = new MatchSetupService(
            preMatchValidator,
            iaEscalacaoGenerator,
            iaTeamIdentityGenerator);

        IMatchEngine matchEngine = new MatchEngineService();

        var rodadaOrquestrador = new RodadaOrquestrador(matchEngine, matchSetupService);
        var competitionOrquestrador = new CompetitionOrquestrador(rodadaOrquestrador);

        return new AppHost(
            seasonRandomEngine,
            eventBus,
            worldData,
            matchEngine,
            matchSetupService,
            rodadaOrquestrador,
            competitionOrquestrador);
    }
}
