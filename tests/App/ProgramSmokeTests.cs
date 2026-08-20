using System.Text;
using FutSimulator.App;
using Xunit;

namespace FutSimulator.Tests.App;

/// <summary>
/// Correção pós-Bug-Finder (Bug 1, <c>bug_report_iteration_10_bug_finder_v1.md</c>):
/// smoke test explicitamente sugerido pelo relatório — invoca
/// <see cref="Program.Main"/> de fato (não uma tela isolada de
/// <c>Presentation.Text</c> chamada diretamente por teste) com
/// <see cref="Console.In"/>/<see cref="Console.Out"/> redirecionados para um
/// <see cref="StringReader"/>/<see cref="StringWriter"/> fake, e confirma que
/// o menu interativo real (<c>"Escolha uma opcao:"</c>, <c>SeasonLoopConsole</c>)
/// aparece na saída — a lacuna exata que o Bug 1 documentou (antes desta
/// correção, <c>Program.Main</c> só confirmava "Mundo carregado" e encerrava,
/// pois <c>App.csproj</c> não podia referenciar <c>Presentation.Text.csproj</c>
/// sem criar um ciclo de projeto).
/// </summary>
public class ProgramSmokeTests
{
    // WorldLoader (RN de carga) exige um minimo de 20 clubes e 400 jogadores
    // no mundo — mesmo minimo de producao, nao um valor arbitrario do teste.
    private const int NumeroDeClubes = 20;

    /// <summary>
    /// Sequência de entrada determinística para o fluxo completo
    /// <c>--novo-jogo</c>: seleção de clube (1 linha) + Draft do clube do
    /// usuário (20 linhas — a formação "4-4-2" tem exatamente 20 slots,
    /// 11 titulares + 9 reservas, e "0" é sempre um índice válido enquanto o
    /// pool de candidatos daquele slot não estiver vazio, já que o pool
    /// nunca reaproveita um candidato já escolhido) + Team Setup (32 linhas).
    /// </summary>
    /// <remarks>
    /// O Draft preenche <c>ClubeParticipante.Elenco</c> na MESMA ordem dos 20
    /// slots da formação (titulares primeiro, depois reservas — mesma ordem
    /// de <c>FormacaoHelper.CriarSlots</c>), então os índices "0,1,...,10"
    /// para os titulares e "11,...,19" para as reservas em
    /// <c>TeamSetupConsole.CapturarJogadores</c> reproduzem exatamente essa
    /// mesma ordem — únicos (nunca o Bug 5, índice repetido) E
    /// posicionalmente compatíveis com a <c>Formacao</c> (nunca dependem de
    /// adivinhação): índices constantes ("0" para captação/cobradores/
    /// TeamIdentity) não têm restrição de unicidade nem de posição.
    /// </remarks>
    private static string GerarEntradaDoFluxoCompleto()
    {
        var linhas = new List<string>();

        linhas.Add("0"); // SelecaoDeClubeConsole.SelecionarClube

        for (int i = 0; i < 20; i++)
        {
            linhas.Add("0"); // Draft — 20 slots do clube do usuário (4-4-2)
        }

        for (int i = 0; i <= 19; i++)
        {
            linhas.Add(i.ToString()); // titulares (0-10) + reservas (11-19), na ordem do elenco
        }

        linhas.Add("0"); // capitao (indice dentro dos titulares)
        linhas.Add("0"); // cobrador de penaltis (0 = nenhum)
        linhas.Add("0"); // cobrador de faltas (0 = nenhum)
        linhas.Add("0"); // cobrador de escanteios (0 = nenhum)
        linhas.Add("0"); // VisaoTatica (primeiro valor do enum)
        linhas.Add("0"); // Pressao
        linhas.Add("0"); // LinhaDefensiva
        linhas.Add("0"); // Amplitude
        linhas.Add("0"); // Ritmo
        linhas.Add("0"); // Construcao (primeiro valor do enum)
        linhas.Add("0"); // Transicao (primeiro valor do enum)
        linhas.Add("0"); // Customizar funcoes individuais? [0] Nao

        // Margem de seguranca: linhas extras (sempre "0", sempre valida em
        // qualquer EscolherIndice(0, max>0)) cobrindo o primeiro prompt do
        // menu do laco real (SeasonLoopConsole) e alem — a asercao so exige
        // que "Escolha uma opcao:" tenha aparecido na saida, o que ja
        // acontece antes desta linha extra ser sequer lida.
        for (int i = 0; i < 200; i++)
        {
            linhas.Add("0");
        }

        return string.Join('\n', linhas);
    }

    /// <summary>
    /// Escreve um diretório de dados sintético em disco (mesmo schema JSON
    /// lido por <see cref="FutSimulator.DataLoader.WorldLoader"/>): 12
    /// clubes e 80 jogadores POR posição (mesmo critério de profundidade de
    /// pool já usado por <c>SelecaoDeClubeConsoleTests.CriarMundoParaDraft</c>
    /// — margem suficiente para o Draft preencher os 11 slots de "4-4-2" de
    /// todos os clubes sem esgotar nenhuma posição) e um
    /// <c>competition_configs.json</c> com <c>NumeroParticipantes</c> pequeno
    /// (4+4+4 = 12, exatamente o total de clubes), já que os valores reais de
    /// produção (20+64+32) exigiriam um mundo muito maior só para este teste.
    /// </summary>
    private static string CriarDiretorioDeDadosTemporario()
    {
        var dadosDir = Path.Combine(Path.GetTempPath(), "fut-simulator-program-smoke-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dadosDir);

        string[] posicoes =
        {
            "Goleiro", "Zagueiro", "LateralDireito", "LateralEsquerdo", "VolanteDefensivo",
            "Meia", "MeiaAtacante", "PontaDireita", "PontaEsquerda", "CentroAvante",
        };

        var clubesJson = new StringBuilder("[\n");
        var estadiosJson = new StringBuilder("[\n");
        for (int i = 0; i < NumeroDeClubes; i++)
        {
            if (i > 0)
            {
                clubesJson.Append(",\n");
                estadiosJson.Append(",\n");
            }

            var idClube = $"c{i:D3}";
            var idEstadio = $"e{i:D3}";
            clubesJson.Append(
                "{\"id\":\"" + idClube + "\",\"nome\":\"Clube " + i + "\",\"pais\":\"Brasil\",\"sigla\":\"C" + i.ToString("D2") +
                "\",\"cores\":\"Azul\",\"estadioId\":\"" + idEstadio + "\",\"competicoes\":[\"Brasileirao\"]}");
            estadiosJson.Append(
                "{\"id\":\"" + idEstadio + "\",\"nome\":\"Estadio " + i + "\",\"cidade\":\"Cidade " + i +
                "\",\"capacidade\":30000,\"dimensoes\":{\"comprimentoLogico\":105,\"larguraLogica\":68}}");
        }

        clubesJson.Append("\n]\n");
        estadiosJson.Append("\n]\n");

        // A formacao "4-4-2" (11 titulares + 9 reservas = 20 slots por
        // clube) usa Meia em 6 dos 20 slots — com 20 clubes, o Draft precisa
        // de ate 120 candidatos de Meia (o pior caso entre as 10 posicoes).
        // 150 por posicao (1500 jogadores no total, acima do minimo de 400
        // exigido por WorldLoader) da margem suficiente para o Draft nunca
        // esgotar nenhuma posicao, independente de quantos clubes participem.
        const int JogadoresPorPosicao = 150;
        var jogadoresJson = new StringBuilder("[\n");
        bool primeiroJogador = true;
        int jogadorIdx = 0;
        foreach (var posicao in posicoes)
        {
            for (int i = 0; i < JogadoresPorPosicao; i++)
            {
                if (!primeiroJogador)
                {
                    jogadoresJson.Append(",\n");
                }

                primeiroJogador = false;

                var clubeOrigem = $"c{(i % NumeroDeClubes):D3}";
                var idJogador = $"j{jogadorIdx:D5}";
                jogadoresJson.Append(
                    "{\"id\":\"" + idJogador + "\",\"nome\":\"Jogador " + jogadorIdx +
                    "\",\"idade\":25,\"nacionalidade\":\"Brasil\",\"posicaoPrincipal\":\"" + posicao +
                    "\",\"posicoesSecundarias\":[],\"clubeOrigem\":\"" + clubeOrigem +
                    "\",\"tecnicos\":{\"passe\":70,\"finalizacao\":65,\"drible\":60,\"cruzamento\":55,\"chuteDeLonge\":50,\"cabeceio\":75}," +
                    "\"fisicos\":{\"velocidade\":70,\"forca\":65,\"resistencia\":60,\"agilidade\":55}," +
                    "\"mentais\":{\"decisao\":70,\"posicionamento\":65,\"lideranca\":60,\"agressividade\":55}}");

                jogadorIdx++;
            }
        }

        jogadoresJson.Append("\n]\n");

        File.WriteAllText(Path.Combine(dadosDir, "clubes.json"), clubesJson.ToString());
        File.WriteAllText(Path.Combine(dadosDir, "estadios.json"), estadiosJson.ToString());
        File.WriteAllText(Path.Combine(dadosDir, "jogadores.json"), jogadoresJson.ToString());

        File.WriteAllText(Path.Combine(dadosDir, "competition_configs.json"), """
        [
          {
            "nome": "Brasileirao",
            "formato": "PontosCorridos",
            "numeroRodadas": 6,
            "numeroParticipantes": 4,
            "criteriosDesempate": ["vitorias", "saldoDeGols", "golsPro"],
            "knockoutRules": { "temProrrogacao": false, "temPenaltis": false, "golForaDesempata": false },
            "classificadosPorFase": 0
          },
          {
            "nome": "Copa do Brasil",
            "formato": "MataMataPuro",
            "numeroRodadas": 2,
            "numeroParticipantes": 4,
            "criteriosDesempate": ["agregado"],
            "knockoutRules": { "temProrrogacao": true, "temPenaltis": true, "golForaDesempata": false },
            "classificadosPorFase": 0
          },
          {
            "nome": "Libertadores",
            "formato": "GruposMaisMatamate",
            "numeroRodadas": 6,
            "numeroParticipantes": 4,
            "criteriosDesempate": ["vitorias", "saldoDeGols", "golsPro"],
            "knockoutRules": { "temProrrogacao": true, "temPenaltis": true, "golForaDesempata": false },
            "classificadosPorFase": 2
          }
        ]
        """);

        return dadosDir;
    }

    [Fact]
    public void Main_NovoJogo_AcionaOFluxoRealETrasOMenuDoLacoDeTemporada()
    {
        var dadosDir = CriarDiretorioDeDadosTemporario();
        var entradaOriginal = Console.In;
        var saidaOriginal = Console.Out;

        try
        {
            using var entrada = new StringReader(GerarEntradaDoFluxoCompleto());
            using var saida = new StringWriter();
            Console.SetIn(entrada);
            Console.SetOut(saida);

            try
            {
                Program.Main(new[] { "--novo-jogo", dadosDir });
            }
            catch (InvalidOperationException)
            {
                // A entrada cíclica é finita (4000 linhas): se a temporada
                // pequena (4+4+4 participantes) ainda estiver em andamento
                // quando ela se esgota, ConsoleUserInput.EscolherIndice lança
                // InvalidOperationException por EOF (comportamento já
                // documentado/esperado — Bug 4, fora do escopo desta
                // correção). Irrelevante para esta asserção: o menu real já
                // apareceu na saída muito antes de a entrada se esgotar.
            }

            var textoDeSaida = saida.ToString();
            Assert.Contains("Fut Simulator", textoDeSaida);
            Assert.Contains("Mundo carregado", textoDeSaida);
            Assert.Contains("Draft concluido", textoDeSaida);
            Assert.Contains("Team Setup", textoDeSaida);
            Assert.Contains("Escolha uma opcao:", textoDeSaida);
        }
        finally
        {
            Console.SetIn(entradaOriginal);
            Console.SetOut(saidaOriginal);
            Directory.Delete(dadosDir, recursive: true);
        }
    }

    [Fact]
    public void Main_Continuar_CaminhoInvalido_NaoAcionaOMenuESinalizaFalha()
    {
        // Correção pós-Bug-Finder (Bug 1, bug_report_iteration_10_bug_finder_v2.md):
        // --continuar com um caminho de save inexistente não deve mais
        // propagar a FileNotFoundException crua de
        // CompositionRoot.CarregarERetomar/SeasonLoadService.Carregar —
        // Program.Main agora a captura e converte em mensagem amigavel
        // (stderr) + Environment.ExitCode != 0, nunca chegando ao laco real.
        var dadosDir = CriarDiretorioDeDadosTemporario();
        var entradaOriginal = Console.In;
        var saidaOriginal = Console.Out;
        var erroOriginal = Console.Error;
        var exitCodeOriginal = Environment.ExitCode;

        try
        {
            using var entrada = new StringReader(string.Empty);
            using var saida = new StringWriter();
            using var erro = new StringWriter();
            Console.SetIn(entrada);
            Console.SetOut(saida);
            Console.SetError(erro);
            Environment.ExitCode = 0;

            var caminhoInexistente = Path.Combine(dadosDir, "save-inexistente.json");

            // dadosDir vem antes de "--continuar": ordem "segura" ja coberta
            // por este teste desde a correcao do Bug 2 (ObterDadosDir agora
            // e robusto a qualquer ordem — ver
            // Main_Continuar_ComOrdemDeArgumentosInvertida_ResolveMesmoDadosDir).
            Program.Main(new[] { dadosDir, "--continuar", caminhoInexistente });

            Assert.DoesNotContain("Escolha uma opcao:", saida.ToString());
            Assert.Contains("Erro:", erro.ToString());
            Assert.Contains(caminhoInexistente, erro.ToString());
            Assert.NotEqual(0, Environment.ExitCode);
        }
        finally
        {
            Console.SetIn(entradaOriginal);
            Console.SetOut(saidaOriginal);
            Console.SetError(erroOriginal);
            Environment.ExitCode = exitCodeOriginal;
            Directory.Delete(dadosDir, recursive: true);
        }
    }

    [Fact]
    public void Main_Continuar_SaveComJsonSintaticamenteInvalido_ExibeMensagemAmigavelSemStackTrace()
    {
        // Correção pós-Bug-Finder (Bug 1, bug_report_iteration_10_bug_finder_v3.md):
        // um save cujo CONTEUDO nao e sequer JSON sintaticamente valido
        // (arquivo corrompido/truncado/editado a mao incorretamente) fazia
        // SeasonLoadService.GarantirSchemaVersionCompativel lancar
        // System.Text.Json.JsonException direto de JsonDocument.Parse — tipo
        // fora da whitelist de Program.Main, resultando em stack trace crua
        // e SIGABRT (exit code 134). Diferente de
        // Main_Continuar_CaminhoInvalido_NaoAcionaOMenuESinalizaFalha (save
        // AUSENTE), aqui o arquivo existe mas seu conteudo e sintaticamente
        // invalido. SeasonLoadService agora converte a JsonException na
        // origem para InvalidOperationException (ja capturada por Main).
        var dadosDir = CriarDiretorioDeDadosTemporario();
        var entradaOriginal = Console.In;
        var saidaOriginal = Console.Out;
        var erroOriginal = Console.Error;
        var exitCodeOriginal = Environment.ExitCode;

        var caminhoSaveCorrompido = Path.Combine(dadosDir, "save-corrompido.json");
        File.WriteAllText(caminhoSaveCorrompido, "{ isto nao eh json valido !!! ][");

        try
        {
            using var entrada = new StringReader(string.Empty);
            using var saida = new StringWriter();
            using var erro = new StringWriter();
            Console.SetIn(entrada);
            Console.SetOut(saida);
            Console.SetError(erro);
            Environment.ExitCode = 0;

            Program.Main(new[] { dadosDir, "--continuar", caminhoSaveCorrompido });

            var textoDeErro = erro.ToString();
            Assert.DoesNotContain("Escolha uma opcao:", saida.ToString());
            Assert.Contains("Erro:", textoDeErro);
            Assert.DoesNotContain("Unhandled exception", textoDeErro);
            Assert.DoesNotContain("System.Text.Json", textoDeErro);
            Assert.NotEqual(0, Environment.ExitCode);
        }
        finally
        {
            Console.SetIn(entradaOriginal);
            Console.SetOut(saidaOriginal);
            Console.SetError(erroOriginal);
            Environment.ExitCode = exitCodeOriginal;
            Directory.Delete(dadosDir, recursive: true);
        }
    }

    [Fact]
    public void Main_Continuar_ComOrdemDeArgumentosInvertida_ResolveMesmoDadosDir()
    {
        // Correção pós-Bug-Finder (Bug 2, bug_report_iteration_10_bug_finder_v2.md):
        // "--continuar <save> <dadosDir>" (flag ANTES do posicional) deve
        // resolver o MESMO dadosDir que "<dadosDir> --continuar <save>" —
        // antes da correção, o valor de "--continuar" era erroneamente
        // interpretado como dadosDir quando aparecia primeiro, produzindo
        // uma mensagem de erro enganosa ("dados nao encontrados" em vez do
        // erro real de save ausente).
        var dadosDir = CriarDiretorioDeDadosTemporario();
        var entradaOriginal = Console.In;
        var saidaOriginal = Console.Out;
        var erroOriginal = Console.Error;
        var exitCodeOriginal = Environment.ExitCode;

        try
        {
            var caminhoInexistente = Path.Combine(dadosDir, "save-inexistente.json");

            using (var entrada = new StringReader(string.Empty))
            using (var saida = new StringWriter())
            using (var erro = new StringWriter())
            {
                Console.SetIn(entrada);
                Console.SetOut(saida);
                Console.SetError(erro);
                Environment.ExitCode = 0;

                // Ordem invertida: "--continuar <save>" ANTES do dadosDir
                // posicional — antes da correcao do Bug 2, isso fazia
                // ObterDadosDir tratar caminhoInexistente como dadosDir.
                Program.Main(new[] { "--continuar", caminhoInexistente, dadosDir });

                // Mesmo com a ordem invertida, o erro relatado deve ser
                // especificamente sobre o SAVE ausente (prova de que
                // dadosDir foi resolvido corretamente e o mundo carregou) —
                // nunca sobre "Dados do mundo nao encontrados".
                var textoDeErro = erro.ToString();
                Assert.Contains(caminhoInexistente, textoDeErro);
                Assert.DoesNotContain("Dados do mundo", saida.ToString());
                Assert.NotEqual(0, Environment.ExitCode);
            }
        }
        finally
        {
            Console.SetIn(entradaOriginal);
            Console.SetOut(saidaOriginal);
            Console.SetError(erroOriginal);
            Environment.ExitCode = exitCodeOriginal;
            Directory.Delete(dadosDir, recursive: true);
        }
    }

    [Fact]
    public void Main_NovoJogo_DraftSemCandidatosSuficientes_ExibeMensagemAmigavelSemStackTrace()
    {
        // Correção pós-Bug-Finder (Bug 1, bug_report_iteration_10_bug_finder_v2.md):
        // um dataset com pool de candidatos insuficiente para alguma posicao
        // (RF-11) faz o Draft lancar InvalidOperationException — antes da
        // correcao, essa excecao derrubava o processo real com stack trace
        // crua. Agora Program.Main a captura e exibe mensagem amigavel.
        var dadosDir = CriarDiretorioDeDadosInsuficienteParaDraft();
        var entradaOriginal = Console.In;
        var saidaOriginal = Console.Out;
        var erroOriginal = Console.Error;
        var exitCodeOriginal = Environment.ExitCode;

        try
        {
            using var entrada = new StringReader(string.Concat(Enumerable.Repeat("0\n", 500)));
            using var saida = new StringWriter();
            using var erro = new StringWriter();
            Console.SetIn(entrada);
            Console.SetOut(saida);
            Console.SetError(erro);
            Environment.ExitCode = 0;

            Program.Main(new[] { "--novo-jogo", dadosDir });

            Assert.Contains("Erro:", erro.ToString());
            Assert.DoesNotContain("Unhandled exception", erro.ToString());
            Assert.DoesNotContain("   at ", erro.ToString());
            Assert.NotEqual(0, Environment.ExitCode);
        }
        finally
        {
            Console.SetIn(entradaOriginal);
            Console.SetOut(saidaOriginal);
            Console.SetError(erroOriginal);
            Environment.ExitCode = exitCodeOriginal;
            Directory.Delete(dadosDir, recursive: true);
        }
    }

    /// <summary>
    /// Variante de <see cref="CriarDiretorioDeDadosTemporario"/> com apenas 1
    /// jogador por posição (em vez de 150) — insuficiente para o Draft
    /// preencher os 20 slots de todos os clubes de "4-4-2" sem esgotar
    /// alguma posição, reproduzindo o cenário real do Bug 1 (RF-11).
    /// </summary>
    private static string CriarDiretorioDeDadosInsuficienteParaDraft()
    {
        var dadosDir = Path.Combine(Path.GetTempPath(), "fut-simulator-program-smoke-draft-insuf-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dadosDir);

        string[] posicoes =
        {
            "Goleiro", "Zagueiro", "LateralDireito", "LateralEsquerdo", "VolanteDefensivo",
            "Meia", "MeiaAtacante", "PontaDireita", "PontaEsquerda", "CentroAvante",
        };

        var clubesJson = new StringBuilder("[\n");
        var estadiosJson = new StringBuilder("[\n");
        for (int i = 0; i < NumeroDeClubes; i++)
        {
            if (i > 0)
            {
                clubesJson.Append(",\n");
                estadiosJson.Append(",\n");
            }

            var idClube = $"c{i:D3}";
            var idEstadio = $"e{i:D3}";
            clubesJson.Append(
                "{\"id\":\"" + idClube + "\",\"nome\":\"Clube " + i + "\",\"pais\":\"Brasil\",\"sigla\":\"C" + i.ToString("D2") +
                "\",\"cores\":\"Azul\",\"estadioId\":\"" + idEstadio + "\",\"competicoes\":[\"Brasileirao\"]}");
            estadiosJson.Append(
                "{\"id\":\"" + idEstadio + "\",\"nome\":\"Estadio " + i + "\",\"cidade\":\"Cidade " + i +
                "\",\"capacidade\":30000,\"dimensoes\":{\"comprimentoLogico\":105,\"larguraLogica\":68}}");
        }

        clubesJson.Append("\n]\n");
        estadiosJson.Append("\n]\n");

        // Todas as posicoes com pool normal (150, acima do minimo de 400
        // jogadores exigido por WorldLoader), exceto "Meia": apenas 2
        // candidatos — com 20 clubes disputando o Draft (formacao "4-4-2"
        // usa Meia em 6 dos 20 slots), o pool de Meia se esgota assim que o
        // 1o clube tenta preencher seu 2o slot de Meia, reproduzindo
        // exatamente o RF-11 ("Nenhum candidato disponivel para o clube <X>
        // no slot <N>") relatado pelo Bug 1 do v2 — sem disparar a validacao
        // generica de "pool insuficiente de jogadores" do WorldLoader antes
        // de sequer chegar ao Draft.
        var jogadoresJson = new StringBuilder("[\n");
        bool primeiroJogador = true;
        int jogadorIdx = 0;
        foreach (var posicao in posicoes)
        {
            var jogadoresDestaPosicao = posicao == "Meia" ? 2 : 150;
            for (int i = 0; i < jogadoresDestaPosicao; i++)
            {
                if (!primeiroJogador)
                {
                    jogadoresJson.Append(",\n");
                }

                primeiroJogador = false;

                var clubeOrigem = $"c{(i % NumeroDeClubes):D3}";
                var idJogador = $"j{jogadorIdx:D5}";
                jogadoresJson.Append(
                    "{\"id\":\"" + idJogador + "\",\"nome\":\"Jogador " + jogadorIdx +
                    "\",\"idade\":25,\"nacionalidade\":\"Brasil\",\"posicaoPrincipal\":\"" + posicao +
                    "\",\"posicoesSecundarias\":[],\"clubeOrigem\":\"" + clubeOrigem +
                    "\",\"tecnicos\":{\"passe\":70,\"finalizacao\":65,\"drible\":60,\"cruzamento\":55,\"chuteDeLonge\":50,\"cabeceio\":75}," +
                    "\"fisicos\":{\"velocidade\":70,\"forca\":65,\"resistencia\":60,\"agilidade\":55}," +
                    "\"mentais\":{\"decisao\":70,\"posicionamento\":65,\"lideranca\":60,\"agressividade\":55}}");

                jogadorIdx++;
            }
        }

        jogadoresJson.Append("\n]\n");

        File.WriteAllText(Path.Combine(dadosDir, "clubes.json"), clubesJson.ToString());
        File.WriteAllText(Path.Combine(dadosDir, "estadios.json"), estadiosJson.ToString());
        File.WriteAllText(Path.Combine(dadosDir, "jogadores.json"), jogadoresJson.ToString());

        File.WriteAllText(Path.Combine(dadosDir, "competition_configs.json"), """
        [
          {
            "nome": "Brasileirao",
            "formato": "PontosCorridos",
            "numeroRodadas": 6,
            "numeroParticipantes": 4,
            "criteriosDesempate": ["vitorias", "saldoDeGols", "golsPro"],
            "knockoutRules": { "temProrrogacao": false, "temPenaltis": false, "golForaDesempata": false },
            "classificadosPorFase": 0
          },
          {
            "nome": "Copa do Brasil",
            "formato": "MataMataPuro",
            "numeroRodadas": 2,
            "numeroParticipantes": 4,
            "criteriosDesempate": ["agregado"],
            "knockoutRules": { "temProrrogacao": true, "temPenaltis": true, "golForaDesempata": false },
            "classificadosPorFase": 0
          },
          {
            "nome": "Libertadores",
            "formato": "GruposMaisMatamate",
            "numeroRodadas": 6,
            "numeroParticipantes": 4,
            "criteriosDesempate": ["vitorias", "saldoDeGols", "golsPro"],
            "knockoutRules": { "temProrrogacao": true, "temPenaltis": true, "golForaDesempata": false },
            "classificadosPorFase": 2
          }
        ]
        """);

        return dadosDir;
    }

    [Fact]
    public void Main_NovoJogo_SemArgumentosExtrasDeDadosDir_ChegaAoMenuUsandoODatasetVersionado()
    {
        // Correção pós-Bug-Finder (Bug 3, bug_report_iteration_10_bug_finder_v2.md):
        // "dotnet run --project src/App -- --novo-jogo" sem nenhum argumento
        // extra de diretorio de dados deve resolver "Dados/" versionado ao
        // lado do executavel (AppContext.BaseDirectory/Dados, copiado do
        // dataset em src/App/Dados via App.csproj) e chegar ate o menu real
        // — nao apenas "Dados do mundo nao encontrados".
        var dadosDirPadrao = Path.Combine(AppContext.BaseDirectory, "Dados");
        Assert.True(
            File.Exists(Path.Combine(dadosDirPadrao, "clubes.json")),
            $"Dataset de producao versionado nao encontrado em '{dadosDirPadrao}' — " +
            "confirme que App.csproj copia 'Dados/**/*.json' para o diretorio de saida.");

        var entradaOriginal = Console.In;
        var saidaOriginal = Console.Out;

        try
        {
            using var entrada = new StringReader(GerarEntradaDoFluxoCompleto());
            using var saida = new StringWriter();
            Console.SetIn(entrada);
            Console.SetOut(saida);

            try
            {
                // Nenhum argumento posicional de dadosDir — exatamente o
                // comando que um usuario real roda pela primeira vez.
                Program.Main(new[] { "--novo-jogo" });
            }
            catch (InvalidOperationException)
            {
                // Mesma tolerancia a EOF da entrada ciclica finita já
                // documentada em Main_NovoJogo_AcionaOFluxoRealETrasOMenuDoLacoDeTemporada.
            }

            var textoDeSaida = saida.ToString();
            Assert.DoesNotContain("Dados do mundo não encontrados", textoDeSaida);
            Assert.Contains("Mundo carregado", textoDeSaida);
            Assert.Contains("Escolha uma opcao:", textoDeSaida);
        }
        finally
        {
            Console.SetIn(entradaOriginal);
            Console.SetOut(saidaOriginal);
        }
    }
}
