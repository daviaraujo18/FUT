using System.Reflection;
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
/// Tarefa 8.11 (Sprint 8) + correção pós-Sprint 9 (Bug Finder BF9-12):
/// comprova que salvar a temporada no meio do calendário, recarregar
/// (<see cref="SeasonLoadService.Carregar"/>) e continuar a simulação produz
/// exatamente o mesmo resultado final (campeão, classificação, contagem de
/// eventos por <c>MatchId</c>, estatísticas derivadas e recordes de
/// temporada) que simular a mesma temporada do início ao fim sem qualquer
/// interrupção — save/load é transparente ao determinismo da temporada
/// (RN-30, RF-25, NFR-04, NFR-09).
/// </summary>
/// <remarks>
/// <para>
/// <b>BF9-12:</b> desde a Sprint 9 o save passou a persistir também o log
/// acumulado de <see cref="EventoDePartida"/> (como
/// <see cref="EventoDePartidaSnapshot"/>s, <c>Tipo</c> como <see cref="string"/>
/// — nunca referenciando a Match Engine, RN-06/ADR-003) e o estado de
/// <see cref="SeasonRecords"/> (como <see cref="SeasonRecordsSnapshot"/>).
/// Este arquivo foi estendido para (1) acumular o log no barramento e
/// reconstruí-lo do save a cada ponto de interrupção — simulando um novo
/// processo após o load — e (2) manter os recordes de temporada via
/// <see cref="SeasonRecords.RegistrarPartida"/> no mesmo ritmo da execução,
/// restaurando-os do snapshot no load. As asserções comparam agora não só a
/// estrutura (campeão/classificação/contagens), mas também as estatísticas
/// derivadas (<see cref="EstatisticaAggregator.DerivarEstatisticasJogadores"/>
/// e <see cref="EstatisticaAggregator.DerivarEstatisticasClubes"/>) e o
/// estado incremental de <see cref="SeasonRecords"/> — provando que log e
/// recordes sobrevivem ao round-trip de save/load.
/// </para>
/// <para>
/// <b>Fixture reduzida a uma única competição de pontos corridos</b>
/// (mesmo padrão de fixture já usado em <c>SeasonSaveServiceTests</c>/
/// <c>SeasonLoadServiceTests</c>, Tarefas 8.8/8.9), em vez do
/// <c>SeasonCalendario</c> de três torneios do <c>App.SeasonLoopOrquestrador</c>
/// (Tarefa 8.4): <c>Persistence</c> (<see cref="SeasonSaveService"/>/
/// <see cref="SeasonLoadService"/>) opera sobre o modelo genérico
/// <see cref="Fase"/>/<see cref="Rodada"/>/<see cref="Confronto"/>/
/// <see cref="ClassificacaoFase"/> — nunca sobre o estado mutável de
/// cursores do <c>SeasonCalendario</c>. Exercitar diretamente
/// <see cref="CompetitionOrquestrador.ExecutarRodadaEAtualizarClassificacao"/>
/// (mesma API já reaproveitada pelo <c>SeasonLoopOrquestrador</c> na
/// Tarefa 8.4) sobre esse modelo genérico é fiel ao que save/load
/// realmente precisa suportar (RF-23/24/25).
/// </para>
/// <para>
/// <b>Por que a comparação funciona apesar de duas gerações de calendário
/// independentes (Execução A e Execução B):</b> o <c>MatchId</c>/<c>matchSeed</c>
/// de cada partida é derivado deterministicamente de
/// (<c>contextoId</c>, <c>rodada.Indice</c>, índice do confronto dentro da
/// rodada) — nunca do <c>Guid</c> do <see cref="Confronto"/> em si
/// (ver <c>RodadaOrquestrador.ExecutarConfronto</c>/<c>MatchSetupService.PrepararPartida</c>,
/// ADR-006/ADR-009). Como o gerador de calendário (<c>CalendarioBrasileiraoGenerator</c>)
/// é determinístico dado o mesmo seed mestre e os mesmos clubes (mesmos
/// <see cref="ClubeParticipanteId"/>, reutilizados entre as duas execuções —
/// governança, L14), a ordem/composição das rodadas é idêntica entre a
/// execução A (sem interrupção) e a execução B (interrompida), garantindo que
/// os <c>MatchId</c>s produzidos por ambas sejam diretamente comparáveis
/// mesmo com <see cref="Confronto.Id"/> distintos entre as duas gerações
/// independentes.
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

    /// <summary>
    /// Tudo o que precisa sobreviver ao save/load para a continuação ser
    /// exatamente equivalente à execução sem interrupção (BF9-12): o resultado
    /// estrutural, o log completo de eventos (que alimenta as estatísticas
    /// derivadas) e o estado incremental de <see cref="SeasonRecords"/>.
    /// </summary>
    private sealed record ExecucaoCompleta(
        ResultadoTemporada Resultado,
        IReadOnlyList<EventoDePartida> EventosAcumulados,
        SeasonRecords Records);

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

    /// <summary>
    /// Cria um barramento que acumula, para cada <see cref="EventoDePartida"/>:
    /// (1) a contagem por <c>MatchId</c> e (2) o log na ordem cronológica.
    /// Os acumuladores são passados como parâmetro — cada barramento criado
    /// (um por "processo" após cada load) captura o objeto <i>atual</i> do log,
    /// permitindo que a execução interrompida substitua o log pela versão
    /// reconstruída do save sem perder a contagem acumulada (BF9-12).
    /// </summary>
    private static InProcessEventBus CriarNovoEventBus(
        Dictionary<ulong, int> eventosPorMatchId,
        List<EventoDePartida> logAcumulado)
    {
        var eventBus = new InProcessEventBus();
        eventBus.Subscribe<EventoDePartida>(evento =>
        {
            eventosPorMatchId[evento.MatchId] = eventosPorMatchId.GetValueOrDefault(evento.MatchId) + 1;
            logAcumulado.Add(evento);
        });

        return eventBus;
    }

    private static SeasonRecords AcumularRecords(
        SeasonRecords records, IReadOnlyList<RodadaOrquestrador.ResultadoConfronto> resultados)
    {
        // Mesmo fluxo do SeasonLoopOrquestrador.RegistrarPartidaEncerrada: os
        // gols por jogador da partida são derivados do log dela e aplicados ao
        // estado incremental de records (nunca reprocessando partidas
        // anteriores — RN-09).
        foreach (var resultado in resultados)
        {
            var golsPorJogador = EstatisticaAggregator.DerivarEstatisticasJogadores(resultado.Resultado.Eventos, 90)
                .ToDictionary(j => j.Key, j => j.Value.Gols);

            records = records.RegistrarPartida(
                resultado.Confronto.MandanteId,
                resultado.Confronto.VisitanteId,
                resultado.Resultado.PlacarFinal.Mandante,
                resultado.Resultado.PlacarFinal.Visitante,
                golsPorJogador);
        }

        return records;
    }

    private static ExecucaoCompleta CriarExecucaoCompleta(
        ClassificacaoFase classificacaoFase,
        CompetitionConfig config,
        IReadOnlyDictionary<ulong, int> eventosPorMatchId,
        IReadOnlyList<EventoDePartida> logAcumulado,
        SeasonRecords records)
    {
        return new ExecucaoCompleta(
            ExtrairResultado(classificacaoFase, config, eventosPorMatchId),
            logAcumulado.ToList().AsReadOnly(),
            records);
    }

    // ──────────────────────────────
    // Round-trip de log e records (BF9-12).
    // ──────────────────────────────

    private static IReadOnlyList<EventoDePartidaSnapshot> ParaSnapshotsDeEventos(IReadOnlyList<EventoDePartida> eventos)
    {
        return eventos
            .Select(e => new EventoDePartidaSnapshot(
                TimestampTick: e.TimestampTick,
                Tipo: e.Tipo.ToString(),
                AutorId: e.AutorId,
                AlvoId: e.AlvoId,
                ClubeId: e.ClubeId,
                MatchId: e.MatchId,
                PosX: e.PosX,
                PosY: e.PosY,
                Descricao: e.Descricao,
                Metadata: e.Metadata is null
                    ? null
                    : e.Metadata.ToDictionary(kv => kv.Key, kv => kv.Value.ToString() ?? string.Empty)))
            .ToList();
    }

    private static IReadOnlyList<EventoDePartida> ReconstruirEventos(IReadOnlyList<EventoDePartidaSnapshot> snapshots)
    {
        return snapshots
            .Select(s => new EventoDePartida(
                timestampTick: s.TimestampTick,
                tipo: Enum.Parse<TipoEvento>(s.Tipo),
                autorId: s.AutorId,
                alvoId: s.AlvoId,
                clubeId: s.ClubeId,
                posX: s.PosX,
                posY: s.PosY,
                descricao: s.Descricao,
                metadata: s.Metadata is null
                    ? null
                    : s.Metadata.ToDictionary(kv => kv.Key, kv => (object)kv.Value),
                matchId: s.MatchId))
            .ToList();
    }

    private static IReadOnlyList<SequenciaClubeSnapshot> LerSequencias(SeasonRecords records, string nomeCampo)
    {
        var dicionario = (IReadOnlyDictionary<ClubeParticipanteId, int>)typeof(SeasonRecords)
            .GetField(nomeCampo, BindingFlags.NonPublic | BindingFlags.Instance)!
            .GetValue(records)!;

        return dicionario.Select(kv => new SequenciaClubeSnapshot(kv.Key, kv.Value)).ToList();
    }

    private static IReadOnlyList<GolsJogadorSnapshot> LerGolsPorJogador(SeasonRecords records)
    {
        var dicionario = (IReadOnlyDictionary<JogadorId, int>)typeof(SeasonRecords)
            .GetField("_golsPorJogador", BindingFlags.NonPublic | BindingFlags.Instance)!
            .GetValue(records)!;

        return dicionario.Select(kv => new GolsJogadorSnapshot(kv.Key, kv.Value)).ToList();
    }

    private static SeasonRecordsSnapshot ParaSnapshotDeRecords(SeasonRecords records)
    {
        return new SeasonRecordsSnapshot(
            records.MaiorGoleadaDiferenca,
            records.MaiorGoleadaVencedorId,
            records.MaiorGoleadaPerdedorId,
            records.MaiorGoleadaGolsVencedor,
            records.MaiorGoleadaGolsPerdedor,
            records.MaiorSequenciaVitoriasClubeId,
            records.MaiorSequenciaVitorias,
            records.MaiorSequenciaInvencibilidadeClubeId,
            records.MaiorSequenciaInvencibilidade,
            records.ArtilheiroParcialId,
            records.ArtilheiroParcialGols,
            LerSequencias(records, "_sequenciasVitoriasEmAndamento"),
            LerSequencias(records, "_sequenciasInvencibilidadeEmAndamento"),
            LerGolsPorJogador(records));
    }

    private static SeasonRecords ReconstruirRecords(SeasonRecordsSnapshot? snapshot)
    {
        if (snapshot is null)
        {
            return SeasonRecords.Inicial();
        }

        // Contraparte do SeasonRecords.Restaurar — valores planos do save
        // voltam exatamente ao estado incremental pré-save.
        return SeasonRecords.Restaurar(
            snapshot.MaiorGoleadaDiferenca,
            snapshot.MaiorGoleadaVencedorId,
            snapshot.MaiorGoleadaPerdedorId,
            snapshot.MaiorGoleadaGolsVencedor,
            snapshot.MaiorGoleadaGolsPerdedor,
            snapshot.MaiorSequenciaVitoriasClubeId,
            snapshot.MaiorSequenciaVitorias,
            snapshot.MaiorSequenciaInvencibilidadeClubeId,
            snapshot.MaiorSequenciaInvencibilidade,
            snapshot.ArtilheiroParcialId,
            snapshot.ArtilheiroParcialGols,
            snapshot.SequenciasVitoriasEmAndamento.ToDictionary(s => s.ClubeId, s => s.Valor),
            snapshot.SequenciasInvencibilidadeEmAndamento.ToDictionary(s => s.ClubeId, s => s.Valor),
            snapshot.GolsPorJogador.ToDictionary(g => g.JogadorId, g => g.Gols));
    }

    // ──────────────────────────────
    // Execução A — temporada completa sem interrupção.
    // ──────────────────────────────

    private static ExecucaoCompleta ExecutarSemInterrupcao(
        ulong seed, CompetitionConfig config, IReadOnlyList<ClubeParticipante> clubes, bool modoDebug)
    {
        var temporada = new Temporada(seed);
        temporada.AvancarParaEmAndamento();

        var seasonEngine = new RandomEngine((int)seed);
        var fase = CalendarioBrasileiraoGenerator.Gerar(config, clubes, seasonEngine.Derive("Brasileirao"));
        var classificacaoFase = new ClassificacaoFase(fase.Id);

        var clubesDict = clubes.ToDictionary(c => c.Id, c => c);
        var (eventBus, eventosPorMatchId, logAcumulado) = CriarAcumuladores();

        var competitionOrquestrador = CriarCompetitionOrquestrador();
        var records = SeasonRecords.Inicial();

        foreach (var rodada in fase.Rodadas)
        {
            var resultados = competitionOrquestrador.ExecutarRodadaEAtualizarClassificacao(
                rodada, classificacaoFase, clubesDict, seasonEngine, eventBus,
                contextoId: "Brasileirao", modoDebug: modoDebug);
            records = AcumularRecords(records, resultados);
        }

        temporada.Encerrar();

        return CriarExecucaoCompleta(classificacaoFase, config, eventosPorMatchId, logAcumulado, records);
    }

    private static (InProcessEventBus eventBus, Dictionary<ulong, int> eventosPorMatchId, List<EventoDePartida> logAcumulado) CriarAcumuladores()
    {
        var eventosPorMatchId = new Dictionary<ulong, int>();
        var logAcumulado = new List<EventoDePartida>();
        var eventBus = CriarNovoEventBus(eventosPorMatchId, logAcumulado);

        return (eventBus, eventosPorMatchId, logAcumulado);
    }

    // ──────────────────────────────
    // Execução B — interrompida em N pontos: save + load + continuação.
    // ──────────────────────────────

    private static ExecucaoCompleta ExecutarComInterrupcoes(
        ulong seed, CompetitionConfig config, IReadOnlyList<ClubeParticipante> clubes, int numeroDeInterrupcoes, bool modoDebug)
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

        var eventosPorMatchIdAcumulados = new Dictionary<ulong, int>();
        var logAcumulado = new List<EventoDePartida>();
        var eventBus = CriarNovoEventBus(eventosPorMatchIdAcumulados, logAcumulado);
        var recordsAtuais = SeasonRecords.Inicial();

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
                var resultados = competitionOrquestrador.ExecutarRodadaEAtualizarClassificacao(
                    rodada, classificacaoAtual, clubesAtuais.ToDictionary(c => c.Id, c => c), seasonEngine, eventBus,
                    contextoId: "Brasileirao", modoDebug: modoDebug);
                recordsAtuais = AcumularRecords(recordsAtuais, resultados);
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
                // BF9-12: o save agora carrega o log acumulado (snapshots) e os
                // recordes (valores planos).
                SeasonSaveService.Salvar(
                    temporadaAtual, clubesAtuais, new List<Fase> { faseAtual }, new List<ClassificacaoFase> { classificacaoAtual },
                    EstatisticasJogadoresVazias(), EstatisticasClubesVazias(), caminho,
                    confrontosMataMata: null, orquestracao: null,
                    eventosAcumulados: ParaSnapshotsDeEventos(logAcumulado),
                    records: ParaSnapshotDeRecords(recordsAtuais));

                Assert.Equal(SeasonState.EmAndamento, temporadaAtual.Estado);

                var loadResult = SeasonLoadService.Carregar(caminho);

                temporadaAtual = loadResult.Temporada;
                clubesAtuais = loadResult.Clubes;
                faseAtual = loadResult.Fases[0];
                classificacaoAtual = loadResult.Classificacoes[0];

                // BF9-12: simula um NOVO processo após o load — novo barramento
                // compartilhando os mesmos acumuladores de contagem; o log é
                // substituído pela versão reconstruída do save (os eventos
                // pré-save não são republicados, evitando dupla contagem) e os
                // recordes são restaurados do snapshot persistido.
                var eventosRestaurados = ReconstruirEventos(loadResult.EventosAcumulados);
                logAcumulado = new List<EventoDePartida>(eventosRestaurados);
                eventBus = CriarNovoEventBus(eventosPorMatchIdAcumulados, logAcumulado);
                recordsAtuais = ReconstruirRecords(loadResult.Records);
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

        return CriarExecucaoCompleta(classificacaoAtual, config, eventosPorMatchIdAcumulados, logAcumulado, recordsAtuais);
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

    // ──────────────────────────────
    // Asserções.
    // ──────────────────────────────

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

    private static void AssertEstatisticasJogadoresIguais(
        IReadOnlyDictionary<JogadorId, EstatisticaJogador> a,
        IReadOnlyDictionary<JogadorId, EstatisticaJogador> b)
    {
        Assert.Equal(a.Count, b.Count);
        foreach (var (jogadorId, estatisticaA) in a)
        {
            Assert.True(b.TryGetValue(jogadorId, out var estatisticaB), $"Jogador {jogadorId} ausente.");
            Assert.Equal(estatisticaA.Gols, estatisticaB.Gols);
            Assert.Equal(estatisticaA.Assistencias, estatisticaB.Assistencias);
            Assert.Equal(estatisticaA.CartoesAmarelos, estatisticaB.CartoesAmarelos);
            Assert.Equal(estatisticaA.CartoesVermelhos, estatisticaB.CartoesVermelhos);
            Assert.Equal(estatisticaA.FaltasCometidas, estatisticaB.FaltasCometidas);
            Assert.Equal(estatisticaA.FaltasSofridas, estatisticaB.FaltasSofridas);
            Assert.Equal(estatisticaA.MinutosJogados, estatisticaB.MinutosJogados);
        }
    }

    private static void AssertEstatisticasClubesIguais(
        IReadOnlyDictionary<ClubeParticipanteId, EstatisticaClube> a,
        IReadOnlyDictionary<ClubeParticipanteId, EstatisticaClube> b)
    {
        Assert.Equal(a.Count, b.Count);
        foreach (var (clubeId, estatisticaA) in a)
        {
            Assert.True(b.TryGetValue(clubeId, out var estatisticaB), $"Clube {clubeId} ausente.");
            Assert.Equal(estatisticaA.GolsPro, estatisticaB.GolsPro);
            Assert.Equal(estatisticaA.GolsContra, estatisticaB.GolsContra);
            Assert.Equal(estatisticaA.Finalizacoes, estatisticaB.Finalizacoes);
            Assert.Equal(estatisticaA.Escanteios, estatisticaB.Escanteios);
            Assert.Equal(estatisticaA.Faltas, estatisticaB.Faltas);
            Assert.Equal(estatisticaA.PosseTicksAcumulados, estatisticaB.PosseTicksAcumulados);
            Assert.Equal(estatisticaA.PosseAproximadaPercentual, estatisticaB.PosseAproximadaPercentual, 6);
        }
    }

    private static void AssertDicionariosIguais<TKey, TValue>(
        IReadOnlyDictionary<TKey, TValue> a, IReadOnlyDictionary<TKey, TValue> b)
        where TKey : notnull
    {
        Assert.Equal(a.Count, b.Count);
        foreach (var (chave, valor) in a)
        {
            Assert.True(b.TryGetValue(chave, out var valorB), $"Chave '{chave}' ausente.");
            Assert.Equal(valor, valorB);
        }
    }

    /// <summary>
    /// Compara o estado incremental de <see cref="SeasonRecords"/> campo a
    /// campo — propriedades públicas + dicionários privados via reflexão
    /// (nunca <c>Assert.Equal</c> no record struct: a igualdade de record usa
    /// referência nos <see cref="System.Collections.Immutable.ImmutableDictionary{TKey,TValue}"/>,
    /// que são re-criados no round-trip).
    /// </summary>
    private static void AssertRecordsEstadoIgual(SeasonRecords a, SeasonRecords b)
    {
        Assert.Equal(a.MaiorGoleadaDiferenca, b.MaiorGoleadaDiferenca);
        Assert.Equal(a.MaiorGoleadaVencedorId, b.MaiorGoleadaVencedorId);
        Assert.Equal(a.MaiorGoleadaPerdedorId, b.MaiorGoleadaPerdedorId);
        Assert.Equal(a.MaiorGoleadaGolsVencedor, b.MaiorGoleadaGolsVencedor);
        Assert.Equal(a.MaiorGoleadaGolsPerdedor, b.MaiorGoleadaGolsPerdedor);
        Assert.Equal(a.MaiorSequenciaVitoriasClubeId, b.MaiorSequenciaVitoriasClubeId);
        Assert.Equal(a.MaiorSequenciaVitorias, b.MaiorSequenciaVitorias);
        Assert.Equal(a.MaiorSequenciaInvencibilidadeClubeId, b.MaiorSequenciaInvencibilidadeClubeId);
        Assert.Equal(a.MaiorSequenciaInvencibilidade, b.MaiorSequenciaInvencibilidade);
        Assert.Equal(a.ArtilheiroParcialId, b.ArtilheiroParcialId);
        Assert.Equal(a.ArtilheiroParcialGols, b.ArtilheiroParcialGols);

        AssertDicionariosIguais(
            (IReadOnlyDictionary<ClubeParticipanteId, int>)typeof(SeasonRecords)
                .GetField("_sequenciasVitoriasEmAndamento", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(a)!,
            (IReadOnlyDictionary<ClubeParticipanteId, int>)typeof(SeasonRecords)
                .GetField("_sequenciasVitoriasEmAndamento", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(b)!);

        AssertDicionariosIguais(
            (IReadOnlyDictionary<ClubeParticipanteId, int>)typeof(SeasonRecords)
                .GetField("_sequenciasInvencibilidadeEmAndamento", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(a)!,
            (IReadOnlyDictionary<ClubeParticipanteId, int>)typeof(SeasonRecords)
                .GetField("_sequenciasInvencibilidadeEmAndamento", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(b)!);

        AssertDicionariosIguais(
            (IReadOnlyDictionary<JogadorId, int>)typeof(SeasonRecords)
                .GetField("_golsPorJogador", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(a)!,
            (IReadOnlyDictionary<JogadorId, int>)typeof(SeasonRecords)
                .GetField("_golsPorJogador", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(b)!);
    }

    private static void AssertExecucoesIguais(ExecucaoCompleta a, ExecucaoCompleta b)
    {
        AssertResultadosEstruturalmenteIguais(a.Resultado, b.Resultado);

        // BF9-12: as estatísticas derivadas vêm do log acumulado — se o log
        // não sobrevivesse ao save/load, as derivações divergiriam.
        AssertEstatisticasJogadoresIguais(
            EstatisticaAggregator.DerivarEstatisticasJogadores(a.EventosAcumulados, 90),
            EstatisticaAggregator.DerivarEstatisticasJogadores(b.EventosAcumulados, 90));

        AssertEstatisticasClubesIguais(
            EstatisticaAggregator.DerivarEstatisticasClubes(a.EventosAcumulados),
            EstatisticaAggregator.DerivarEstatisticasClubes(b.EventosAcumulados));

        AssertRecordsEstadoIgual(a.Records, b.Records);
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

        var execucaoA = ExecutarSemInterrupcao(seed, config, clubes, modoDebug: false);
        var execucaoB = ExecutarComInterrupcoes(seed, config, clubes, numeroDeInterrupcoes: 1, modoDebug: false);

        AssertExecucoesIguais(execucaoA, execucaoB);
    }

    [Theory]
    [MemberData(nameof(DuasSeedsDistintas))]
    public void SaveLoadContinuacao_MultiplasInterrupcoesNoCalendario_NaoIntroduzDivergenciaAcumulada(ulong seed)
    {
        var clubes = CriarClubesFixtureCompartilhada();
        var config = CriarConfigBrasileirao(clubes.Count);

        var execucaoA = ExecutarSemInterrupcao(seed, config, clubes, modoDebug: false);
        var execucaoB = ExecutarComInterrupcoes(seed, config, clubes, numeroDeInterrupcoes: 2, modoDebug: false);

        AssertExecucoesIguais(execucaoA, execucaoB);
    }

    /// <summary>
    /// BF9-12: com <c>modoDebug: true</c> o log contém eventos com metadata
    /// (ex.: pênaltis — <c>["tipo"]="penalti"</c>, <c>["cobrador"]</c>) que,
    /// achatado em <see cref="EventoDePartidaSnapshot"/> (valores via
    /// <c>ToString()</c>), deve sobreviver ao round-trip de save/load — as
    /// estatísticas derivadas (artilharia, gols pró/contra, posse) e o estado
    /// de <see cref="SeasonRecords"/> continuam idênticos à execução sem
    /// interrupção mesmo com metadata no log.
    /// </summary>
    [Theory]
    [MemberData(nameof(DuasSeedsDistintas))]
    public void SaveLoadContinuacao_ModoDebug_LogComMetadataSobreviveAoRoundTrip(ulong seed)
    {
        var clubes = CriarClubesFixtureCompartilhada();
        var config = CriarConfigBrasileirao(clubes.Count);

        var execucaoA = ExecutarSemInterrupcao(seed, config, clubes, modoDebug: true);
        var execucaoB = ExecutarComInterrupcoes(seed, config, clubes, numeroDeInterrupcoes: 1, modoDebug: true);

        AssertExecucoesIguais(execucaoA, execucaoB);
    }
}
