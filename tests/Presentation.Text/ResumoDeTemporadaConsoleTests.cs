using FutSimulator.App;
using FutSimulator.CompetitionSystem;
using FutSimulator.Core;
using FutSimulator.DataLoader;
using FutSimulator.Draft;
using FutSimulator.Presentation.Text;
using FutSimulator.Season;
using FutSimulator.World;
using Xunit;

namespace FutSimulator.Tests.Presentation.Text;

/// <summary>
/// Tarefa 10.11 — tela de resumo de fim de temporada e rejogabilidade
/// (<see cref="ResumoDeTemporadaConsole"/>): formata o
/// <see cref="ResumoDeTemporada"/> já composto (Tarefa 9.9) sem recalcular
/// nenhum dado e oferece iniciar nova temporada (RF-01) reaproveitando a
/// MESMA instância corrente de <see cref="SeasonLoopOrquestrador"/> — reforço
/// explícito de L19/BF9-13.
/// </summary>
public class ResumoDeTemporadaConsoleTests
{
    private static readonly string FixturesDir =
        Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "Fixtures");

    private static WorldDataPaths ValidPaths => new(
        Path.Combine(FixturesDir, "clubes.json"),
        Path.Combine(FixturesDir, "jogadores.json"),
        Path.Combine(FixturesDir, "estadios.json"),
        Path.Combine(FixturesDir, "competition_configs.json"));

    // ──────────────────────────────
    // Fixture — mesmo padrão de SeasonLoopConsoleTests (Tarefa 10.3) /
    // RejogabilidadeTests (Tarefa 9.11): 4 clubes por torneio, três
    // CompetitionConfig derivadas das configs REAIS do WorldData carregado do
    // disco.
    // ──────────────────────────────

    private static Clube CriarClube(string id, string nome) => new(
        ClubeId.From(id), nome, "Brasil", "XXX", "#FFF",
        EstadioId.From($"estadio_{id}"), new List<string> { "Brasileirao" });

    private static Jogador CriarJogador(string id, string nome, Posicao posicao, ClubeId clubeOrigem) => new(
        JogadorId.From(id), nome, 25, "Brasil", posicao, new List<Posicao>(),
        new AtributosTecnicos(70, 65, 60, 55, 50, 75),
        new AtributosFisicos(70, 65, 60, 55),
        new AtributosMentais(70, 65, 60, 55),
        clubeOrigem);

    private static ClubeParticipante CriarParticipanteConfigurado(string clubeId, string nome, string formacaoNome = "4-4-2")
    {
        var clube = CriarClube(clubeId, nome);
        var formacao = Formacao.Criar(formacaoNome).Value;
        var participante = new ClubeParticipante(clube, formacao);

        var slots = FormacaoHelper.ObterSlots(formacaoNome).Value;
        var elenco = slots.Select((s, i) => CriarJogador($"{clubeId}_j{i:D2}", $"Jogador {clubeId} {i}", s.Posicao, clube.Id)).ToList();
        participante.PreencherElenco(elenco);

        var ids = elenco.Select(j => j.Id).ToArray();
        participante.Escalacao = Escalacao.Criar(ids.Take(11).ToArray(), ids.Skip(11).Take(9).ToArray(), ids[0]).Value;
        participante.TeamIdentity = TeamIdentity.Default;

        return participante;
    }

    private static (TorneiosParticipantes torneios, Dictionary<ClubeParticipanteId, ClubeParticipante> clubesParticipantes)
        CriarFixtureTresTorneios(WorldData worldData)
    {
        var configBrasileiraoReal = worldData.CompetitionConfigs.Single(c => c.Formato == FormatoCompeticao.PontosCorridos);
        var configCopaDoBrasilReal = worldData.CompetitionConfigs.Single(c => c.Formato == FormatoCompeticao.MataMataPuro);
        var configLibertadoresReal = worldData.CompetitionConfigs.Single(c => c.Formato == FormatoCompeticao.GruposMaisMatamate);

        var clubesBrasileirao = Enumerable.Range(0, 4).Select(i => CriarParticipanteConfigurado($"br{i}", $"Brasileirao FC {i}")).ToList();
        var clubesCopa = Enumerable.Range(0, 4).Select(i => CriarParticipanteConfigurado($"cb{i}", $"Copa FC {i}")).ToList();
        var clubesLibertadores = Enumerable.Range(0, 4).Select(i => CriarParticipanteConfigurado($"lib{i}", $"Libertadores FC {i}")).ToList();

        var configBrasileirao = configBrasileiraoReal with { NumeroParticipantes = 4 };
        var configCopaDoBrasil = configCopaDoBrasilReal with { NumeroParticipantes = 4 };
        var configLibertadores = configLibertadoresReal with { NumeroParticipantes = 4, NumeroRodadas = 6, ClassificadosPorFase = 2 };

        var torneios = new TorneiosParticipantes(
            configBrasileirao, clubesBrasileirao,
            configCopaDoBrasil, clubesCopa,
            configLibertadores, clubesLibertadores);

        var todosOsClubes = clubesBrasileirao.Concat(clubesCopa).Concat(clubesLibertadores)
            .ToDictionary(c => c.Id, c => c);

        return (torneios, todosOsClubes);
    }

    /// <summary>
    /// Executa uma temporada headless reduzida até o encerramento (mesmo
    /// padrão de <c>SeasonLoopConsoleTests.CriarSessaoPronta</c>, avançado até
    /// <see cref="SeasonState.Encerrada"/> via <see cref="SeasonLoopConsole"/>)
    /// e devolve o <see cref="ResumoDeTemporada"/> já composto, pronto para
    /// alimentar <see cref="ResumoDeTemporadaConsole"/> sem recalcular nada.
    /// </summary>
    private static (AppHost appHost, ResumoDeTemporada resumo, Dictionary<ClubeParticipanteId, ClubeParticipante> clubesParticipantes)
        CriarTemporadaEncerrada(int seed)
    {
        var appHost = CompositionRoot.Build(ValidPaths, seed);
        var (torneios, clubesParticipantes) = CriarFixtureTresTorneios(appHost.WorldData);
        var temporada = new Temporada((ulong)seed);
        Assert.True(temporada.AvancarParaEmAndamento().IsSuccess);
        var calendario = appHost.SeasonLoopOrquestrador.GerarCalendario(temporada, torneios, appHost.SeasonRandomEngine);

        using var saidaLoop = new StringWriter();
        var loopConsole = new SeasonLoopConsole(saidaLoop, new FilaDeComandosFake(Array.Empty<int>()), caminhoDeSave: "ignorado.json");
        var resultado = loopConsole.Executar(appHost, temporada, calendario, torneios, clubesParticipantes);

        Assert.Equal(ResultadoExecucaoLoop.TemporadaCompleta, resultado);

        var resumo = appHost.SeasonLoopOrquestrador.ObterResumoDeTemporada(temporada);

        return (appHost, resumo, clubesParticipantes);
    }

    /// <summary>
    /// Mundo base reutilizável para <see cref="SeasonLoopOrquestrador.IniciarNovaTemporada"/>
    /// (mesmo padrão de <c>RejogabilidadeTests.CriarMundoParaDraft</c>): clubes
    /// e jogadores frescos, nunca reaproveitando os <see cref="ClubeParticipante"/>
    /// da temporada já encerrada (o elenco de um participante só se preenche
    /// uma vez).
    /// </summary>
    private static (IReadOnlyList<Clube> ClubesBase, IReadOnlyList<Jogador> Jogadores) CriarMundoParaNovaTemporada(int numeroDeClubes)
    {
        var clubes = Enumerable.Range(0, numeroDeClubes)
            .Select(i => CriarClube($"nc{i:D3}", $"Novo Clube {i}"))
            .ToList();

        var jogadores = new List<Jogador>();
        int jogadorIdx = 0;
        foreach (Posicao pos in Enum.GetValues<Posicao>())
        {
            for (int i = 0; i < 80; i++)
            {
                jogadores.Add(CriarJogador(
                    $"nj{jogadorIdx:D5}", $"Novo Jogador {jogadorIdx}", pos, clubes[i % clubes.Count].Id));
                jogadorIdx++;
            }
        }

        return (clubes, jogadores);
    }

    private static CompetitionConfig CriarConfigBrasileirao(int numeroParticipantes) => new(
        Nome: "Brasileirão",
        Formato: FormatoCompeticao.PontosCorridos,
        NumeroRodadas: 1,
        NumeroParticipantes: numeroParticipantes,
        CriteriosDesempate: new List<string> { "vitorias", "saldoDeGols", "golsPro" },
        KnockoutRules: new KnockoutRules(TemProrrogacao: false, TemPenaltis: false, GolForaDesempata: false),
        ClassificadosPorFase: 0);

    private static CompetitionConfig CriarConfigCopaDoBrasil(int numeroParticipantes) => new(
        Nome: "Copa do Brasil",
        Formato: FormatoCompeticao.MataMataPuro,
        NumeroRodadas: 1,
        NumeroParticipantes: numeroParticipantes,
        CriteriosDesempate: new List<string> { "vitorias" },
        KnockoutRules: new KnockoutRules(TemProrrogacao: true, TemPenaltis: true, GolForaDesempata: false, MinutosProrrogacao: 1),
        ClassificadosPorFase: 0);

    private static CompetitionConfig CriarConfigLibertadores(int numeroParticipantes, int tamanhoGrupo, int classificadosPorFase) => new(
        Nome: "Libertadores",
        Formato: FormatoCompeticao.GruposMaisMatamate,
        NumeroRodadas: 2 * (tamanhoGrupo - 1),
        NumeroParticipantes: numeroParticipantes,
        CriteriosDesempate: new List<string> { "vitorias", "saldoDeGols", "golsPro" },
        KnockoutRules: new KnockoutRules(TemProrrogacao: true, TemPenaltis: true, GolForaDesempata: false, MinutosProrrogacao: 1),
        ClassificadosPorFase: classificadosPorFase);

    private static TorneiosParticipantes MontarTorneios(IReadOnlyList<ClubeParticipante> clubesComElenco)
    {
        return new TorneiosParticipantes(
            CriarConfigBrasileirao(4), clubesComElenco.Take(4).ToList(),
            CriarConfigCopaDoBrasil(4), clubesComElenco.Skip(4).Take(4).ToList(),
            CriarConfigLibertadores(4, tamanhoGrupo: 4, classificadosPorFase: 2), clubesComElenco.Skip(8).Take(4).ToList());
    }

    private sealed class FilaDeComandosFake : IUserInputStub
    {
        private readonly Queue<int> _fila;
        private readonly int _valorPadrao;

        public FilaDeComandosFake(IEnumerable<int> comandos, int valorPadrao = 0)
        {
            _fila = new Queue<int>(comandos);
            _valorPadrao = valorPadrao;
        }

        public int EscolherIndice(int indiceMin, int indiceMax)
        {
            int valor = _fila.Count > 0 ? _fila.Dequeue() : _valorPadrao;
            Assert.InRange(valor, indiceMin, indiceMax - 1);
            return valor;
        }
    }

    // ──────────────────────────────
    // CA — tela renderizada a partir de um ResumoDeTemporada real (fixture)
    // contém todos os campos esperados.
    // ──────────────────────────────

    [Fact]
    public void Formatar_ComResumoDeTemporadaReal_ContemTodosOsCamposEsperados()
    {
        var (_, resumo, clubesParticipantes) = CriarTemporadaEncerrada(seed: 8001);

        var texto = ResumoDeTemporadaConsole.Formatar(resumo, clubesParticipantes);

        Assert.Contains("TEMPORADA ENCERRADA", texto);
        Assert.Contains("Campeoes", texto);
        Assert.Contains("Brasileirao:", texto);
        Assert.Contains("Copa do Brasil:", texto);
        Assert.Contains("Libertadores:", texto);
        Assert.Contains("Classificacao Final do Brasileirao", texto);
        Assert.Contains("Artilheiro:", texto);
        Assert.Contains("Assistente:", texto);
        Assert.Contains("Cartoes Amarelos", texto);
        Assert.Contains("Cartoes Vermelhos", texto);
        Assert.Contains("Recordes da Temporada", texto);
        Assert.Contains("Maior goleada", texto);
        Assert.Contains("Maior sequencia de vitorias", texto);
        Assert.Contains("Maior sequencia de invencibilidade", texto);
        Assert.Contains("Destaque da Temporada", texto);

        // Campeão do Brasileirão sempre aparece na classificação final também
        // (1º colocado, por construção do próprio ResumoDeTemporada.Compor).
        var nomeCampeao = clubesParticipantes[resumo.CampeaoBrasileirao].Clube.Nome;
        Assert.Contains(nomeCampeao, texto);
    }

    [Fact]
    public void Formatar_ClassificacaoFinal_ListaTodosOsClubesDoBrasileirao()
    {
        var (_, resumo, clubesParticipantes) = CriarTemporadaEncerrada(seed: 8002);

        var texto = ResumoDeTemporadaConsole.Formatar(resumo, clubesParticipantes);

        foreach (var linha in resumo.ClassificacaoFinalBrasileirao)
        {
            var nomeClube = clubesParticipantes[linha.ClubeId].Clube.Nome;
            Assert.Contains(nomeClube, texto);
        }
    }

    // ──────────────────────────────
    // CA — aceitar "nova temporada" aciona IniciarNovaTemporada e o laço
    // retoma normalmente sobre o novo estado (L19/BF9-13: mesma instância de
    // SeasonLoopOrquestrador).
    // ──────────────────────────────

    [Fact]
    public void Exibir_ComandoIniciarNovaTemporada_AcionaIniciarNovaTemporadaNaMesmaInstanciaDoOrquestrador()
    {
        var (appHost, resumo, clubesParticipantes) = CriarTemporadaEncerrada(seed: 8003);
        var orquestradorOriginal = appHost.SeasonLoopOrquestrador;

        var (clubesBase, jogadoresDoMundo) = CriarMundoParaNovaTemporada(12);
        var formacao = Formacao.Criar("4-4-2").Value;

        using var saida = new StringWriter();
        // Comando 1 = "Iniciar nova temporada".
        var userInput = new FilaDeComandosFake(new[] { 1 });

        var novaTemporada = ResumoDeTemporadaConsole.Exibir(
            resumo, clubesParticipantes, appHost, userInput, saida,
            seed: 9001, clubesBase, formacao, jogadoresDoMundo, MontarTorneios);

        Assert.NotNull(novaTemporada);
        Assert.Equal(SeasonState.Encerrada, novaTemporada!.Temporada.Estado);
        Assert.True(novaTemporada.Calendario.TemporadaCompleta);

        // L19/BF9-13: IniciarNovaTemporada foi chamado sobre a MESMA
        // instância de SeasonLoopOrquestrador (nunca uma nova criada à
        // parte) — e AppHost.EventBus/EstatisticaAggregator/InspectorDebug
        // (propriedades computadas) continuam refletindo o orquestrador
        // corrente, agora com o estado da nova temporada.
        Assert.Same(orquestradorOriginal, appHost.SeasonLoopOrquestrador);
        Assert.Same(novaTemporada.EventBus, appHost.EventBus);
        Assert.Same(novaTemporada.EstatisticaAggregator, appHost.EstatisticaAggregator);
        Assert.Same(novaTemporada.InspectorDebug, appHost.InspectorDebug);
    }

    [Fact]
    public void Exibir_ComandoIniciarNovaTemporada_LacoRetomaNormalmenteSobreONovoEstado()
    {
        var (appHost, resumo, clubesParticipantes) = CriarTemporadaEncerrada(seed: 8004);

        var (clubesBase, jogadoresDoMundo) = CriarMundoParaNovaTemporada(12);
        var formacao = Formacao.Criar("4-4-2").Value;

        using var saidaResumo = new StringWriter();
        var userInput = new FilaDeComandosFake(new[] { 1 });

        var novaTemporada = ResumoDeTemporadaConsole.Exibir(
            resumo, clubesParticipantes, appHost, userInput, saidaResumo,
            seed: 9002, clubesBase, formacao, jogadoresDoMundo, MontarTorneios);

        Assert.NotNull(novaTemporada);

        // O laço volta a funcionar normalmente sobre o novo estado — mesmo
        // padrão de teste incremental da Tarefa 10.1, agora cobrindo o
        // caminho de UI: um novo SeasonLoopConsole, usando o MESMO appHost,
        // consegue consultar o resumo já encerrado da nova temporada sem
        // reprocessar nada.
        var resumoDaNova = appHost.SeasonLoopOrquestrador.ObterResumoDeTemporada(novaTemporada!.Temporada);
        Assert.Equal(novaTemporada.Resumo.CampeaoBrasileirao, resumoDaNova.CampeaoBrasileirao);
    }

    [Fact]
    public void Exibir_ComandoSair_NaoAcionaIniciarNovaTemporadaERetornaNull()
    {
        var (appHost, resumo, clubesParticipantes) = CriarTemporadaEncerrada(seed: 8005);

        var (clubesBase, jogadoresDoMundo) = CriarMundoParaNovaTemporada(12);
        var formacao = Formacao.Criar("4-4-2").Value;

        using var saida = new StringWriter();
        // Comando 0 = "Sair".
        var userInput = new FilaDeComandosFake(new[] { 0 });

        var novaTemporada = ResumoDeTemporadaConsole.Exibir(
            resumo, clubesParticipantes, appHost, userInput, saida,
            seed: 9003, clubesBase, formacao, jogadoresDoMundo, MontarTorneios);

        Assert.Null(novaTemporada);
        Assert.Contains("TEMPORADA ENCERRADA", saida.ToString());
    }
}
