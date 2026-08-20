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

    /// <summary>
    /// Ponto de entrada real. Tudo que envolve I/O de usuário/domínio
    /// (Draft, Team Setup, carregar/retomar save) roda em <see cref="Executar"/>
    /// e pode lançar exceções esperáveis de fluxo alternativo em uso normal
    /// (RF-23/RF-24/RF-25) — <see cref="Main"/> as captura aqui e converte em
    /// uma mensagem amigável + código de saída não-zero, em vez de propagar a
    /// stack trace .NET crua para o usuário final (correção pós-Bug-Finder,
    /// Bug 1 do <c>bug_report_iteration_10_bug_finder_v2.md</c>). Só os tipos
    /// de exceção já documentados/esperados pelo domínio são capturados aqui
    /// (mesmo espírito das telas de <c>Presentation.Text</c>, que lançam
    /// <see cref="InvalidOperationException"/> para EOF/Draft sem
    /// candidatos): qualquer outra exceção (bug de programação genuíno)
    /// continua propagando crua — não capturamos <c>Exception</c> genérica.
    /// </summary>
    /// <remarks>
    /// <b>Correção pós-Bug-Finder (Bug 1, <c>bug_report_iteration_10_bug_finder_v3.md</c>):</b>
    /// um save com JSON sintaticamente inválido (não apenas schema/shape
    /// errado) fazia <c>SeasonLoadService.GarantirSchemaVersionCompativel</c>
    /// lançar <see cref="System.Text.Json.JsonException"/> — tipo fora desta
    /// whitelist — resultando em stack trace crua/SIGABRT. Optou-se por
    /// converter essa exceção na origem (<c>SeasonLoadService</c>), como
    /// <see cref="InvalidOperationException"/> (mesma convenção já usada por
    /// todo o resto daquele método para erros de save inválido), em vez de
    /// adicionar mais um tipo a esta whitelist. <b>Débito consciente
    /// registrado:</b> esta whitelist fechada por tipo continua
    /// estruturalmente frágil — qualquer nova chamada de I/O/parsing
    /// introduzida em uma camada interna do domínio (fora de
    /// <c>SeasonLoadService</c>) que não converta sua exceção na origem
    /// pode reintroduzir o mesmo sintoma (stack trace crua) com um tipo
    /// ainda não listado aqui. O Bug Finder sugeriu, como solução estrutural,
    /// uma exceção de domínio dedicada nas bordas do sistema — avaliação
    /// arquitetural sinalizada ao CTO, fora do escopo desta correção pontual.
    /// </remarks>
    public static void Main(string[] args)
    {
        try
        {
            Executar(args);
        }
        catch (Exception ex) when (ex is InvalidOperationException or FileNotFoundException or ArgumentException)
        {
            Console.Error.WriteLine($"Erro: {ex.Message}");
            Console.Error.WriteLine("Encerrando.");
            Environment.ExitCode = 1;
        }
    }

    private static void Executar(string[] args)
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

    /// <summary>
    /// Flags que recebem um valor no token seguinte — usado tanto aqui
    /// quanto por <see cref="ObterArgumentosPosicionais"/> para não
    /// confundir o VALOR de uma flag com um argumento posicional real.
    /// </summary>
    private static readonly string[] FlagsComValor = { "--continuar", "--save" };

    /// <summary>
    /// Correção pós-Bug-Finder (Bug 2, <c>bug_report_iteration_10_bug_finder_v2.md</c>):
    /// antes desta correção, o primeiro token sem prefixo "--" era assumido
    /// como diretório de dados — o que confundia o VALOR de
    /// <c>--continuar &lt;caminho&gt;</c>/<c>--save &lt;caminho&gt;</c> com o
    /// diretório de dados quando a flag aparecia antes do posicional
    /// (ex.: <c>--continuar save.json dadosDir</c>). Agora os tokens que são
    /// valor de uma flag conhecida são explicitamente excluídos antes de
    /// escolher o primeiro posicional restante — o parser fica robusto à
    /// ordem dos argumentos, não apenas à ordem "segura" já coberta pelo
    /// smoke test existente.
    /// </summary>
    private static string ObterDadosDir(string[] args)
    {
        var posicional = ObterArgumentosPosicionais(args).FirstOrDefault();
        return posicional ?? Path.Combine(AppContext.BaseDirectory, "Dados");
    }

    /// <summary>
    /// Todos os tokens de <paramref name="args"/> que não são nem uma flag
    /// conhecida (<c>--novo-jogo</c>, <c>--continuar</c>, <c>--save</c>) nem
    /// o VALOR de uma flag de <see cref="FlagsComValor"/> — ou seja, os
    /// argumentos posicionais "de verdade", robustos à posição relativa das
    /// flags na linha de comando.
    /// </summary>
    private static IEnumerable<string> ObterArgumentosPosicionais(string[] args)
    {
        for (int i = 0; i < args.Length; i++)
        {
            if (FlagsComValor.Contains(args[i], StringComparer.Ordinal))
            {
                i++; // pula o valor da flag — nunca é um posicional.
                continue;
            }

            if (!args[i].StartsWith("--", StringComparison.Ordinal))
            {
                yield return args[i];
            }
        }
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
