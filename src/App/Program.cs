using FutSimulator.DataLoader;

namespace FutSimulator.App;

public static class Program
{
    public static void Main(string[] args)
    {
        Console.WriteLine("Fut Simulator — temporada iniciada.");

        var dadosDir = args.Length > 0 ? args[0] : Path.Combine(AppContext.BaseDirectory, "Dados");
        var worldDataPaths = new WorldDataPaths(
            Path.Combine(dadosDir, "clubes.json"),
            Path.Combine(dadosDir, "jogadores.json"),
            Path.Combine(dadosDir, "estadios.json"),
            Path.Combine(dadosDir, "competition_configs.json"));

        if (!File.Exists(worldDataPaths.Clubes))
        {
            Console.WriteLine($"Dados do mundo não encontrados em '{dadosDir}' — encerrando (orquestração do loop de temporada é escopo das próximas tarefas da Sprint 8).");
            return;
        }

        var appHost = CompositionRoot.Build(worldDataPaths, seed: Environment.TickCount);
        Console.WriteLine($"Mundo carregado: {appHost.WorldData.Clubes.Count} clubes, {appHost.WorldData.Jogadores.Count} jogadores.");
    }
}
