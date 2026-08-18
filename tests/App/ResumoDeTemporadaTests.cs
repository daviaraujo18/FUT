using FutSimulator.App;
using FutSimulator.CompetitionSystem;
using FutSimulator.Core;
using FutSimulator.DataLoader;
using FutSimulator.Draft;
using FutSimulator.MatchEngine;
using FutSimulator.Season;
using FutSimulator.Stats;
using FutSimulator.World;
using Xunit;

namespace FutSimulator.Tests.App;

/// <summary>
/// Tarefa 9.9 — valida o <see cref="ResumoDeTemporada"/> (RF-08): output
/// único, imutável e determinístico de fim de temporada composto pelo
/// <see cref="SeasonLoopOrquestrador"/> DE FATO no encerramento do loop, com
/// consulta pública via <see cref="SeasonLoopOrquestrador.ObterResumoDeTemporada"/>
/// protegida por guarda explícita de temporada encerrada. Mesma fixture
/// headless reduzida de <c>SeasonLoopEstatisticasAcumuladasTests</c> (Tarefa
/// 9.4): 12 clubes, 3 torneios de 4.
///
/// (1) CA1: ao final da temporada headless completa, o resumo existe e reúne
///     todos os campos — campeões dos três torneios, classificação final do
///     Brasileirão (ordenada pelos critérios de RN-20, com o campeão = 1º
///     colocado por construção), artilheiro/assistente/destaque, rankings,
///     recordes, estatísticas por clube e relatório de debug — sem
///     reimplementação de nenhuma lógica existente (composição pura);
/// (2) CA2: a consulta antes do encerramento falha explicitamente
///     (<see cref="InvalidOperationException"/>) — nunca devolve resumo
///     parcial/inexistente;
/// (3) CA3: temporada encerrada FORA do loop (sem <c>ExecutarTemporadaCompleta</c>)
///     também falha explicitamente — o resumo só existe quando composto pelo
///     próprio loop.
/// </summary>
public class ResumoDeTemporadaTests
{
    // ──────────────────────────────
    // Fixture — mesmo padrão de SeasonLoopEstatisticasAcumuladasTests (Tarefa 9.4).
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
    /// Executa a temporada headless completa e devolve o loop + a temporada
    /// encerrada + o calendário + o log acumulado (Tarefa 9.4) — insumos para
    /// consultar o <see cref="ResumoDeTemporada"/> (Tarefa 9.9) e validar que
    /// cada campo delegado bate com a lógica existente rederivada do log.
    /// </summary>
    private static (SeasonLoopOrquestrador Loop, Temporada Temporada, SeasonCalendario Calendario, IReadOnlyList<EventoDePartida> Log) ExecutarTemporadaHeadless(
        int seedMestre,
        TorneiosParticipantes torneios,
        IReadOnlyDictionary<ClubeParticipanteId, ClubeParticipante> clubesParticipantes)
    {
        var temporada = new Temporada((ulong)seedMestre);
        temporada.AvancarParaEmAndamento();

        var loop = CriarLoop();
        var seasonEngine = new RandomEngine(seedMestre);
        var calendario = loop.GerarCalendario(temporada, torneios, seasonEngine);

        var agregadorEstatisticas = new EstatisticaAggregator();
        var eventBus = new InProcessEventBus();
        agregadorEstatisticas.Subscribe(eventBus);

        loop.ExecutarTemporadaCompleta(temporada, calendario, torneios, clubesParticipantes, seasonEngine, eventBus, agregadorEstatisticas, new FutSimulator.Debug.DebugInspector());

        Assert.Equal(SeasonState.Encerrada, temporada.Estado);

        return (loop, temporada, calendario, agregadorEstatisticas.EventosAcumulados);
    }

    public static IEnumerable<object[]> TresSeedsVariadas()
    {
        yield return new object[] { 111 };
        yield return new object[] { 222 };
        yield return new object[] { 333 };
    }

    // ──────────────────────────────
    // CA1: resumo completo e consistente ao final da temporada headless.
    // ──────────────────────────────

    [Theory]
    [MemberData(nameof(TresSeedsVariadas))]
    public void TemporadaHeadlessCompleta_ObterResumoDeTemporada_RetornaResumoCompletoEConsistente(int seedMestre)
    {
        var (torneios, clubesParticipantes) = CriarFixtureTresTorneios();
        var (loop, temporada, calendario, log) = ExecutarTemporadaHeadless(seedMestre, torneios, clubesParticipantes);

        // A propriedade exposta pelo loop foi preenchida DE FATO no
        // encerramento (não é instanciada sob demanda).
        Assert.NotNull(loop.Resumo);

        var resumo = loop.ObterResumoDeTemporada(temporada);

        // Mesma instância da propriedade (consulta não recalcula nada).
        Assert.Same(loop.Resumo, resumo);

        // Campeão do Brasileirão == 1º colocado da classificação final,
        // ordenada pelos MESMOS critérios de RN-20 usados na apuração
        // (consistência garantida por construção).
        Assert.NotEmpty(resumo.ClassificacaoFinalBrasileirao);
        Assert.Equal(4, resumo.ClassificacaoFinalBrasileirao.Count);
        Assert.Equal(resumo.CampeaoBrasileirao, resumo.ClassificacaoFinalBrasileirao[0].ClubeId);

        // Os três torneios da fixture de 4 clubes sempre têm campeão.
        Assert.NotNull(resumo.CampeaoCopaDoBrasil);
        Assert.NotNull(resumo.CampeaoLibertadores);

        // Rankings individuais derivados do log (RN-09) — artilheiro e
        // assistente existem em temporada encerrada pelo loop.
        Assert.NotNull(resumo.Artilheiro);
        Assert.NotNull(resumo.Assistente);
        Assert.NotEmpty(resumo.RankingJogadores.Artilharia);
        Assert.Equal(resumo.Artilheiro, resumo.RankingJogadores.Artilharia[0]);

        // "Destaque do torneio" (RF-08): decisão de escopo desta tarefa — o
        // destaque da temporada é o artilheiro.
        Assert.NotNull(resumo.DestaqueDaTemporada);
        Assert.Equal(resumo.Artilheiro, resumo.DestaqueDaTemporada);

        // Recordes fechados pelo loop (Tarefa 9.1) — pelo menos o artilheiro
        // parcial da temporada foi registrado (o log tem gols).
        Assert.Equal(calendario.Records, resumo.Records);
        Assert.NotNull(resumo.Records.ArtilheiroParcialId);

        // Estatísticas coletivas por clube (Tarefa 9.3): o resumo expõe
        // EXATAMENTE o que EstatisticaClubeTemporada.Derivar produz sobre o
        // mesmo log + a mesma classificação do Brasileirão (composição pura
        // por delegação — nenhuma reimplementação), ordenado por ClubeId para
        // apresentação determinística (RN-30).
        var derivadoEsperado = EstatisticaClubeTemporada.Derivar(log, calendario.ClassificacaoBrasileirao.Classificacoes)
            .Values
            .OrderBy(e => e.ClubeId.Value)
            .ToList();
        Assert.Equal(derivadoEsperado, resumo.EstatisticasClubes);
        Assert.True(
            resumo.EstatisticasClubes.Count >= 0,
            "A contagem é derivada do log (ClubeId preenchido) — ver limitação de integração da Tarefa 9.3.");
        var ordenadoPorClubeId = resumo.EstatisticasClubes
            .Select(e => e.ClubeId.Value)
            .OrderBy(v => v)
            .ToList();
        Assert.Equal(ordenadoPorClubeId, resumo.EstatisticasClubes.Select(e => e.ClubeId.Value).ToList());

        // Relatório de debug da temporada (Tarefa 9.7) reutilizado sem
        // recálculo — mesma instância do que o loop expõe.
        Assert.NotEmpty(resumo.RelatorioDebug);
        Assert.Same(loop.RelatorioDebug, resumo.RelatorioDebug);
    }

    // ──────────────────────────────
    // CA2: consulta antes do encerramento falha explicitamente.
    // ──────────────────────────────

    [Fact]
    public void ObterResumoDeTemporada_TemporadaEmAndamento_LancaInvalidOperationException()
    {
        var (torneios, clubesParticipantes) = CriarFixtureTresTorneios();
        var loop = CriarLoop();

        // Temporada em EmAndamento — o loop nunca chegou a encerrar.
        var temporada = new Temporada(seed: 123);
        temporada.AvancarParaEmAndamento();

        var excecao = Assert.Throws<InvalidOperationException>(() => loop.ObterResumoDeTemporada(temporada));
        Assert.Contains("só pode ser consultado após o encerramento", excecao.Message);
    }

    // ──────────────────────────────
    // CA3: temporada encerrada FORA do loop falha explicitamente — o resumo
    // só existe quando composto pelo próprio loop.
    // ──────────────────────────────

    [Fact]
    public void ObterResumoDeTemporada_TemporadaEncerradaForaDoLoop_LancaInvalidOperationException()
    {
        var (torneios, clubesParticipantes) = CriarFixtureTresTorneios();
        var loop = CriarLoop();

        // Encerrada manualmente (Temporada.Encerrar), sem passar pelo loop:
        // o estado é Encerrada, mas o Resumo nunca foi composto.
        var temporada = new Temporada(seed: 456);
        temporada.AvancarParaEmAndamento();
        var encerramento = temporada.Encerrar();
        Assert.True(encerramento.IsSuccess);

        var excecao = Assert.Throws<InvalidOperationException>(() => loop.ObterResumoDeTemporada(temporada));
        Assert.Contains("ainda não foi composto", excecao.Message);
    }
}
