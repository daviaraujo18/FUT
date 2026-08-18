using FutSimulator.App;
using FutSimulator.CompetitionSystem;
using FutSimulator.Core;
using FutSimulator.Draft;
using FutSimulator.MatchEngine;
using FutSimulator.Season;
using FutSimulator.Stats;
using FutSimulator.World;
using Xunit;

namespace FutSimulator.Tests.App;

/// <summary>
/// Tarefa 8.2 — valida que <see cref="SeasonLoopOrquestrador"/> invoca o
/// Draft (Sprint 2) como primeira etapa do loop de temporada sem
/// reimplementar nenhuma lógica de sorteio/escolha, e que RN-10 é reforçada
/// no nível de orquestração: o loop recusa avançar para a etapa seguinte
/// (Team Setup/Calendário, Tarefa 8.3+) enquanto o Draft não tiver sido
/// concluído.
/// </summary>
public class SeasonLoopOrquestradorTests
{
    // ──────────────────────────────
    // Helpers (mesmo padrão de tests/Draft/DraftOrchestratorTests.cs)
    // ──────────────────────────────

    private static Clube CriarClube(string id, string nome = "Clube")
    {
        return new Clube(
            ClubeId.From(id),
            nome,
            "Brasil",
            "XXX",
            "#FFF",
            EstadioId.From($"estadio_{id}"),
            new List<string> { "Brasileirao" }
        );
    }

    private static Jogador CriarJogador(string id, string nome, Posicao posicao, ClubeId clubeOrigem)
    {
        return new Jogador(
            JogadorId.From(id),
            nome,
            25,
            "Brasil",
            posicao,
            new List<Posicao>(),
            new AtributosTecnicos(70, 65, 60, 55, 50, 75),
            new AtributosFisicos(70, 65, 60, 55),
            new AtributosMentais(70, 65, 60, 55),
            clubeOrigem
        );
    }

    private static ClubeParticipante CriarParticipante(Clube clube, string formacao = "4-4-2")
    {
        return new ClubeParticipante(clube, Formacao.Criar(formacao).Value);
    }

    private static (IReadOnlyList<ClubeParticipante> participantes, DraftPool pool) CriarCenarioDraft(
        int numeroDeClubes, string formacao = "4-4-2")
    {
        var clubes = new List<Clube>();
        var participantes = new List<ClubeParticipante>();
        var todosJogadores = new List<Jogador>();

        for (int i = 0; i < numeroDeClubes; i++)
        {
            var clube = CriarClube($"c{i:D3}", $"Clube {i}");
            clubes.Add(clube);
            participantes.Add(CriarParticipante(clube, formacao));
        }

        int jogadorIdx = 0;
        foreach (Posicao pos in Enum.GetValues<Posicao>())
        {
            for (int i = 0; i < 80; i++)
            {
                var clubeOrigem = clubes[i % clubes.Count].Id;
                todosJogadores.Add(CriarJogador(
                    $"j{jogadorIdx:D5}", $"Jogador {jogadorIdx}", pos, clubeOrigem));
                jogadorIdx++;
            }
        }

        var pool = DraftPool.Criar(participantes, todosJogadores);
        return (participantes, pool);
    }

    private static MatchSetupService CriarMatchSetupService() =>
        new(
            new PreMatchValidator(new EscalacaoValidator()),
            new IAEscalacaoGenerator(),
            new IATeamIdentityGenerator());

    private static SeasonLoopOrquestrador CriarLoop()
    {
        var matchEngine = new MatchEngineService();
        var matchSetupService = CriarMatchSetupService();
        var rodadaOrquestrador = new RodadaOrquestrador(matchEngine, matchSetupService);

        return new(
            new DraftOrchestrator(new DraftSorter(), new DraftChoiceHandler()),
            new EscalacaoValidator(),
            new IAEscalacaoGenerator(),
            new IATeamIdentityGenerator(),
            new CompetitionOrquestrador(rodadaOrquestrador),
            new MataMataOrquestrador(matchEngine),
            matchSetupService);
    }

    // ──────────────────────────────
    // Testes
    // ──────────────────────────────

    [Fact]
    public void GarantirProntoParaProximaEtapa_SemDraftConcluido_LancaExcecaoExplicita()
    {
        var temporada = new Temporada(12345);
        var loop = CriarLoop();

        var ex = Assert.Throws<InvalidOperationException>(
            () => loop.GarantirProntoParaProximaEtapa(temporada));

        Assert.Contains("Draft", ex.Message);
        Assert.Equal(SeasonState.DraftPendente, temporada.Estado);
    }

    [Fact]
    public void ExecutarDraft_ComClubesValidos_ConcluiDraftEAvancaTemporadaParaEmAndamento()
    {
        var (participantes, pool) = CriarCenarioDraft(5);
        var temporada = new Temporada(12345);
        var engine = new RandomEngine(12345);
        var loop = CriarLoop();

        var result = loop.ExecutarDraft(participantes, temporada, pool, engine);

        Assert.True(result.IsSuccess);
        Assert.Equal(SeasonState.EmAndamento, temporada.Estado);
        Assert.All(result.Value.Clubes, c => Assert.Equal(20, c.Elenco.Count));
    }

    [Fact]
    public void LoopCompleto_ComDraftConcluido_AvancaNormalmenteParaEtapaSeguinte()
    {
        var (participantes, pool) = CriarCenarioDraft(5);
        var temporada = new Temporada(12345);
        var engine = new RandomEngine(12345);
        var loop = CriarLoop();

        var draftResult = loop.ExecutarDraft(participantes, temporada, pool, engine);
        Assert.True(draftResult.IsSuccess);

        // Não deve lançar — Draft concluído, RN-10 satisfeita.
        var exception = Record.Exception(() => loop.GarantirProntoParaProximaEtapa(temporada));
        Assert.Null(exception);
    }

    [Fact]
    public void GarantirProntoParaProximaEtapa_ComTemporadaNula_LancaArgumentNullException()
    {
        var loop = CriarLoop();

        Assert.Throws<ArgumentNullException>(() => loop.GarantirProntoParaProximaEtapa(null!));
    }

    private static (CompetitionOrquestrador competitionOrquestrador, MataMataOrquestrador mataMataOrquestrador, IMatchSetupService matchSetupService)
        CriarDependenciasDeCompeticao()
    {
        var matchEngine = new MatchEngineService();
        var matchSetupService = CriarMatchSetupService();
        var rodadaOrquestrador = new RodadaOrquestrador(matchEngine, matchSetupService);
        return (new CompetitionOrquestrador(rodadaOrquestrador), new MataMataOrquestrador(matchEngine), matchSetupService);
    }

    [Fact]
    public void Construtor_ComDraftOrchestratorNulo_LancaArgumentNullException()
    {
        var (competitionOrquestrador, mataMataOrquestrador, matchSetupService) = CriarDependenciasDeCompeticao();

        Assert.Throws<ArgumentNullException>(() => new SeasonLoopOrquestrador(
            null!, new EscalacaoValidator(), new IAEscalacaoGenerator(), new IATeamIdentityGenerator(),
            competitionOrquestrador, mataMataOrquestrador, matchSetupService));
    }

    [Fact]
    public void Construtor_ComEscalacaoValidatorNulo_LancaArgumentNullException()
    {
        var (competitionOrquestrador, mataMataOrquestrador, matchSetupService) = CriarDependenciasDeCompeticao();

        Assert.Throws<ArgumentNullException>(() => new SeasonLoopOrquestrador(
            new DraftOrchestrator(new DraftSorter(), new DraftChoiceHandler()),
            null!,
            new IAEscalacaoGenerator(),
            new IATeamIdentityGenerator(),
            competitionOrquestrador,
            mataMataOrquestrador,
            matchSetupService));
    }

    [Fact]
    public void Construtor_ComIAEscalacaoGeneratorNulo_LancaArgumentNullException()
    {
        var (competitionOrquestrador, mataMataOrquestrador, matchSetupService) = CriarDependenciasDeCompeticao();

        Assert.Throws<ArgumentNullException>(() => new SeasonLoopOrquestrador(
            new DraftOrchestrator(new DraftSorter(), new DraftChoiceHandler()),
            new EscalacaoValidator(),
            null!,
            new IATeamIdentityGenerator(),
            competitionOrquestrador,
            mataMataOrquestrador,
            matchSetupService));
    }

    [Fact]
    public void Construtor_ComIATeamIdentityGeneratorNulo_LancaArgumentNullException()
    {
        var (competitionOrquestrador, mataMataOrquestrador, matchSetupService) = CriarDependenciasDeCompeticao();

        Assert.Throws<ArgumentNullException>(() => new SeasonLoopOrquestrador(
            new DraftOrchestrator(new DraftSorter(), new DraftChoiceHandler()),
            new EscalacaoValidator(),
            new IAEscalacaoGenerator(),
            null!,
            competitionOrquestrador,
            mataMataOrquestrador,
            matchSetupService));
    }

    [Fact]
    public void Construtor_ComCompetitionOrquestradorNulo_LancaArgumentNullException()
    {
        var (_, mataMataOrquestrador, matchSetupService) = CriarDependenciasDeCompeticao();

        Assert.Throws<ArgumentNullException>(() => new SeasonLoopOrquestrador(
            new DraftOrchestrator(new DraftSorter(), new DraftChoiceHandler()),
            new EscalacaoValidator(),
            new IAEscalacaoGenerator(),
            new IATeamIdentityGenerator(),
            null!,
            mataMataOrquestrador,
            matchSetupService));
    }

    [Fact]
    public void Construtor_ComMataMataOrquestradorNulo_LancaArgumentNullException()
    {
        var (competitionOrquestrador, _, matchSetupService) = CriarDependenciasDeCompeticao();

        Assert.Throws<ArgumentNullException>(() => new SeasonLoopOrquestrador(
            new DraftOrchestrator(new DraftSorter(), new DraftChoiceHandler()),
            new EscalacaoValidator(),
            new IAEscalacaoGenerator(),
            new IATeamIdentityGenerator(),
            competitionOrquestrador,
            null!,
            matchSetupService));
    }

    [Fact]
    public void Construtor_ComMatchSetupServiceNulo_LancaArgumentNullException()
    {
        var (competitionOrquestrador, mataMataOrquestrador, _) = CriarDependenciasDeCompeticao();

        Assert.Throws<ArgumentNullException>(() => new SeasonLoopOrquestrador(
            new DraftOrchestrator(new DraftSorter(), new DraftChoiceHandler()),
            new EscalacaoValidator(),
            new IAEscalacaoGenerator(),
            new IATeamIdentityGenerator(),
            competitionOrquestrador,
            mataMataOrquestrador,
            null!));
    }

    // ──────────────────────────────
    // Tarefa 8.3 — Team Setup
    // ──────────────────────────────

    [Fact]
    public void ExecutarTeamSetup_ComTemporadaNula_LancaArgumentNullException()
    {
        var loop = CriarLoop();

        Assert.Throws<ArgumentNullException>(
            () => loop.ExecutarTeamSetup(Array.Empty<ClubeParticipante>(), null!));
    }

    [Fact]
    public void ExecutarTeamSetup_ComClubesNulos_LancaArgumentNullException()
    {
        var loop = CriarLoop();
        var temporada = new Temporada(12345);

        Assert.Throws<ArgumentNullException>(
            () => loop.ExecutarTeamSetup(null!, temporada));
    }

    [Fact]
    public void ExecutarTeamSetup_SemDraftConcluido_LancaExcecaoExplicita()
    {
        var (participantes, _) = CriarCenarioDraft(3);
        var temporada = new Temporada(12345);
        var loop = CriarLoop();

        var ex = Assert.Throws<InvalidOperationException>(
            () => loop.ExecutarTeamSetup(participantes, temporada));

        Assert.Contains("Draft", ex.Message);
    }

    [Fact]
    public void ExecutarTeamSetup_TodosClubesViaIA_PreencheEValidaTodosSemLancarExcecao()
    {
        var (participantes, pool) = CriarCenarioDraft(3);
        var temporada = new Temporada(12345);
        var engine = new RandomEngine(12345);
        var loop = CriarLoop();

        var draftResult = loop.ExecutarDraft(participantes, temporada, pool, engine);
        Assert.True(draftResult.IsSuccess);

        var clubes = draftResult.Value.Clubes;

        var exception = Record.Exception(() => loop.ExecutarTeamSetup(clubes, temporada));

        Assert.Null(exception);
        Assert.All(clubes, c =>
        {
            Assert.True(c.TeamIdentity.HasValue);
            Assert.True(c.Escalacao.HasValue);
        });
    }

    [Fact]
    public void ExecutarTeamSetup_ClubeDoUsuarioSemTeamIdentity_LancaExcecaoExplicitaComNomeDoClube()
    {
        var (participantes, pool) = CriarCenarioDraft(3);
        var temporada = new Temporada(12345);
        var engine = new RandomEngine(12345);
        var loop = CriarLoop();

        var draftResult = loop.ExecutarDraft(participantes, temporada, pool, engine);
        Assert.True(draftResult.IsSuccess);

        var clubes = draftResult.Value.Clubes;
        var clubeDoUsuario = clubes[0];

        // Clube do usuário nunca recebe preenchimento automático via IA — permanece
        // sem TeamIdentity/Escalação até o usuário defini-las explicitamente.
        var ex = Assert.Throws<InvalidOperationException>(
            () => loop.ExecutarTeamSetup(clubes, temporada, clubeDoUsuario.Id));

        Assert.Contains(clubeDoUsuario.Clube.Nome, ex.Message);
        Assert.Contains("RN-27", ex.Message);
    }

    [Fact]
    public void ExecutarTeamSetup_ClubeDoUsuarioComEscalacaoETeamIdentityValidas_AvancaSemLancarExcecao()
    {
        var (participantes, pool) = CriarCenarioDraft(3);
        var temporada = new Temporada(12345);
        var engine = new RandomEngine(12345);
        var loop = CriarLoop();

        var draftResult = loop.ExecutarDraft(participantes, temporada, pool, engine);
        Assert.True(draftResult.IsSuccess);

        var clubes = draftResult.Value.Clubes;
        var clubeDoUsuario = clubes[0];

        var escalacaoGerada = new IAEscalacaoGenerator()
            .GerarEscalacao(clubeDoUsuario.Elenco, clubeDoUsuario.Formacao);
        Assert.True(escalacaoGerada.IsSuccess);

        clubeDoUsuario.TeamIdentity = TeamIdentity.Default;
        clubeDoUsuario.Escalacao = escalacaoGerada.Value;

        var exception = Record.Exception(
            () => loop.ExecutarTeamSetup(clubes, temporada, clubeDoUsuario.Id));

        Assert.Null(exception);
        Assert.All(clubes, c =>
        {
            Assert.True(c.TeamIdentity.HasValue);
            Assert.True(c.Escalacao.HasValue);
        });
    }

    // ──────────────────────────────
    // Tarefa 8.4 — Calendário e Rodadas em Sequência
    // ──────────────────────────────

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

    /// <summary>
    /// Fixture reduzida (4 clubes por torneio) dos três torneios da
    /// temporada — Brasileirão (turno único de pontos corridos), Copa do
    /// Brasil (mata-mata de 4 clubes, 2 fases: Semifinal + Final) e
    /// Libertadores (1 grupo de 4, 2 classificados, Final única) — suficiente
    /// para exercitar o loop completo (RF-07) sem inflar o tempo dos testes.
    /// </summary>
    private static (TorneiosParticipantes torneios, Dictionary<ClubeParticipanteId, ClubeParticipante> clubesParticipantes)
        CriarFixtureTresTorneios()
    {
        var clubesBrasileirao = Enumerable.Range(0, 4)
            .Select(i => CriarParticipanteConfigurado($"br{i}", $"Brasileirão FC {i}"))
            .ToList();

        var clubesCopa = Enumerable.Range(0, 4)
            .Select(i => CriarParticipanteConfigurado($"cb{i}", $"Copa FC {i}"))
            .ToList();

        var clubesLibertadores = Enumerable.Range(0, 4)
            .Select(i => CriarParticipanteConfigurado($"lib{i}", $"Libertadores FC {i}"))
            .ToList();

        var torneios = new TorneiosParticipantes(
            CriarConfigBrasileirao(4), clubesBrasileirao,
            CriarConfigCopaDoBrasil(4), clubesCopa,
            CriarConfigLibertadores(4, tamanhoGrupo: 4, classificadosPorFase: 2), clubesLibertadores);

        var todosOsClubes = clubesBrasileirao.Concat(clubesCopa).Concat(clubesLibertadores)
            .ToDictionary(c => c.Id, c => c);

        return (torneios, todosOsClubes);
    }

    [Fact]
    public void GerarCalendario_SemDraftConcluido_LancaExcecaoExplicita()
    {
        var (torneios, _) = CriarFixtureTresTorneios();
        var temporada = new Temporada(999);
        var loop = CriarLoop();

        var ex = Assert.Throws<InvalidOperationException>(
            () => loop.GerarCalendario(temporada, torneios, new RandomEngine(999)));

        Assert.Contains("Draft", ex.Message);
    }

    [Fact]
    public void GerarCalendario_GeraOsTresTorneiosUmaUnicaVez()
    {
        var (torneios, _) = CriarFixtureTresTorneios();
        var temporada = new Temporada(999);
        var loop = CriarLoop();
        temporada.AvancarParaEmAndamento();

        var calendario = loop.GerarCalendario(temporada, torneios, new RandomEngine(999));

        // Brasileirão: 4 clubes -> 2*(4-1) = 6 rodadas.
        Assert.Equal(6, calendario.Brasileirao.Rodadas.Count);
        // Copa do Brasil: 4 clubes -> log2(4) = 2 fases (Semifinal + Final).
        Assert.Equal(2, calendario.FasesCopaDoBrasil.Count);
        // Libertadores: 1 grupo de 4 -> 2*(4-1) = 6 rodadas na fase de grupos; 2 classificados -> 1 fase de mata-mata (Final).
        Assert.Equal(6, calendario.LibertadoresGrupos.Rodadas.Count);
        Assert.Single(calendario.FasesMataMataLibertadores);
    }

    [Fact]
    public void ExecutarTemporadaCompleta_TemporadaHeadlessDoInicioAoFim_ProduzTemporadaEncerrada()
    {
        var (torneios, clubesParticipantes) = CriarFixtureTresTorneios();
        var temporada = new Temporada(4242);
        var loop = CriarLoop();
        temporada.AvancarParaEmAndamento();

        var seasonEngine = new RandomEngine(4242);
        var calendario = loop.GerarCalendario(temporada, torneios, seasonEngine);

        // Tarefa 9.4: agregador da temporada assinado ao bus desde antes do
        // início do loop (CA1) — o loop reaproveita a acumulação existente.
        var eventBus = new InProcessEventBus();
        var agregadorEstatisticas = new EstatisticaAggregator();
        agregadorEstatisticas.Subscribe(eventBus);

        loop.ExecutarTemporadaCompleta(temporada, calendario, torneios, clubesParticipantes, seasonEngine, eventBus, agregadorEstatisticas, new FutSimulator.Debug.DebugInspector());

        Assert.Equal(SeasonState.Encerrada, temporada.Estado);
        Assert.True(calendario.TemporadaCompleta);
        Assert.True(calendario.BrasileiraoConcluido);
        Assert.True(calendario.CopaDoBrasilConcluida);
        Assert.True(calendario.LibertadoresConcluida);
    }

    [Fact]
    public void ExecutarTemporadaCompleta_NenhumaRodadaEPuladaOuExecutadaEmDuplicidade()
    {
        var (torneios, clubesParticipantes) = CriarFixtureTresTorneios();
        var temporada = new Temporada(777);
        var loop = CriarLoop();
        temporada.AvancarParaEmAndamento();

        var seasonEngine = new RandomEngine(777);
        var calendario = loop.GerarCalendario(temporada, torneios, seasonEngine);

        var eventBus = new InProcessEventBus();
        var agregadorEstatisticas = new EstatisticaAggregator();
        agregadorEstatisticas.Subscribe(eventBus);

        loop.ExecutarTemporadaCompleta(temporada, calendario, torneios, clubesParticipantes, seasonEngine, eventBus, agregadorEstatisticas, new FutSimulator.Debug.DebugInspector());

        // Todos os confrontos gerados terminaram encerrados exatamente uma vez.
        var confrontosBrasileirao = calendario.Brasileirao.Rodadas.SelectMany(r => r.Confrontos).ToList();
        Assert.All(confrontosBrasileirao, c => Assert.Equal(StatusConfronto.Encerrado, c.Status));
        Assert.Equal(confrontosBrasileirao.Count, confrontosBrasileirao.Select(c => c.Id).Distinct().Count());

        var confrontosCopa = calendario.FasesCopaDoBrasil.SelectMany(f => f.Rodadas).SelectMany(r => r.Confrontos).ToList();
        Assert.All(confrontosCopa, c => Assert.Equal(StatusConfronto.Encerrado, c.Status));

        var confrontosLibertadores = calendario.LibertadoresGrupos.Rodadas.SelectMany(r => r.Confrontos)
            .Concat(calendario.FasesMataMataLibertadores.SelectMany(f => f.Rodadas).SelectMany(r => r.Confrontos))
            .ToList();
        Assert.All(confrontosLibertadores, c => Assert.Equal(StatusConfronto.Encerrado, c.Status));

        // Classificação do Brasileirão tem exatamente 1 jogo a mais por clube por rodada disputada.
        Assert.All(calendario.ClassificacaoBrasileirao.Classificacoes.Values, c => Assert.Equal(6, c.JogosDisputados));
    }

    [Fact]
    public void ExecutarTemporadaCompleta_SemCalendarioGerado_LancaArgumentNullException()
    {
        var (torneios, clubesParticipantes) = CriarFixtureTresTorneios();
        var temporada = new Temporada(1);
        var loop = CriarLoop();
        temporada.AvancarParaEmAndamento();

        var eventBus = new InProcessEventBus();
        var agregadorEstatisticas = new EstatisticaAggregator();
        agregadorEstatisticas.Subscribe(eventBus);

        Assert.Throws<ArgumentNullException>(() => loop.ExecutarTemporadaCompleta(
            temporada, null!, torneios, clubesParticipantes, new RandomEngine(1), eventBus, agregadorEstatisticas,
            new FutSimulator.Debug.DebugInspector()));
    }
}
