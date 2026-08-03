using FutSimulator.CompetitionSystem;
using FutSimulator.Core;
using FutSimulator.MatchEngine;
using FutSimulator.Persistence;
using FutSimulator.Season;
using FutSimulator.Stats;
using FutSimulator.World;
using Xunit;

namespace FutSimulator.Tests.Persistence;

/// <summary>
/// Tarefa 8.11 (Sprint 8): comprova que salvar a temporada no meio do
/// calendário, recarregar (<see cref="SeasonLoadService.Carregar"/>) e
/// continuar a simulação produz exatamente o mesmo resultado final
/// (campeão, classificação, contagem de eventos por <c>MatchId</c>) que
/// simular a mesma temporada do início ao fim sem qualquer interrupção —
/// save/load é transparente ao determinismo da temporada (RN-30, RF-25,
/// NFR-04, NFR-09).
/// </summary>
/// <remarks>
/// <para>
/// <b>Fixture reduzida a uma única competição de pontos corridos</b>
/// (mesmo padrão de fixture já usado em <c>SeasonSaveServiceTests</c>/
/// <c>SeasonLoadServiceTests</c>, Tarefas 8.8/8.9), em vez do
/// <c>SeasonCalendario</c> de três torneios do <c>App.SeasonLoopOrquestrador</c>
/// (Tarefa 8.4): <c>Persistence</c> (<see cref="SeasonSaveService"/>/
/// <see cref="SeasonLoadService"/>) opera sobre o modelo genérico
/// <see cref="Fase"/>/<see cref="Rodada"/>/<see cref="Confronto"/>/
/// <see cref="ClassificacaoFase"/> — nunca sobre o estado mutável de
/// cursores do <c>SeasonCalendario</c>, que é um tipo interno de
/// orquestração do módulo <c>App</c>, não persistido. Exercitar
/// diretamente <see cref="CompetitionOrquestrador.ExecutarRodadaEAtualizarClassificacao"/>
/// (mesma API já reaproveitada pelo <c>SeasonLoopOrquestrador</c> na
/// Tarefa 8.4) sobre esse modelo genérico é fiel ao que save/load
/// realmente precisa suportar (RF-23/24/25), sem exigir nenhuma mudança de
/// escopo no `App` para serializar cursores/estado de <c>SeasonCalendario</c>.
/// </para>
/// <para>
/// <b>Por que a comparação funciona apesar de duas gerações de calendário
/// independentes (Resultado A e Resultado B):</b> o <c>MatchId</c>/<c>matchSeed</c>
/// de cada partida é derivado deterministicamente de
/// (<c>contextoId</c>, <c>rodada.Indice</c>, índice do confronto dentro da
/// rodada) — nunca do <c>Guid</c> do <see cref="Confronto"/> em si
/// (ver <c>RodadaOrquestrador.ExecutarConfronto</c>/<c>MatchSetupService.PrepararPartida</c>,
/// ADR-006/ADR-009). Como o gerador de calendário (<c>CalendarioBrasileiraoGenerator</c>)
/// é determinístico dado o mesmo seed mestre e os mesmos clubes (mesmos
/// <see cref="ClubeParticipanteId"/>, reutilizados entre as duas execuções —
/// L14, <c>governance/lessons.md</c>), a ordem/composição das rodadas é
/// idêntica entre a execução A (sem interrupção) e a execução B
/// (interrompida), garantindo que os <c>MatchId</c>s produzidos por ambas
/// sejam diretamente comparáveis mesmo com <see cref="Confronto.Id"/>
/// distintos entre as duas gerações independentes.
/// </para>
/// </remarks>
public class SaveLoadContinuacaoTests
{
    // ──────────────────────────────
    // Fixture — mesmo padrão de clube/jogador já usado em
    // SeasonLoopDeterminismoTests/SeasonLoopHeadlessCompletoTests (Tarefa 8.4/8.5).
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

    private static ClubeParticipante CriarParticipanteConfigurado(string clubeId, string nome)
    {
        var clube = CriarClube(clubeId, nome);
        var formacao = Formacao.Criar("4-4-2").Value;
        var participante = new ClubeParticipante(clube, formacao);

        var slots = FormacaoHelper.ObterSlots("4-4-2").Value;
        var elenco = slots.Select((s, i) => CriarJogador($"{clubeId}_j{i:D2}", $"Jogador {clubeId} {i}", s.Posicao, clube.Id)).ToList();
        participante.PreencherElenco(elenco);

        var ids = elenco.Select(j => j.Id).ToArray();
        participante.Escalacao = Escalacao.Criar(ids.Take(11).ToArray(), ids.Skip(11).Take(9).ToArray(), ids[0]).Value;
        participante.TeamIdentity = TeamIdentity.Default;

        return participante;
    }

    private static CompetitionConfig CriarConfigBrasileirao(int numeroParticipantes) => new(
        Nome: "Brasileirao",
        Formato: FormatoCompeticao.PontosCorridos,
        NumeroRodadas: 1,
        NumeroParticipantes: numeroParticipantes,
        CriteriosDesempate: new List<string> { "vitorias", "saldoDeGols", "golsPro" },
        KnockoutRules: new KnockoutRules(TemProrrogacao: false, TemPenaltis: false, GolForaDesempata: false),
        ClassificadosPorFase: 0);

    /// <summary>4 clubes de fixture — mesmos Ids reutilizados entre as execuções (L14).</summary>
    private static List<ClubeParticipante> CriarClubesFixtureCompartilhada()
    {
        return Enumerable.Range(0, 4)
            .Select(i => CriarParticipanteConfigurado($"clube{i}", $"Clube {i}"))
            .ToList();
    }

    private static IReadOnlyDictionary<JogadorId, EstatisticaJogador> EstatisticasJogadoresVazias() =>
        new Dictionary<JogadorId, EstatisticaJogador>();

    private static IReadOnlyDictionary<ClubeParticipanteId, EstatisticaClube> EstatisticasClubesVazias() =>
        new Dictionary<ClubeParticipanteId, EstatisticaClube>();

    /// <summary>
    /// Resultado estrutural comparável: campeão (1º colocado pelos critérios
    /// de desempate da competição — RN-20), classificação final (por clube) e
    /// contagem de eventos por <c>MatchId</c> (L15/ADR-009 — nunca comparação
    /// byte-a-byte do log bruto).
    /// </summary>
    private sealed record ResultadoTemporada(
        ClubeParticipanteId Campeao,
        IReadOnlyDictionary<ClubeParticipanteId, (int Pontos, int Vitorias, int Empates, int Derrotas, int GolsPro, int GolsContra)> Classificacao,
        IReadOnlyDictionary<ulong, int> EventosPorMatchId);

    private static ResultadoTemporada ExtrairResultado(
        ClassificacaoFase classificacaoFase, CompetitionConfig config, IReadOnlyDictionary<ulong, int> eventosPorMatchId)
    {
        var ordenado = CriterioDesempateResolver.Ordenar(classificacaoFase.Classificacoes.Values, config.CriteriosDesempate);
        var campeao = ordenado[0].ClubeId;

        var classificacao = classificacaoFase.Classificacoes.ToDictionary(
            kv => kv.Key,
            kv => (kv.Value.Pontos, kv.Value.Vitorias, kv.Value.Empates, kv.Value.Derrotas, kv.Value.GolsPro, kv.Value.GolsContra));

        return new ResultadoTemporada(campeao, classificacao, new Dictionary<ulong, int>(eventosPorMatchId));
    }

    private static (IEventBus eventBus, Dictionary<ulong, int> eventosPorMatchId) CriarEventBusComContagemPorMatchId()
    {
        var eventosPorMatchId = new Dictionary<ulong, int>();
        var eventBus = new InProcessEventBus();
        eventBus.Subscribe<EventoDePartida>(evento =>
        {
            eventosPorMatchId[evento.MatchId] = eventosPorMatchId.GetValueOrDefault(evento.MatchId) + 1;
        });

        return (eventBus, eventosPorMatchId);
    }

    private static void AssertResultadosEstruturalmenteIguais(ResultadoTemporada a, ResultadoTemporada b)
    {
        Assert.Equal(a.Campeao, b.Campeao);

        Assert.Equal(a.Classificacao.Count, b.Classificacao.Count);
        foreach (var (clubeId, classificacaoA) in a.Classificacao)
        {
            Assert.True(b.Classificacao.TryGetValue(clubeId, out var classificacaoB));
            Assert.Equal(classificacaoA, classificacaoB);
        }

        Assert.NotEmpty(a.EventosPorMatchId);
        Assert.Equal(a.EventosPorMatchId.Count, b.EventosPorMatchId.Count);

        var ordenadosA = a.EventosPorMatchId.OrderBy(kv => kv.Key).ToList();
        var ordenadosB = b.EventosPorMatchId.OrderBy(kv => kv.Key).ToList();
        Assert.Equal(
            ordenadosA.Select(kv => (kv.Key, kv.Value)),
            ordenadosB.Select(kv => (kv.Key, kv.Value)));
    }

    // ──────────────────────────────
    // Execução A — temporada completa sem interrupção.
    // ──────────────────────────────

    private static ResultadoTemporada ExecutarSemInterrupcao(
        ulong seed, CompetitionConfig config, IReadOnlyList<ClubeParticipante> clubes)
    {
        var temporada = new Temporada(seed);
        temporada.AvancarParaEmAndamento();

        var seasonEngine = new RandomEngine((int)seed);
        var fase = CalendarioBrasileiraoGenerator.Gerar(config, clubes, seasonEngine.Derive("Brasileirao"));
        var classificacaoFase = new ClassificacaoFase(fase.Id);

        var clubesDict = clubes.ToDictionary(c => c.Id, c => c);
        var (eventBus, eventosPorMatchId) = CriarEventBusComContagemPorMatchId();

        var competitionOrquestrador = CriarCompetitionOrquestrador();

        foreach (var rodada in fase.Rodadas)
        {
            competitionOrquestrador.ExecutarRodadaEAtualizarClassificacao(
                rodada, classificacaoFase, clubesDict, seasonEngine, eventBus, contextoId: "Brasileirao");
        }

        temporada.Encerrar();

        return ExtrairResultado(classificacaoFase, config, eventosPorMatchId);
    }

    // ──────────────────────────────
    // Execução B — interrompida em N pontos: save + load + continuação.
    // ──────────────────────────────

    private static ResultadoTemporada ExecutarComInterrupcoes(
        ulong seed, CompetitionConfig config, IReadOnlyList<ClubeParticipante> clubes, int numeroDeInterrupcoes)
    {
        var temporada = new Temporada(seed);
        temporada.AvancarParaEmAndamento();

        var seasonEngine = new RandomEngine((int)seed);
        var fase = CalendarioBrasileiraoGenerator.Gerar(config, clubes, seasonEngine.Derive("Brasileirao"));
        var classificacaoFase = new ClassificacaoFase(fase.Id);

        var clubesAtuais = clubes;
        var faseAtual = fase;
        var classificacaoAtual = classificacaoFase;
        var temporadaAtual = temporada;

        var (eventBus, eventosPorMatchIdAcumulados) = CriarEventBusComContagemPorMatchId();
        var competitionOrquestrador = CriarCompetitionOrquestrador();

        int totalRodadas = fase.Rodadas.Count;
        int rodadasPorSegmento = Math.Max(1, totalRodadas / (numeroDeInterrupcoes + 1));

        int rodadaCursor = 0;
        for (int segmento = 0; segmento <= numeroDeInterrupcoes; segmento++)
        {
            int fim = segmento == numeroDeInterrupcoes ? totalRodadas : Math.Min(totalRodadas, rodadaCursor + rodadasPorSegmento);

            for (; rodadaCursor < fim; rodadaCursor++)
            {
                var rodada = faseAtual.Rodadas[rodadaCursor];
                competitionOrquestrador.ExecutarRodadaEAtualizarClassificacao(
                    rodada, classificacaoAtual, clubesAtuais.ToDictionary(c => c.Id, c => c), seasonEngine, eventBus,
                    contextoId: "Brasileirao");
            }

            bool ultimoSegmento = segmento == numeroDeInterrupcoes;
            if (ultimoSegmento)
            {
                break;
            }

            // Ponto seguro de save: nenhum confronto EmAndamento entre segmentos (NFR-08).
            var caminho = Path.Combine(Path.GetTempPath(), $"fut_save_continuacao_{Guid.NewGuid():N}.json");
            try
            {
                SeasonSaveService.Salvar(
                    temporadaAtual, clubesAtuais, new List<Fase> { faseAtual }, new List<ClassificacaoFase> { classificacaoAtual },
                    EstatisticasJogadoresVazias(), EstatisticasClubesVazias(), caminho);

                Assert.Equal(SeasonState.EmAndamento, temporadaAtual.Estado);

                var loadResult = SeasonLoadService.Carregar(caminho);

                temporadaAtual = loadResult.Temporada;
                clubesAtuais = loadResult.Clubes;
                faseAtual = loadResult.Fases[0];
                classificacaoAtual = loadResult.Classificacoes[0];
            }
            finally
            {
                if (File.Exists(caminho))
                {
                    File.Delete(caminho);
                }
            }
        }

        temporadaAtual.Encerrar();

        return ExtrairResultado(classificacaoAtual, config, eventosPorMatchIdAcumulados);
    }

    private static CompetitionOrquestrador CriarCompetitionOrquestrador()
    {
        var matchEngine = new MatchEngineService();
        var matchSetupService = new MatchSetupService(
            new PreMatchValidator(new EscalacaoValidator()),
            new IAEscalacaoGenerator(),
            new IATeamIdentityGenerator());
        var rodadaOrquestrador = new RodadaOrquestrador(matchEngine, matchSetupService);
        return new CompetitionOrquestrador(rodadaOrquestrador);
    }

    public static IEnumerable<object[]> DuasSeedsDistintas()
    {
        yield return new object[] { 4242UL };
        yield return new object[] { 9191UL };
    }

    [Theory]
    [MemberData(nameof(DuasSeedsDistintas))]
    public void SaveLoadContinuacao_UmaInterrupcaoNoMeioDoCalendario_ProduzMesmoResultadoQueExecucaoSemInterrupcao(ulong seed)
    {
        var clubes = CriarClubesFixtureCompartilhada();
        var config = CriarConfigBrasileirao(clubes.Count);

        var resultadoA = ExecutarSemInterrupcao(seed, config, clubes);
        var resultadoB = ExecutarComInterrupcoes(seed, config, clubes, numeroDeInterrupcoes: 1);

        AssertResultadosEstruturalmenteIguais(resultadoA, resultadoB);
    }

    [Theory]
    [MemberData(nameof(DuasSeedsDistintas))]
    public void SaveLoadContinuacao_MultiplasInterrupcoesNoCalendario_NaoIntroduzDivergenciaAcumulada(ulong seed)
    {
        var clubes = CriarClubesFixtureCompartilhada();
        var config = CriarConfigBrasileirao(clubes.Count);

        var resultadoA = ExecutarSemInterrupcao(seed, config, clubes);
        var resultadoB = ExecutarComInterrupcoes(seed, config, clubes, numeroDeInterrupcoes: 2);

        AssertResultadosEstruturalmenteIguais(resultadoA, resultadoB);
    }
}
