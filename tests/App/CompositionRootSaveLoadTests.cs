using System.Reflection;
using FutSimulator.App;
using FutSimulator.CompetitionSystem;
using FutSimulator.Core;
using FutSimulator.DataLoader;
using FutSimulator.Draft;
using FutSimulator.MatchEngine;
using FutSimulator.Persistence;
using FutSimulator.Presentation.Text;
using FutSimulator.Season;
using FutSimulator.Stats;
using FutSimulator.World;
using Xunit;

namespace FutSimulator.Tests.App;

/// <summary>
/// Tarefa 10.2 — fiação real de save/load em <see cref="CompositionRoot"/>
/// (RF-23/24/25, NFR-08/09), maior débito arquitetural do projeto (herdado
/// da Tarefa 8.12/L17): <see cref="CompositionRoot.Salvar"/> e
/// <see cref="CompositionRoot.CarregarERetomar"/> deixam
/// <see cref="Persistence.SeasonSaveService"/>/<see cref="Persistence.SeasonLoadService"/>
/// (tecnicamente prontos desde a Sprint 8, mas nunca chamados em produção) de
/// fato utilizáveis por um consumidor real, com a cadeia de DI comprovadamente
/// compartilhada ponta a ponta (L19, corolário de BF9-13).
/// </summary>
public class CompositionRootSaveLoadTests
{
    private static readonly string FixturesDir =
        Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "Fixtures");

    private static WorldDataPaths ValidPaths => new(
        Path.Combine(FixturesDir, "clubes.json"),
        Path.Combine(FixturesDir, "jogadores.json"),
        Path.Combine(FixturesDir, "estadios.json"),
        Path.Combine(FixturesDir, "competition_configs.json"));

    // ──────────────────────────────
    // Fixture — mesmo padrão de SeasonLoopSavePointTests/SeasonCalendarioPersistenceTests
    // (Sprint 8), mas com o Nome de cada CompetitionConfig batendo EXATAMENTE
    // com o de tests/Fixtures/competition_configs.json ("Brasileirao", "Copa
    // do Brasil", "Libertadores") — CompositionRoot.CarregarERetomar
    // identifica cada competição pelo FormatoCompeticao (RN-20, nunca nome
    // hardcoded) usando o WorldData real carregado do disco, então o Nome
    // usado para gerar o calendário precisa ser o mesmo Nome exposto por
    // aquele WorldData para SeasonCalendario.ReconstruirDeSnapshot casar as
    // Fases corretamente.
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

    /// <summary>
    /// 4 clubes por torneio (12 no total) — mesmos Ids reutilizados entre
    /// execuções (L14). As três <see cref="CompetitionConfig"/> partem das
    /// configs REAIS do <paramref name="worldData"/> carregado do disco (via
    /// <c>with</c>, apenas reduzindo <c>NumeroParticipantes</c>/<c>NumeroRodadas</c>
    /// para a fixture pequena) — nunca configs "inventadas" à parte — porque
    /// <see cref="CompositionRoot.CarregarERetomar"/> identifica cada
    /// competição pelo mesmo <see cref="WorldData"/> real (RN-20), e um
    /// <see cref="World.KnockoutRules"/>/critério de desempate diferente
    /// entre a config usada para gerar o calendário e a config usada após o
    /// load produziria uma retomada estruturalmente diferente da execução
    /// original — nunca o cenário real de produção (onde ambas vêm sempre do
    /// mesmo <see cref="WorldDataPaths"/>).
    /// </summary>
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

    private sealed record ResultadoTemporada(
        ClubeParticipanteId CampeaoBrasileirao,
        ClubeParticipanteId CampeaoCopaDoBrasil,
        ClubeParticipanteId CampeaoLibertadores,
        IReadOnlyDictionary<ClubeParticipanteId, (int Pontos, int Vitorias, int Empates, int Derrotas, int GolsPro, int GolsContra)> Classificacao);

    private static ResultadoTemporada ExtrairResultado(SeasonCalendario calendario, CompetitionConfig configBrasileirao)
    {
        var campeaoBrasileirao = SeasonLoopOrquestrador.ObterCampeaoBrasileirao(calendario, configBrasileirao);

        var classificacao = calendario.ClassificacaoBrasileirao.Classificacoes.ToDictionary(
            kv => kv.Key,
            kv => (kv.Value.Pontos, kv.Value.Vitorias, kv.Value.Empates, kv.Value.Derrotas, kv.Value.GolsPro, kv.Value.GolsContra));

        return new ResultadoTemporada(
            campeaoBrasileirao,
            calendario.CampeaoCopaDoBrasil!.Value,
            calendario.CampeaoLibertadores!.Value,
            classificacao);
    }

    private static void AssertResultadosEstruturalmenteIguais(ResultadoTemporada a, ResultadoTemporada b)
    {
        Assert.Equal(a.CampeaoBrasileirao, b.CampeaoBrasileirao);
        Assert.Equal(a.CampeaoCopaDoBrasil, b.CampeaoCopaDoBrasil);
        Assert.Equal(a.CampeaoLibertadores, b.CampeaoLibertadores);

        Assert.Equal(a.Classificacao.Count, b.Classificacao.Count);
        foreach (var (clubeId, classificacaoA) in a.Classificacao)
        {
            Assert.True(b.Classificacao.TryGetValue(clubeId, out var classificacaoB));
            Assert.Equal(classificacaoA, classificacaoB);
        }
    }

    // ──────────────────────────────
    // CA principal — equivalência estrutural entre execução sem interrupção
    // e execução com save→CarregarERetomar→continuação (mesmo padrão de
    // SaveLoadContinuacaoTests, Sprint 8/9 — reaproveitado, não duplicado).
    // ──────────────────────────────

    [Fact]
    public void SalvarECarregarERetomar_ContinuacaoAteTemporadaCompleta_ProduzMesmoResultadoQueExecucaoSemInterrupcao()
    {
        const int seed = 4242;

        // Execução A — sem interrupção, ponta a ponta via ExecutarTemporadaCompleta.
        var appHostA = CompositionRoot.Build(ValidPaths, seed);

        // Mesmos ClubeParticipante (mesmos Guids) reutilizados pelas duas
        // execuções (L14/L19-adjacente) — ClubeParticipanteId é sorteado por
        // instância, então duas fixtures independentes produziriam clubes
        // (e, portanto, campeões/classificação) não diretamente comparáveis.
        var (torneiosA, clubesA) = CriarFixtureTresTorneios(appHostA.WorldData);
        var torneiosB = torneiosA;
        var clubesB = new Dictionary<ClubeParticipanteId, ClubeParticipante>(clubesA);
        var temporadaA = new Temporada(seed);
        Assert.True(temporadaA.AvancarParaEmAndamento().IsSuccess);

        var calendarioA = appHostA.SeasonLoopOrquestrador.GerarCalendario(temporadaA, torneiosA, appHostA.SeasonRandomEngine);
        appHostA.SeasonLoopOrquestrador.ExecutarTemporadaCompleta(
            temporadaA, calendarioA, torneiosA, clubesA, appHostA.SeasonRandomEngine,
            appHostA.EventBus, appHostA.EstatisticaAggregator, appHostA.InspectorDebug);

        Assert.True(calendarioA.TemporadaCompleta);
        var resultadoA = ExtrairResultado(calendarioA, torneiosA.ConfigBrasileirao);

        // Execução B — interrompida: alguns passos, save, CarregarERetomar,
        // continuação via ExecutarProximoPasso até TemporadaCompleta.
        var appHostB = CompositionRoot.Build(ValidPaths, seed);
        var temporadaB = new Temporada(seed);
        Assert.True(temporadaB.AvancarParaEmAndamento().IsSuccess);

        var calendarioB = appHostB.SeasonLoopOrquestrador.GerarCalendario(temporadaB, torneiosB, appHostB.SeasonRandomEngine);

        for (int i = 0; i < 3 && !calendarioB.TemporadaCompleta; i++)
        {
            appHostB.SeasonLoopOrquestrador.ExecutarProximoPasso(
                temporadaB, calendarioB, torneiosB, clubesB, appHostB.SeasonRandomEngine,
                appHostB.EventBus, appHostB.EstatisticaAggregator, appHostB.InspectorDebug);
        }

        Assert.False(calendarioB.TemporadaCompleta);
        Assert.True(appHostB.SeasonLoopOrquestrador.PodeSalvar);

        var caminho = Path.Combine(Path.GetTempPath(), $"fut_save_composicaoroot_{Guid.NewGuid():N}.json");
        try
        {
            CompositionRoot.Salvar(appHostB, temporadaB, calendarioB, clubesB, caminho);
            Assert.True(File.Exists(caminho));

            var temporadaCarregada = CompositionRoot.CarregarERetomar(ValidPaths, caminho);

            Assert.Equal(SeasonState.EmAndamento, temporadaCarregada.Temporada.Estado);
            Assert.False(temporadaCarregada.Calendario.TemporadaCompleta);

            while (!temporadaCarregada.Calendario.TemporadaCompleta)
            {
                temporadaCarregada.AppHost.SeasonLoopOrquestrador.ExecutarProximoPasso(
                    temporadaCarregada.Temporada,
                    temporadaCarregada.Calendario,
                    temporadaCarregada.Torneios,
                    temporadaCarregada.ClubesParticipantes,
                    temporadaCarregada.AppHost.SeasonRandomEngine,
                    temporadaCarregada.AppHost.EventBus,
                    temporadaCarregada.AppHost.EstatisticaAggregator,
                    temporadaCarregada.AppHost.InspectorDebug);
            }

            Assert.Equal(SeasonState.Encerrada, temporadaCarregada.Temporada.Estado);

            var resultadoB = ExtrairResultado(temporadaCarregada.Calendario, temporadaCarregada.Torneios.ConfigBrasileirao);
            AssertResultadosEstruturalmenteIguais(resultadoA, resultadoB);
        }
        finally
        {
            if (File.Exists(caminho))
            {
                File.Delete(caminho);
            }
        }
    }

    // ──────────────────────────────
    // NFR-08 — CompositionRoot.Salvar propaga PodeSalvar do
    // SeasonLoopOrquestrador (mesma restrição já garantida por
    // SeasonSaveService.Salvar/SeasonLoopSavePointTests, Tarefa 8.12 —
    // reaproveitada, não duplicada).
    // ──────────────────────────────

    [Fact]
    public void Salvar_QuandoPodeSalvarEhFalso_LancaInvalidOperationException()
    {
        const int seed = 321;
        var appHost = CompositionRoot.Build(ValidPaths, seed);
        var (torneios, clubesParticipantes) = CriarFixtureTresTorneios(appHost.WorldData);
        var temporada = new Temporada(seed);
        Assert.True(temporada.AvancarParaEmAndamento().IsSuccess);

        var calendario = appHost.SeasonLoopOrquestrador.GerarCalendario(temporada, torneios, appHost.SeasonRandomEngine);

        // Força PodeSalvar=false via reflexão sobre o setter privado — a
        // concorrência real (rodada em execução) já está coberta por
        // SeasonLoopSavePointTests (Tarefa 8.12); aqui o alvo é confirmar que
        // CompositionRoot.Salvar propaga fielmente o valor corrente de
        // PodeSalvar para SeasonSaveService.Salvar (NFR-08).
        var setter = typeof(SeasonLoopOrquestrador)
            .GetProperty(nameof(SeasonLoopOrquestrador.PodeSalvar))!
            .GetSetMethod(nonPublic: true)!;
        setter.Invoke(appHost.SeasonLoopOrquestrador, new object[] { false });

        var caminho = Path.Combine(Path.GetTempPath(), $"fut_save_recusado_{Guid.NewGuid():N}.json");

        var ex = Assert.Throws<InvalidOperationException>(
            () => CompositionRoot.Salvar(appHost, temporada, calendario, clubesParticipantes, caminho));

        Assert.Contains("rodada", ex.Message, StringComparison.OrdinalIgnoreCase);
        Assert.False(File.Exists(caminho));
    }

    // ──────────────────────────────
    // RF-24 — schemaVersion incompatível propaga a mesma exceção explícita
    // já garantida por SeasonLoadService.Carregar.
    // ──────────────────────────────

    [Fact]
    public void CarregarERetomar_ComSchemaVersionIncompativel_LancaInvalidOperationException()
    {
        const int seed = 111;
        var appHost = CompositionRoot.Build(ValidPaths, seed);
        var (torneios, clubesParticipantes) = CriarFixtureTresTorneios(appHost.WorldData);
        var temporada = new Temporada(seed);
        Assert.True(temporada.AvancarParaEmAndamento().IsSuccess);

        var calendario = appHost.SeasonLoopOrquestrador.GerarCalendario(temporada, torneios, appHost.SeasonRandomEngine);

        var caminho = Path.Combine(Path.GetTempPath(), $"fut_save_schema_incompativel_{Guid.NewGuid():N}.json");
        try
        {
            CompositionRoot.Salvar(appHost, temporada, calendario, clubesParticipantes, caminho);

            var json = File.ReadAllText(caminho);
            var jsonComVersaoIncompativel = json.Replace(
                $"\"SchemaVersion\": {SchemaVersion.Atual}", "\"SchemaVersion\": 999999");
            Assert.NotEqual(json, jsonComVersaoIncompativel);
            File.WriteAllText(caminho, jsonComVersaoIncompativel);

            var ex = Assert.Throws<InvalidOperationException>(
                () => CompositionRoot.CarregarERetomar(ValidPaths, caminho));

            Assert.Contains("schemaVersion", ex.Message, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            if (File.Exists(caminho))
            {
                File.Delete(caminho);
            }
        }
    }

    // ──────────────────────────────
    // L19 (corolário de BF9-13) — o trio IEventBus/EstatisticaAggregator/
    // DebugInspector observado através de AppHost após CarregarERetomar é
    // EXATAMENTE o mesmo exposto por SeasonLoopOrquestrador (por referência
    // de objeto, nunca por igualdade de conteúdo) — nunca um par paralelo
    // desconectado montado à parte durante o load.
    // ──────────────────────────────

    [Fact]
    public void CarregarERetomar_EventBusEstatisticaAggregatorEInspectorDebug_SaoAsMesmasInstanciasExpostasPeloOrquestrador()
    {
        const int seed = 654;
        var appHost = CompositionRoot.Build(ValidPaths, seed);
        var (torneios, clubesParticipantes) = CriarFixtureTresTorneios(appHost.WorldData);
        var temporada = new Temporada(seed);
        Assert.True(temporada.AvancarParaEmAndamento().IsSuccess);

        var calendario = appHost.SeasonLoopOrquestrador.GerarCalendario(temporada, torneios, appHost.SeasonRandomEngine);
        appHost.SeasonLoopOrquestrador.ExecutarProximoPasso(
            temporada, calendario, torneios, clubesParticipantes, appHost.SeasonRandomEngine,
            appHost.EventBus, appHost.EstatisticaAggregator, appHost.InspectorDebug);

        var caminho = Path.Combine(Path.GetTempPath(), $"fut_save_l19_{Guid.NewGuid():N}.json");
        try
        {
            CompositionRoot.Salvar(appHost, temporada, calendario, clubesParticipantes, caminho);

            var temporadaCarregada = CompositionRoot.CarregarERetomar(ValidPaths, caminho);
            var appHostCarregado = temporadaCarregada.AppHost;

            // Por referência de objeto — nunca apenas por igualdade de conteúdo (L19).
            Assert.Same(appHostCarregado.EventBus, appHostCarregado.SeasonLoopOrquestrador.EventBus);
            Assert.Same(appHostCarregado.EstatisticaAggregator, appHostCarregado.SeasonLoopOrquestrador.EstatisticaAggregator);
            Assert.Same(appHostCarregado.InspectorDebug, appHostCarregado.SeasonLoopOrquestrador.InspectorDebug);

            // O log reconstruído do save já está presente no EstatisticaAggregator
            // "corrente" (nunca um acumulador vazio desconectado da execução real).
            Assert.NotEmpty(appHostCarregado.EstatisticaAggregator.EventosAcumulados);

            // Publicar um evento novo diretamente no EventBus exposto por AppHost
            // deve refletir no EstatisticaAggregator também exposto por AppHost —
            // prova de que ambos são o MESMO par conectado, não instâncias
            // paralelas que por acaso começaram com o mesmo conteúdo.
            int totalAntes = appHostCarregado.EstatisticaAggregator.EventosAcumulados.Count;
            appHostCarregado.EventBus.Publish(new EventoDePartida(
                timestampTick: 0,
                tipo: TipoEvento.ApitoInicial,
                autorId: null,
                alvoId: null,
                clubeId: null,
                posX: 50,
                posY: 34,
                descricao: "Evento de verificação L19",
                metadata: null,
                matchId: 999_999));

            Assert.Equal(totalAntes + 1, appHostCarregado.EstatisticaAggregator.EventosAcumulados.Count);
        }
        finally
        {
            if (File.Exists(caminho))
            {
                File.Delete(caminho);
            }
        }
    }

    // ──────────────────────────────
    // Tarefa 10.4 — cadeia de DI compartilhada (L19) ponta a ponta pelo
    // CAMINHO REAL de execução: CompositionRoot.Build → SeasonLoopConsole
    // (Presentation.Text, com stub de input) → ExecutarProximoPasso algumas
    // vezes → save → CompositionRoot.CarregarERetomar → SeasonLoopConsole de
    // novo até o fim. Diferente de CarregarERetomar_EventBus... acima (que já
    // exercitava L19 chamando ExecutarProximoPasso diretamente, sem passar
    // por nenhum consumidor de apresentação), este teste confirma que
    // Presentation.Text — o consumidor real introduzido pela Tarefa 10.3 —
    // observa exatamente as mesmas instâncias em cada etapa, nunca um par
    // paralelo desconectado criado pelo próprio laço de menu.
    // ──────────────────────────────

    /// <summary>
    /// Fila de comandos de usuário fake — mesmo contrato/comportamento de
    /// <c>SeasonLoopConsoleTests.FilaDeComandosFake</c> (Tarefa 10.3):
    /// devolve os valores enfileirados, em ordem, e repete o valor padrão
    /// ("Continuar" = 0) quando a fila se esgota. Reimplementada aqui (em vez
    /// de reaproveitada por referência) porque a classe original é privada ao
    /// arquivo de teste de <c>Presentation.Text</c> — nenhuma lógica nova,
    /// apenas a mesma fixture replicada no arquivo que precisa dela.
    /// </summary>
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

    [Fact]
    public void CadeiaDeDIPontaAPonta_ComPresentationText_ObservaAsMesmasInstanciasAntesEDepoisDoLoad()
    {
        const int seed = 8080;
        var appHost = CompositionRoot.Build(ValidPaths, seed);
        var (torneios, clubesParticipantes) = CriarFixtureTresTorneios(appHost.WorldData);
        var temporada = new Temporada(seed);
        Assert.True(temporada.AvancarParaEmAndamento().IsSuccess);
        var calendario = appHost.SeasonLoopOrquestrador.GerarCalendario(temporada, torneios, appHost.SeasonRandomEngine);

        // Instâncias "correntes" já expostas por AppHost/SeasonLoopOrquestrador
        // ANTES de qualquer chamada de Presentation.Text (linha de base para
        // as comparações por referência abaixo).
        var eventBusAntes = appHost.EventBus;
        var estatisticaAntes = appHost.EstatisticaAggregator;
        var inspectorAntes = appHost.InspectorDebug;
        Assert.Same(eventBusAntes, appHost.SeasonLoopOrquestrador.EventBus);
        Assert.Same(estatisticaAntes, appHost.SeasonLoopOrquestrador.EstatisticaAggregator);
        Assert.Same(inspectorAntes, appHost.SeasonLoopOrquestrador.InspectorDebug);

        var caminho = Path.Combine(Path.GetTempPath(), $"fut_save_l19_ponta_a_ponta_{Guid.NewGuid():N}.json");
        try
        {
            // Caminho real: CompositionRoot.Build (já feito acima) →
            // SeasonLoopConsole com stub de input → ExecutarProximoPasso
            // algumas vezes (aqui, até o primeiro passo que progride) → save
            // (comando 2 = SalvarESair no primeiro menu exibido).
            using var saidaInicial = new StringWriter();
            var consoleInicial = new SeasonLoopConsole(saidaInicial, new FilaDeComandosFake(new[] { 2 }), caminho);
            var resultadoInicial = consoleInicial.Executar(appHost, temporada, calendario, torneios, clubesParticipantes);

            Assert.Equal(ResultadoExecucaoLoop.SalvarESair, resultadoInicial);
            Assert.True(File.Exists(caminho));

            // Presentation.Text (SeasonLoopConsole) usou EXATAMENTE as
            // instâncias já expostas por AppHost/SeasonLoopOrquestrador antes
            // do primeiro passo — nenhum par paralelo criado internamente
            // pelo laço de menu (L19/BF9-13, agora aplicado ao consumidor real
            // introduzido pela Tarefa 10.3).
            Assert.Same(eventBusAntes, appHost.EventBus);
            Assert.Same(estatisticaAntes, appHost.EstatisticaAggregator);
            Assert.Same(inspectorAntes, appHost.InspectorDebug);
            Assert.NotEmpty(appHost.EstatisticaAggregator.EventosAcumulados);

            // Ciclo de load: CompositionRoot.CarregarERetomar reconstrói um
            // AppHost inteiramente novo — confirma que o trio fresco pós-load
            // também é coerentemente compartilhado entre AppHost e
            // SeasonLoopOrquestrador (nunca o mesmo par da execução anterior
            // ao save, ver ADR-006/L19 — CriarConjuntoFresco sempre monta um
            // trio novo).
            var temporadaCarregada = CompositionRoot.CarregarERetomar(ValidPaths, caminho);
            var appHostCarregado = temporadaCarregada.AppHost;

            Assert.Same(appHostCarregado.EventBus, appHostCarregado.SeasonLoopOrquestrador.EventBus);
            Assert.Same(appHostCarregado.EstatisticaAggregator, appHostCarregado.SeasonLoopOrquestrador.EstatisticaAggregator);
            Assert.Same(appHostCarregado.InspectorDebug, appHostCarregado.SeasonLoopOrquestrador.InspectorDebug);
            Assert.NotSame(eventBusAntes, appHostCarregado.EventBus);

            var eventBusPosLoad = appHostCarregado.EventBus;
            var estatisticaPosLoad = appHostCarregado.EstatisticaAggregator;
            var inspectorPosLoad = appHostCarregado.InspectorDebug;

            // Presentation.Text retoma a execução sobre o AppHost recarregado
            // (mais alguns ExecutarProximoPasso, via o mesmo SeasonLoopConsole)
            // até o fim da temporada, sempre "continuar" (fila vazia).
            using var saidaContinuacao = new StringWriter();
            var consoleContinuacao = new SeasonLoopConsole(saidaContinuacao, new FilaDeComandosFake(Array.Empty<int>()), "ignorado.json");
            var resultadoFinal = consoleContinuacao.Executar(
                appHostCarregado,
                temporadaCarregada.Temporada,
                temporadaCarregada.Calendario,
                temporadaCarregada.Torneios,
                temporadaCarregada.ClubesParticipantes);

            Assert.Equal(ResultadoExecucaoLoop.TemporadaCompleta, resultadoFinal);

            // Do início ao fim da continuação pós-load, Presentation.Text
            // observou exatamente as MESMAS instâncias — nunca um par
            // paralelo desconectado criado por SeasonLoopConsole/
            // ExecutarProximoPasso ao longo de múltiplos passos.
            Assert.Same(eventBusPosLoad, appHostCarregado.EventBus);
            Assert.Same(estatisticaPosLoad, appHostCarregado.EstatisticaAggregator);
            Assert.Same(inspectorPosLoad, appHostCarregado.InspectorDebug);
        }
        finally
        {
            if (File.Exists(caminho))
            {
                File.Delete(caminho);
            }
        }
    }
}
