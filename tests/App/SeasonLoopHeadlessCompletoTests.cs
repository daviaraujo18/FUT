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
/// Tarefa 8.5 — valida que <see cref="SeasonLoopOrquestrador"/> consegue
/// simular uma temporada completa em modo headless total (Draft →
/// Team Setup, inclusive o clube do "usuário", resolvido por IA de fallback,
/// sem qualquer bloqueio de input → Calendário/Rodadas → Encerramento),
/// comprovando o loop macro inteiro (RF-01 a RF-22) ponta a ponta antes de
/// qualquer camada de apresentação existir (Sprints 10/11), com resultado
/// definido (campeão) nos três torneios (Brasileirão, Copa do Brasil e
/// Libertadores).
/// </summary>
public class SeasonLoopHeadlessCompletoTests
{
    // ──────────────────────────────
    // Fixture — mesmo padrão de SeasonLoopOrquestradorTests/SeasonLoopDeterminismoTests
    // (Tarefa 8.4), mas com Draft real (Team Setup 100% headless a partir do
    // resultado do Draft, nenhum clube pré-configurado manualmente).
    // ──────────────────────────────

    private static Clube CriarClube(string id, string nome)
    {
        return new Clube(ClubeId.From(id), nome, "Brasil", "XXX", "#FFF",
            EstadioId.From($"estadio_{id}"), new List<string> { "Brasileirao" });
    }

    private static Jogador CriarJogador(string id, string nome, Posicao posicao, ClubeId clubeOrigem)
    {
        return new Jogador(
            JogadorId.From(id), nome, 25, "Brasil", posicao, new List<Posicao>(),
            new AtributosTecnicos(70, 65, 60, 55, 50, 75),
            new AtributosFisicos(70, 65, 60, 55),
            new AtributosMentais(70, 65, 60, 55),
            clubeOrigem);
    }

    private static ClubeParticipante CriarParticipante(Clube clube, string formacao = "4-4-2")
    {
        return new ClubeParticipante(clube, Formacao.Criar(formacao).Value);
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

    private static SeasonLoopOrquestrador CriarLoop()
    {
        var matchEngine = new MatchEngineService();
        var matchSetupService = new MatchSetupService(
            new PreMatchValidator(new EscalacaoValidator()),
            new IAEscalacaoGenerator(),
            new IATeamIdentityGenerator());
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

    /// <summary>
    /// Fixture reduzida com Draft real: 12 clubes (4 por torneio, sem
    /// sobreposição), pool de jogadores suficiente para o Draft global (Sprint 2)
    /// preencher 20 jogadores por clube, elencos ainda sem TeamIdentity/Escalação —
    /// exclusivamente dependentes do Team Setup 100% headless da Tarefa 8.5.
    /// </summary>
    private static (IReadOnlyList<ClubeParticipante> todosOsParticipantes, DraftPool pool) CriarCenarioDraft(int numeroDeClubes)
    {
        var clubes = new List<Clube>();
        var participantes = new List<ClubeParticipante>();
        var todosJogadores = new List<Jogador>();

        for (int i = 0; i < numeroDeClubes; i++)
        {
            var clube = CriarClube($"c{i:D3}", $"Clube {i}");
            clubes.Add(clube);
            participantes.Add(CriarParticipante(clube));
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

    [Fact]
    public void ExecutarTemporadaHeadlessTotal_DraftATeamSetupACalendarioAEncerramento_ProduzTemporadaEncerradaComCampeoesNosTresTorneios()
    {
        var (todosOsParticipantes, pool) = CriarCenarioDraft(12);
        var temporada = new Temporada(2024);
        var loop = CriarLoop();
        var seasonEngine = new RandomEngine(2024);

        // Clube do "usuário" é o primeiro do Draft — em modo headless total,
        // mesmo ele deve ser configurado por IA, sem qualquer bloqueio de input.
        // Sem IUserInputStub, o Draft resolve as escolhas dele por IA como
        // qualquer outro clube (o parâmetro é só usado no Team Setup a seguir).
        var usuarioClubeId = todosOsParticipantes[0].Id;

        // 1) Draft (RF-01, RF-03, RN-10).
        var draftResult = loop.ExecutarDraft(todosOsParticipantes, temporada, pool, seasonEngine);
        Assert.True(draftResult.IsSuccess);
        var clubesComElenco = draftResult.Value.Clubes;
        Assert.All(clubesComElenco, c => Assert.Equal(20, c.Elenco.Count));

        // 2) Team Setup 100% headless (Tarefa 8.5) — inclusive o clube do "usuário".
        var exceptionTeamSetup = Record.Exception(
            () => loop.ExecutarTeamSetup(clubesComElenco, temporada, usuarioClubeId, headlessTotal: true));
        Assert.Null(exceptionTeamSetup);
        Assert.All(clubesComElenco, c =>
        {
            Assert.True(c.TeamIdentity.HasValue);
            Assert.True(c.Escalacao.HasValue);
        });

        // 3) Calendário + Rodadas em sequência (Tarefa 8.4) — 3 torneios de 4 clubes cada.
        var clubesBrasileirao = clubesComElenco.Take(4).ToList();
        var clubesCopa = clubesComElenco.Skip(4).Take(4).ToList();
        var clubesLibertadores = clubesComElenco.Skip(8).Take(4).ToList();

        var configBrasileirao = CriarConfigBrasileirao(4);
        var configCopa = CriarConfigCopaDoBrasil(4);
        var configLibertadores = CriarConfigLibertadores(4, tamanhoGrupo: 4, classificadosPorFase: 2);

        var torneios = new TorneiosParticipantes(
            configBrasileirao, clubesBrasileirao,
            configCopa, clubesCopa,
            configLibertadores, clubesLibertadores);

        var clubesParticipantes = clubesComElenco.ToDictionary(c => c.Id, c => c);

        var calendario = loop.GerarCalendario(temporada, torneios, seasonEngine);

        // Tarefa 9.4: agregador da temporada assinado ao bus desde antes do
        // início do loop (CA1) — o loop reaproveita a acumulação existente.
        var eventBus = new InProcessEventBus();
        var agregadorEstatisticas = new EstatisticaAggregator();
        agregadorEstatisticas.Subscribe(eventBus);

        loop.ExecutarTemporadaCompleta(temporada, calendario, torneios, clubesParticipantes, seasonEngine, eventBus, agregadorEstatisticas, new FutSimulator.Debug.DebugInspector());

        // 4) Encerramento com resultado definido nos três torneios (RF-01, RF-07, RF-21, RF-22).
        Assert.Equal(SeasonState.Encerrada, temporada.Estado);
        Assert.True(calendario.TemporadaCompleta);

        var campeaoBrasileirao = SeasonLoopOrquestrador.ObterCampeaoBrasileirao(calendario, configBrasileirao);
        Assert.Contains(campeaoBrasileirao, clubesBrasileirao.Select(c => c.Id));

        Assert.NotNull(calendario.CampeaoCopaDoBrasil);
        Assert.Contains(calendario.CampeaoCopaDoBrasil!.Value, clubesCopa.Select(c => c.Id));

        Assert.NotNull(calendario.CampeaoLibertadores);
        Assert.Contains(calendario.CampeaoLibertadores!.Value, clubesLibertadores.Select(c => c.Id));
    }

    [Fact]
    public void ExecutarTeamSetup_ModoHeadlessTotal_ConfiguraClubeDoUsuarioViaIASemLancarExcecao()
    {
        var (todosOsParticipantes, pool) = CriarCenarioDraft(4);
        var temporada = new Temporada(555);
        var loop = CriarLoop();
        var seasonEngine = new RandomEngine(555);

        var usuarioClubeId = todosOsParticipantes[0].Id;

        var draftResult = loop.ExecutarDraft(todosOsParticipantes, temporada, pool, seasonEngine);
        Assert.True(draftResult.IsSuccess);

        var clubes = draftResult.Value.Clubes;
        var clubeDoUsuario = clubes.Single(c => c.Id == usuarioClubeId);

        // Sem headlessTotal, o clube do usuário permaneceria sem TeamIdentity/Escalação
        // (Tarefa 8.3) e a etapa lançaria InvalidOperationException — headlessTotal
        // remove esse bloqueio de input, preenchendo-o via a mesma IA de fallback.
        Assert.False(clubeDoUsuario.TeamIdentity.HasValue);
        Assert.False(clubeDoUsuario.Escalacao.HasValue);

        var exception = Record.Exception(
            () => loop.ExecutarTeamSetup(clubes, temporada, usuarioClubeId, headlessTotal: true));

        Assert.Null(exception);
        Assert.True(clubeDoUsuario.TeamIdentity.HasValue);
        Assert.True(clubeDoUsuario.Escalacao.HasValue);
    }
}
