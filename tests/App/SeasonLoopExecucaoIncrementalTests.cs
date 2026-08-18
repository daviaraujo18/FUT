using FutSimulator.App;
using FutSimulator.CompetitionSystem;
using FutSimulator.Core;
using FutSimulator.Debug;
using FutSimulator.Draft;
using FutSimulator.MatchEngine;
using FutSimulator.Season;
using FutSimulator.Stats;
using FutSimulator.World;
using Xunit;

namespace FutSimulator.Tests.App;

/// <summary>
/// Tarefa 10.1 — valida o novo ponto real de pausa entre rodadas do loop de
/// temporada: <see cref="SeasonLoopOrquestrador.ExecutarProximoPasso"/>.
/// Cobre (1) equivalência estrutural entre chamar <c>ExecutarProximoPasso</c>
/// repetidamente até <see cref="SeasonCalendario.TemporadaCompleta"/> e uma
/// única chamada a <see cref="SeasonLoopOrquestrador.ExecutarTemporadaCompleta"/>
/// com os mesmos parâmetros/seed, e (2) um cenário real de pausa: executar
/// alguns passos, parar, inspecionar o estado intermediário do calendário e
/// de <see cref="SeasonLoopOrquestrador.PodeSalvar"/>, retomar e completar.
/// Reaproveita o mesmo padrão de fixture já usado por
/// <c>SeasonLoopDeterminismoTests</c> (Tarefa 8.6/9.4 — L14: os mesmos
/// <see cref="ClubeParticipante"/>/<see cref="TorneiosParticipantes"/> são
/// criados uma única vez e reutilizados entre execuções, porque
/// <see cref="ClubeParticipanteId"/> é um <c>Guid</c> sorteado por instância
/// e não pode ser regerado a cada execução comparada) — nenhuma lógica de
/// cenário duplicada por cópia-e-cola de zero.
/// </summary>
public class SeasonLoopExecucaoIncrementalTests
{
    // ──────────────────────────────
    // Fixture — mesmo padrão de SeasonLoopDeterminismoTests (Tarefa 8.6/9.4).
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
    /// Monta uma execução "fresca" (Temporada/RandomEngine/EventBus/
    /// Aggregator/DebugInspector novos, calendário gerado a partir do
    /// <paramref name="seedMestre"/>) sobre os MESMOS <paramref name="torneios"/>/
    /// <paramref name="clubesParticipantes"/> recebidos (L14) — usada tanto
    /// pelo caminho atômico quanto pelo incremental, para que a única
    /// variável entre as duas execuções comparadas seja a forma de chamar o
    /// loop (uma vez vs. passo a passo).
    /// </summary>
    private static (
        SeasonLoopOrquestrador loop,
        Temporada temporada,
        SeasonCalendario calendario,
        IRandomEngine seasonEngine,
        IEventBus eventBus,
        EstatisticaAggregator agregadorEstatisticas,
        DebugInspector inspectorDebug) CriarExecucao(
            int seedMestre, TorneiosParticipantes torneios, IReadOnlyDictionary<ClubeParticipanteId, ClubeParticipante> clubesParticipantes)
    {
        var temporada = new Temporada((ulong)seedMestre);
        temporada.AvancarParaEmAndamento();
        var loop = CriarLoop();

        var seasonEngine = new RandomEngine(seedMestre);
        var calendario = loop.GerarCalendario(temporada, torneios, seasonEngine);

        var eventBus = new InProcessEventBus();
        var agregadorEstatisticas = new EstatisticaAggregator();
        agregadorEstatisticas.Subscribe(eventBus);
        var inspectorDebug = new DebugInspector();
        inspectorDebug.Subscribe(eventBus);

        return (loop, temporada, calendario, seasonEngine, eventBus, agregadorEstatisticas, inspectorDebug);
    }

    [Fact]
    public void ExecutarProximoPasso_ChamadoRepetidamenteAteTemporadaCompleta_ProduzMesmoResultadoFinalQueExecutarTemporadaCompleta()
    {
        const int seed = 4242;
        var (torneios, clubesParticipantes) = CriarFixtureTresTorneios();

        // Caminho A: atômico (comportamento já testado nas Sprints 8/9).
        var atomico = CriarExecucao(seed, torneios, clubesParticipantes);
        atomico.loop.ExecutarTemporadaCompleta(
            atomico.temporada, atomico.calendario, torneios, clubesParticipantes, atomico.seasonEngine,
            atomico.eventBus, atomico.agregadorEstatisticas, atomico.inspectorDebug);

        // Caminho B: incremental — ExecutarProximoPasso em loop até completar.
        var incremental = CriarExecucao(seed, torneios, clubesParticipantes);
        SeasonLoopOrquestrador.ResultadoPassoExecucao passo;
        int passosExecutados = 0;
        do
        {
            passo = incremental.loop.ExecutarProximoPasso(
                incremental.temporada, incremental.calendario, torneios, clubesParticipantes, incremental.seasonEngine,
                incremental.eventBus, incremental.agregadorEstatisticas, incremental.inspectorDebug);
            passosExecutados++;
        } while (!passo.TemporadaCompleta);

        // O caminho incremental de fato executou em múltiplos passos (não
        // colapsou tudo em uma única chamada) — comprova que o "ponto de
        // pausa" é real, não apenas um alias do método atômico.
        Assert.True(passosExecutados > 1);
        Assert.True(passo.EncerramentoProcessado);

        // Equivalência estrutural do resultado final.
        Assert.Equal(SeasonState.Encerrada, atomico.temporada.Estado);
        Assert.Equal(SeasonState.Encerrada, incremental.temporada.Estado);

        var configBrasileirao = torneios.ConfigBrasileirao;
        var campeaoBrasileiraoAtomico = SeasonLoopOrquestrador.ObterCampeaoBrasileirao(atomico.calendario, configBrasileirao);
        var campeaoBrasileiraoIncremental = SeasonLoopOrquestrador.ObterCampeaoBrasileirao(incremental.calendario, configBrasileirao);
        Assert.Equal(campeaoBrasileiraoAtomico, campeaoBrasileiraoIncremental);

        Assert.Equal(atomico.calendario.CampeaoCopaDoBrasil, incremental.calendario.CampeaoCopaDoBrasil);
        Assert.Equal(atomico.calendario.CampeaoLibertadores, incremental.calendario.CampeaoLibertadores);

        Assert.NotNull(atomico.loop.Resumo);
        Assert.NotNull(incremental.loop.Resumo);
        Assert.Equal(atomico.loop.Resumo!.CampeaoBrasileirao, incremental.loop.Resumo!.CampeaoBrasileirao);
        Assert.Equal(atomico.loop.Resumo!.CampeaoCopaDoBrasil, incremental.loop.Resumo!.CampeaoCopaDoBrasil);
        Assert.Equal(atomico.loop.Resumo!.CampeaoLibertadores, incremental.loop.Resumo!.CampeaoLibertadores);

        // Classificação final do Brasileirão idêntica ponto a ponto (mesmos
        // ClubeParticipanteId, já que os dois caminhos reutilizam os mesmos
        // ClubeParticipante — L14).
        var classificacaoAtomica = atomico.calendario.ClassificacaoBrasileirao.Classificacoes.Values
            .OrderBy(c => c.ClubeId.Value).ToList();
        var classificacaoIncremental = incremental.calendario.ClassificacaoBrasileirao.Classificacoes.Values
            .OrderBy(c => c.ClubeId.Value).ToList();
        Assert.Equal(classificacaoAtomica.Count, classificacaoIncremental.Count);
        for (int i = 0; i < classificacaoAtomica.Count; i++)
        {
            Assert.Equal(classificacaoAtomica[i].ClubeId, classificacaoIncremental[i].ClubeId);
            Assert.Equal(classificacaoAtomica[i].Pontos, classificacaoIncremental[i].Pontos);
            Assert.Equal(classificacaoAtomica[i].SaldoGols, classificacaoIncremental[i].SaldoGols);
        }
    }

    [Fact]
    public void ExecutarTemporadaCompleta_SuiteDeRegressaoExistente_ContinuaVerdeAposRefatoracaoParaLacoFino()
    {
        // Regressão explícita: ExecutarTemporadaCompleta continua produzindo
        // temporada encerrada com campeões definidos nos três torneios, mesmo
        // após a refatoração interna para chamar ExecutarProximoPasso em
        // loop (Tarefa 10.1, CA2).
        var (torneios, clubesParticipantes) = CriarFixtureTresTorneios();
        var execucao = CriarExecucao(seedMestre: 777, torneios, clubesParticipantes);

        execucao.loop.ExecutarTemporadaCompleta(
            execucao.temporada, execucao.calendario, torneios, clubesParticipantes, execucao.seasonEngine,
            execucao.eventBus, execucao.agregadorEstatisticas, execucao.inspectorDebug);

        Assert.Equal(SeasonState.Encerrada, execucao.temporada.Estado);
        Assert.True(execucao.calendario.TemporadaCompleta);
        Assert.NotNull(execucao.calendario.CampeaoCopaDoBrasil);
        Assert.NotNull(execucao.calendario.CampeaoLibertadores);
        Assert.NotNull(execucao.loop.Resumo);
        Assert.NotNull(execucao.loop.RelatorioDebug);
    }

    [Fact]
    public void ExecutarProximoPasso_PausaAposAlgunsPassos_InspecionaEstadoIntermediarioERetomaAteCompletar()
    {
        var (torneios, clubesParticipantes) = CriarFixtureTresTorneios();
        var execucao = CriarExecucao(seedMestre: 909090, torneios, clubesParticipantes);

        // 1) Executa alguns passos e para (cenário real de pausa).
        var passo1 = execucao.loop.ExecutarProximoPasso(
            execucao.temporada, execucao.calendario, torneios, clubesParticipantes, execucao.seasonEngine,
            execucao.eventBus, execucao.agregadorEstatisticas, execucao.inspectorDebug);
        var passo2 = execucao.loop.ExecutarProximoPasso(
            execucao.temporada, execucao.calendario, torneios, clubesParticipantes, execucao.seasonEngine,
            execucao.eventBus, execucao.agregadorEstatisticas, execucao.inspectorDebug);

        // Cada passo isolado progride ao menos um torneio (cenário reduzido
        // sem folgas de calendário) e a temporada ainda não terminou.
        Assert.True(passo1.AlgumTorneioProgrediu);
        Assert.True(passo2.AlgumTorneioProgrediu);
        Assert.False(passo1.TemporadaCompleta);
        Assert.False(passo1.EncerramentoProcessado);

        // 2) Inspeciona o estado intermediário: cursores do calendário já
        // avançaram, a temporada ainda não está encerrada, e o loop está
        // num ponto seguro para salvar (Tarefa 8.12 — nenhuma rodada em
        // execução no momento em que ExecutarProximoPasso já retornou).
        Assert.True(execucao.calendario.BrasileiraoCursor > 0);
        Assert.False(execucao.calendario.TemporadaCompleta);
        Assert.Equal(SeasonState.EmAndamento, execucao.temporada.Estado);
        Assert.True(execucao.loop.PodeSalvar);
        Assert.Null(execucao.loop.Resumo);

        // 3) Retoma até completar.
        SeasonLoopOrquestrador.ResultadoPassoExecucao ultimoPasso;
        int passosRestantes = 0;
        do
        {
            ultimoPasso = execucao.loop.ExecutarProximoPasso(
                execucao.temporada, execucao.calendario, torneios, clubesParticipantes, execucao.seasonEngine,
                execucao.eventBus, execucao.agregadorEstatisticas, execucao.inspectorDebug);
            passosRestantes++;
        } while (!ultimoPasso.TemporadaCompleta);

        Assert.True(passosRestantes > 0);
        Assert.True(ultimoPasso.EncerramentoProcessado);
        Assert.Equal(SeasonState.Encerrada, execucao.temporada.Estado);
        Assert.NotNull(execucao.loop.Resumo);
        Assert.True(execucao.loop.PodeSalvar);

        // Passos adicionais após a temporada completa não progridem nada nem
        // reprocessam o encerramento (idempotência do "fim de fila").
        var passoExtra = execucao.loop.ExecutarProximoPasso(
            execucao.temporada, execucao.calendario, torneios, clubesParticipantes, execucao.seasonEngine,
            execucao.eventBus, execucao.agregadorEstatisticas, execucao.inspectorDebug);
        Assert.False(passoExtra.AlgumTorneioProgrediu);
        Assert.True(passoExtra.TemporadaCompleta);
        Assert.False(passoExtra.EncerramentoProcessado);
    }
}
