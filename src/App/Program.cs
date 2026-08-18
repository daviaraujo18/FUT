using FutSimulator.DataLoader;

namespace FutSimulator.App;

/// <summary>
/// Ponto de entrada do processo (Tarefa 10.2, RF-23/24/25) — nenhuma lógica
/// de negócio própria: apenas resolve os caminhos de dados do mundo, decide
/// o modo de execução a partir dos argumentos de linha de comando
/// (<c>--novo-jogo</c> ou <c>--continuar &lt;caminho&gt;</c>) e delega para o
/// <see cref="CompositionRoot"/> (<see cref="CompositionRoot.Build(WorldDataPaths, int)"/>
/// ou <see cref="CompositionRoot.CarregarERetomar"/>) para obter um
/// <see cref="AppHost"/>/<see cref="TemporadaCarregada"/> já fiado.
/// </summary>
/// <remarks>
/// O laço interativo que efetivamente consome esse <see cref="AppHost"/>
/// entre rodadas (menu de continuar/salvar/sair) é o <c>SeasonLoopConsole</c>
/// de <c>Presentation.Text</c> — escopo da Tarefa 10.3, ainda não
/// implementado nesta tarefa (projeto <c>Presentation.Text</c> segue
/// reservado desde a Sprint 1, sem nenhum <c>.cs</c> — L10). Até a Tarefa
/// 10.3 fiar esse laço real, este ponto de entrada apenas confirma que a
/// sessão (jogo novo ou retomado) foi montada com sucesso — nenhuma lógica de
/// laço/menu é antecipada ou reimplementada aqui.
/// </remarks>
public static class Program
{
    public static void Main(string[] args)
    {
        Console.WriteLine("Fut Simulator — temporada iniciada.");

        var dadosDir = ObterDadosDir(args);
        var worldDataPaths = new WorldDataPaths(
            Path.Combine(dadosDir, "clubes.json"),
            Path.Combine(dadosDir, "jogadores.json"),
            Path.Combine(dadosDir, "estadios.json"),
            Path.Combine(dadosDir, "competition_configs.json"));

        if (!File.Exists(worldDataPaths.Clubes))
        {
            Console.WriteLine($"Dados do mundo não encontrados em '{dadosDir}' — encerrando.");
            return;
        }

        var modo = InterpretarModo(args);

        switch (modo)
        {
            case ModoExecucao.Continuar continuar:
            {
                var temporadaCarregada = CompositionRoot.CarregarERetomar(worldDataPaths, continuar.Caminho);
                Console.WriteLine(
                    $"Temporada retomada de '{continuar.Caminho}': {temporadaCarregada.AppHost.WorldData.Clubes.Count} clubes, " +
                    $"{temporadaCarregada.AppHost.WorldData.Jogadores.Count} jogadores. " +
                    $"Estado: '{temporadaCarregada.Temporada.Estado}'.");
                // Tarefa 10.3: a partir daqui, o laço interativo de
                // Presentation.Text assume o controle (menu continuar/
                // salvar/sair entre rodadas via ExecutarProximoPasso).
                break;
            }

            case ModoExecucao.NovoJogo:
            default:
            {
                var appHost = CompositionRoot.Build(worldDataPaths, seed: Environment.TickCount);
                Console.WriteLine($"Mundo carregado: {appHost.WorldData.Clubes.Count} clubes, {appHost.WorldData.Jogadores.Count} jogadores.");
                // Tarefa 10.3: a partir daqui, o laço interativo de
                // Presentation.Text assume o controle (Draft → Team Setup →
                // rodadas via ExecutarProximoPasso).
                break;
            }
        }
    }

    private static string ObterDadosDir(string[] args)
    {
        // Único argumento posicional (sem prefixo "--") é o diretório de
        // dados — mesmo comportamento já suportado antes da Tarefa 10.2.
        var posicional = args.FirstOrDefault(a => !a.StartsWith("--", StringComparison.Ordinal));
        return posicional ?? Path.Combine(AppContext.BaseDirectory, "Dados");
    }

    /// <summary>
    /// Tarefa 10.2 (CA2) — interpreta o modo de execução a partir dos
    /// argumentos: <c>--continuar &lt;caminho&gt;</c> retoma um save
    /// existente; <c>--novo-jogo</c> (ou nenhum modo informado — preserva o
    /// comportamento anterior à Tarefa 10.2) inicia uma temporada nova.
    /// </summary>
    private static ModoExecucao InterpretarModo(string[] args)
    {
        for (int i = 0; i < args.Length; i++)
        {
            if (string.Equals(args[i], "--continuar", StringComparison.Ordinal))
            {
                if (i + 1 >= args.Length)
                {
                    throw new ArgumentException("O argumento '--continuar' exige o caminho do save como valor seguinte.");
                }

                return new ModoExecucao.Continuar(args[i + 1]);
            }

            if (string.Equals(args[i], "--novo-jogo", StringComparison.Ordinal))
            {
                return new ModoExecucao.NovoJogo();
            }
        }

        return new ModoExecucao.NovoJogo();
    }

    private abstract record ModoExecucao
    {
        public sealed record NovoJogo : ModoExecucao;

        public sealed record Continuar(string Caminho) : ModoExecucao;
    }
}
