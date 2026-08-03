using System.Reflection;
using FutSimulator.App;
using FutSimulator.CompetitionSystem;
using FutSimulator.Core;
using FutSimulator.DataLoader;
using FutSimulator.Draft;
using FutSimulator.MatchEngine;
using FutSimulator.Season;
using FutSimulator.Stats;
using FutSimulator.World;
using Xunit;

namespace FutSimulator.Tests.App;

/// <summary>
/// Tarefa 8.1 — valida que <see cref="CompositionRoot"/> resolve todas as
/// dependências da solution sem exceção (teste de fumaça) e que não existe
/// referência circular entre o assembly <c>App</c> e os módulos de domínio
/// (teste de arquitetura, NFR-06).
/// </summary>
public class CompositionRootTests
{
    private static readonly string FixturesDir =
        Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "Fixtures");

    private static WorldDataPaths ValidPaths => new(
        Path.Combine(FixturesDir, "clubes.json"),
        Path.Combine(FixturesDir, "jogadores.json"),
        Path.Combine(FixturesDir, "estadios.json"),
        Path.Combine(FixturesDir, "competition_configs.json"));

    [Fact]
    public void Build_ComCaminhosValidos_ResolveTodasAsDependenciasSemExcecao()
    {
        var appHost = CompositionRoot.Build(ValidPaths, seed: 42);

        Assert.NotNull(appHost);
        Assert.NotNull(appHost.SeasonRandomEngine);
        Assert.NotNull(appHost.EventBus);
        Assert.NotNull(appHost.WorldData);
        Assert.NotNull(appHost.MatchEngine);
        Assert.NotNull(appHost.MatchSetupService);
        Assert.NotNull(appHost.RodadaOrquestrador);
        Assert.NotNull(appHost.CompetitionOrquestrador);

        Assert.True(appHost.WorldData.Clubes.Count >= 20);
        Assert.True(appHost.WorldData.Jogadores.Count >= 400);
    }

    [Fact]
    public void Build_ComCaminhoInvalido_LancaInvalidOperationExceptionSemAppHostParcial()
    {
        var paths = ValidPaths with { Clubes = "/caminho/inexistente.json" };

        Assert.Throws<InvalidOperationException>(() => CompositionRoot.Build(paths, seed: 42));
    }

    [Fact]
    public void Build_ComWorldDataJaCarregado_ResolveTodasAsDependenciasSemExcecao()
    {
        var worldDataResult = WorldLoader.Load(ValidPaths);
        Assert.True(worldDataResult.IsSuccess);

        var appHost = CompositionRoot.Build(worldDataResult.Value, seed: 7);

        Assert.NotNull(appHost);
        Assert.Same(worldDataResult.Value, appHost.WorldData);
    }

    [Fact]
    public void Build_SeedIgual_ProduzSeasonRandomEngineDeterministico()
    {
        var host1 = CompositionRoot.Build(ValidPaths, seed: 123);
        var host2 = CompositionRoot.Build(ValidPaths, seed: 123);

        Assert.Equal(
            host1.SeasonRandomEngine.NextInt(0, 1000),
            host2.SeasonRandomEngine.NextInt(0, 1000));
    }

    /// <summary>
    /// Assemblies dos módulos de domínio que <c>App</c> referencia
    /// diretamente (Tarefa 8.1) — nenhum deles pode, por sua vez, referenciar
    /// de volta o assembly <c>App</c> (RN-06, NFR-06).
    /// </summary>
    private static IEnumerable<Assembly> AssembliesDeDominio() => new[]
    {
        typeof(IRandomEngine).Assembly,               // Core
        typeof(WorldLoader).Assembly,                 // DataLoader
        typeof(Jogador).Assembly,                      // World
        typeof(MatchSetupService).Assembly,             // Season
        typeof(DraftLog).Assembly,                       // Draft
        typeof(IMatchEngine).Assembly,                  // MatchEngine
        typeof(CompetitionOrquestrador).Assembly,       // CompetitionSystem
        typeof(Classificacao).Assembly,                 // Stats
        Assembly.Load("Persistence"),                    // Persistence (ainda sem tipos públicos até a Tarefa 8.7)
    };

    [Fact]
    public void NenhumModuloDeDominio_ReferenciaOAssemblyApp()
    {
        var appAssembly = typeof(CompositionRoot).Assembly;
        var appAssemblyName = appAssembly.GetName().Name;

        foreach (var assembly in AssembliesDeDominio())
        {
            var referencias = assembly.GetReferencedAssemblies().Select(a => a.Name);

            Assert.DoesNotContain(appAssemblyName, referencias);
        }
    }

    /// <summary>
    /// Verifica o <c>App.csproj</c> em si (não o assembly compilado): módulos
    /// que <c>CompositionRoot</c> não instancia diretamente (ex.: <c>Draft</c>,
    /// consumido só a partir da Tarefa 8.2) são referenciados no
    /// <c>ProjectReference</c> mas o compilador não emite referência de
    /// assembly para eles quando nenhum tipo é usado — por isso a checagem
    /// precisa ser textual no `.csproj`, não via <c>GetReferencedAssemblies</c>.
    /// </summary>
    [Fact]
    public void AppCsproj_ReferenciaTodosOsModulosDeDominioNecessariosViaProjectReference()
    {
        var appCsprojPath = Path.Combine(
            AppContext.BaseDirectory, "..", "..", "..", "..", "src", "App", "App.csproj");
        Assert.True(File.Exists(appCsprojPath), $"App.csproj não encontrado em '{appCsprojPath}'.");

        var conteudo = File.ReadAllText(appCsprojPath);

        string[] modulosEsperados =
        {
            "Core", "DataLoader", "World", "Season", "Draft",
            "MatchEngine", "CompetitionSystem", "Stats", "Persistence",
        };

        foreach (var modulo in modulosEsperados)
        {
            Assert.Contains($"{modulo}.csproj", conteudo);
        }
    }
}
