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
            catch (InvalidOperationException exTemp2)
            {
                File.WriteAllText("/tmp/debug_exc.txt", exTemp2.ToString());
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
        // CA de robustez (mantém comportamento pré-existente): --continuar
        // com um caminho de save inexistente propaga a falha de
        // CompositionRoot.CarregarERetomar — nunca chega ao laço real.
        var dadosDir = CriarDiretorioDeDadosTemporario();
        var entradaOriginal = Console.In;
        var saidaOriginal = Console.Out;

        try
        {
            using var entrada = new StringReader(string.Empty);
            using var saida = new StringWriter();
            Console.SetIn(entrada);
            Console.SetOut(saida);

            var caminhoInexistente = Path.Combine(dadosDir, "save-inexistente.json");

            // dadosDir vem antes de "--continuar": ObterDadosDir usa o
            // primeiro argumento posicional (sem "--"), e tanto dadosDir
            // quanto o caminho do save carecem do prefixo — a ordem evita
            // que o caminho do save seja confundido com o diretorio de dados.
            Assert.ThrowsAny<Exception>(() =>
                Program.Main(new[] { dadosDir, "--continuar", caminhoInexistente }));

            Assert.DoesNotContain("Escolha uma opcao:", saida.ToString());
        }
        finally
        {
            Console.SetIn(entradaOriginal);
            Console.SetOut(saidaOriginal);
            Directory.Delete(dadosDir, recursive: true);
        }
    }
}
