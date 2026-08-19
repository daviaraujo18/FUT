using FutSimulator.DataLoader;
using FutSimulator.Draft;
using FutSimulator.Presentation.Text;
using FutSimulator.Season;
using FutSimulator.World;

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
/// <para>
/// <b>Correção pós-Bug-Finder (Bug 1, bug_report_iteration_10_bug_finder_v1.md):</b>
/// até esta correção, este ponto de entrada apenas confirmava que a sessão
/// (jogo novo ou retomado) havia sido montada e encerrava — sem nunca
/// acionar nenhuma tela de <c>Presentation.Text</c>. A causa raiz era um
/// ciclo de referência de projeto: <c>Presentation.Text</c> referenciava
/// <c>App</c> só para consumir <see cref="AppHost"/>/<see cref="SeasonLoopOrquestrador"/>/
/// <see cref="CompositionRoot"/>, o que impedia <c>App</c> (único projeto
/// <c>Exe</c> da solution) de referenciar <c>Presentation.Text</c> de volta.
/// Esses três tipos (e os demais consumidos apenas por composição —
/// <see cref="TemporadaCarregada"/>, <see cref="TorneiosParticipantes"/>,
/// <see cref="SeasonCalendario"/>, <see cref="ResumoDeTemporada"/>,
/// <see cref="RelatorioDebugTemporada"/>, <see cref="NovaTemporada"/>) foram
/// extraídos para um novo projeto, <c>AppCore</c> (mesmo namespace
/// <c>FutSimulator.App</c> preservado — nenhuma mudança de assinatura),
/// referenciado tanto por <c>App</c> quanto por <c>Presentation.Text</c>,
/// quebrando o ciclo. <c>Program.Main</c> agora de fato aciona o fluxo real:
/// <c>--novo-jogo</c> encadeia <see cref="SelecaoDeClubeConsole.IniciarFluxoDeTemporadaComTeamSetup"/>
/// (Draft + Team Setup do clube do usuário) e monta o calendário real da
/// temporada (<see cref="SeasonLoopOrquestrador.GerarCalendario"/>, mesmo
/// critério de fatiamento dos clubes sorteados entre os três torneios já
/// usado pelos testes de <c>SeasonLoopOrquestrador.IniciarNovaTemporada</c>)
/// antes de entrar no laço real (<see cref="SeasonLoopConsole.Executar"/>);
/// <c>--continuar &lt;caminho&gt;</c> carrega o save e entra direto no
/// mesmo laço, a partir exatamente de onde a temporada parou. Ambos os
/// modos usam <see cref="ConsoleUserInput"/>/<see cref="Console.In"/>/
/// <see cref="Console.Out"/> reais — nunca um stub de teste.
/// </para>
/// </remarks>
public static class Program
{
    private static readonly Formacao FormacaoPadrao = Formacao.Criar("4-4-2").Value;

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
        var userInput = new ConsoleUserInput(Console.In, Console.Out);
        var saida = Console.Out;

        switch (modo)
        {
            case ModoExecucao.Continuar continuar:
            {
                var temporadaCarregada = CompositionRoot.CarregarERetomar(worldDataPaths, continuar.Caminho);
                Console.WriteLine(
                    $"Temporada retomada de '{continuar.Caminho}': {temporadaCarregada.AppHost.WorldData.Clubes.Count} clubes, " +
                    $"{temporadaCarregada.AppHost.WorldData.Jogadores.Count} jogadores. " +
                    $"Estado: '{temporadaCarregada.Temporada.Estado}'.");

                // RF-24/RF-25: o save (SeasonSaveService) não persiste qual
                // clube era o do usuário (débito pré-existente, fora do
                // escopo dos Bugs 1-3) — a retomada entra no laço real sem
                // usuarioClubeId conhecido, mesmo comportamento já suportado
                // por SeasonLoopConsole.Executar (parâmetro opcional) quando
                // o clube do usuário não é rastreado.
                var seasonLoopContinuar = new SeasonLoopConsole(saida, userInput, continuar.Caminho);
                seasonLoopContinuar.Executar(
                    temporadaCarregada.AppHost,
                    temporadaCarregada.Temporada,
                    temporadaCarregada.Calendario,
                    temporadaCarregada.Torneios,
                    temporadaCarregada.ClubesParticipantes);
                break;
            }

            case ModoExecucao.NovoJogo:
            default:
            {
                var appHost = CompositionRoot.Build(worldDataPaths, seed: Environment.TickCount);
                Console.WriteLine($"Mundo carregado: {appHost.WorldData.Clubes.Count} clubes, {appHost.WorldData.Jogadores.Count} jogadores.");

                var seed = unchecked((ulong)(uint)Environment.TickCount);
                var resultado = SelecaoDeClubeConsole.IniciarFluxoDeTemporadaComTeamSetup(
                    appHost, seed, FormacaoPadrao, userInput, saida);

                var clubesComElenco = resultado.Draft.Clubes;

                // Correção pós-Bug-Finder (Bug 1/2): IniciarFluxoDeTemporadaComTeamSetup
                // (Tarefa 10.9) só executa o Team Setup interativo do clube
                // do usuário — os demais clubes saem do Draft sem
                // Escalacao/TeamIdentity. Sem preenchê-los via IA de
                // fallback (mesma já usada pelo modo headless,
                // SeasonLoopOrquestrador.ExecutarTeamSetup), a primeira
                // rodada real falharia (RN-27/RN-28) assim que qualquer
                // clube que não o do usuário entrasse em campo. Não
                // sobrescreve o clube do usuário (usuarioClubeId excluído
                // internamente, mesmo contrato do modo headless da Sprint 8).
                appHost.SeasonLoopOrquestrador.ExecutarTeamSetup(
                    clubesComElenco, resultado.Temporada, resultado.UsuarioClubeId);
                var torneios = MontarTorneiosReais(appHost.WorldData.CompetitionConfigs, clubesComElenco);
                var clubesParticipantes = clubesComElenco.ToDictionary(c => c.Id, c => c);
                var calendario = appHost.SeasonLoopOrquestrador.GerarCalendario(
                    resultado.Temporada, torneios, appHost.SeasonRandomEngine);

                var caminhoDeSave = ObterCaminhoDeSave(args, dadosDir);
                var seasonLoopNovoJogo = new SeasonLoopConsole(saida, userInput, caminhoDeSave);
                seasonLoopNovoJogo.Executar(
                    appHost,
                    resultado.Temporada,
                    calendario,
                    torneios,
                    clubesParticipantes,
                    resultado.UsuarioClubeId);
                break;
            }
        }
    }

    /// <summary>
    /// Fatia os clubes já sorteados/preenchidos pelo Draft (<see cref="DraftResult.Clubes"/>,
    /// via <see cref="SelecaoDeClubeConsole.IniciarFluxoDeTemporadaComTeamSetup"/>)
    /// entre os três torneios reais da temporada (Brasileirão, Copa do
    /// Brasil, Libertadores), identificados por <see cref="FormatoCompeticao"/>
    /// (RN-20 — nunca por nome hardcoded) — mesmo critério de fatiamento
    /// disjunto por <c>NumeroParticipantes</c> já usado pelos testes de
    /// <see cref="SeasonLoopOrquestrador.IniciarNovaTemporada"/> (ex.:
    /// <c>RejogabilidadeTests.MontarTorneios</c>). Nenhuma lógica de sorteio
    /// nova — apenas agrupamento dos clubes já existentes.
    /// </summary>
    private static TorneiosParticipantes MontarTorneiosReais(
        IReadOnlyList<CompetitionConfig> competitionConfigs,
        IReadOnlyList<ClubeParticipante> clubesComElenco)
    {
        var configBrasileirao = competitionConfigs.Single(c => c.Formato == FormatoCompeticao.PontosCorridos);
        var configCopaDoBrasil = competitionConfigs.Single(c => c.Formato == FormatoCompeticao.MataMataPuro);
        var configLibertadores = competitionConfigs.Single(c => c.Formato == FormatoCompeticao.GruposMaisMatamate);

        var clubesBrasileirao = clubesComElenco.Take(configBrasileirao.NumeroParticipantes).ToList();
        var clubesCopaDoBrasil = clubesComElenco
            .Skip(configBrasileirao.NumeroParticipantes)
            .Take(configCopaDoBrasil.NumeroParticipantes)
            .ToList();
        var clubesLibertadores = clubesComElenco
            .Skip(configBrasileirao.NumeroParticipantes + configCopaDoBrasil.NumeroParticipantes)
            .Take(configLibertadores.NumeroParticipantes)
            .ToList();

        return new TorneiosParticipantes(
            configBrasileirao, clubesBrasileirao,
            configCopaDoBrasil, clubesCopaDoBrasil,
            configLibertadores, clubesLibertadores);
    }

    private static string ObterDadosDir(string[] args)
    {
        // Único argumento posicional (sem prefixo "--") é o diretório de
        // dados — mesmo comportamento já suportado antes da Tarefa 10.2.
        var posicional = args.FirstOrDefault(a => !a.StartsWith("--", StringComparison.Ordinal));
        return posicional ?? Path.Combine(AppContext.BaseDirectory, "Dados");
    }

    /// <summary>
    /// Caminho do arquivo de save usado por "Salvar e continuar"/"Salvar e
    /// sair" (Tarefa 10.2/10.3) no modo <c>--novo-jogo</c>. Suporta
    /// <c>--save &lt;caminho&gt;</c> explícito; sem ele, usa
    /// <c>save.json</c> dentro do diretório de dados (mesmo diretório de
    /// <c>clubes.json</c>/<c>jogadores.json</c>).
    /// </summary>
    private static string ObterCaminhoDeSave(string[] args, string dadosDir)
    {
        for (int i = 0; i < args.Length; i++)
        {
            if (string.Equals(args[i], "--save", StringComparison.Ordinal) && i + 1 < args.Length)
            {
                return args[i + 1];
            }
        }

        return Path.Combine(dadosDir, "save.json");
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
