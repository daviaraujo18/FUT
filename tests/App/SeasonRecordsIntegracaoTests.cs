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
/// Tarefa 9.1 — valida a integração de <see cref="Stats.SeasonRecords"/> ao
/// loop real de temporada (<see cref="SeasonLoopOrquestrador"/>), fechando o
/// gap deixado deliberadamente aberto desde a Sprint 6 (Tarefa 6.3, estrutura
/// testada isoladamente, nunca integrada). Reaproveita 100% o fixture de
/// temporada headless completa já validado em
/// <see cref="SeasonLoopHeadlessCompletoTests"/> (Tarefa 8.5).
/// </summary>
public class SeasonRecordsIntegracaoTests
{
    // ──────────────────────────────
    // Fixture — mesmo padrão de SeasonLoopHeadlessCompletoTests (Tarefa 8.5).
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

    /// <summary>
    /// Resultado de uma execução completa de temporada headless, capturando
    /// não apenas o <see cref="SeasonCalendario"/> produzido, mas também o log
    /// bruto completo de <see cref="EventoDePartida"/> (via
    /// <see cref="EstatisticaAggregator"/> assinado ao <see cref="IEventBus"/>
    /// desde antes do início da temporada) — insumo para a reconstrução
    /// independente usada na comparação estrutural.
    /// </summary>
    private sealed record ExecucaoDeTemporada(
        SeasonCalendario Calendario,
        IReadOnlyList<EventoDePartida> LogCompleto,
        IReadOnlyDictionary<JogadorId, ClubeParticipanteId> JogadorParaClube);

    /// <summary>
    /// Mesmo fluxo de <see cref="ExecutarTemporadaHeadless"/>, mas capturando
    /// o log bruto e completo de <see cref="EventoDePartida"/> da temporada
    /// inteira via um assinante dedicado (lista simples), para permitir a
    /// reconstrução independente exigida pelos critérios de aceite da Tarefa 9.1
    /// (comparação estrutural contra o log agregado de eventos da temporada,
    /// não apenas "SeasonRecords não é nulo").
    /// </summary>
    private static ExecucaoDeTemporada ExecutarTemporadaHeadlessCapturandoLog(int seed)
    {
        var (todosOsParticipantes, pool) = CriarCenarioDraft(12);
        var temporada = new Temporada((ulong)seed);
        var loop = CriarLoop();
        var seasonEngine = new RandomEngine(seed);
        var eventBus = new InProcessEventBus();

        var logCompleto = new List<EventoDePartida>();
        void CapturarEvento(EventoDePartida evento) => logCompleto.Add(evento);
        eventBus.Subscribe<EventoDePartida>(CapturarEvento);

        var usuarioClubeId = todosOsParticipantes[0].Id;

        var draftResult = loop.ExecutarDraft(todosOsParticipantes, temporada, pool, seasonEngine);
        Assert.True(draftResult.IsSuccess);
        var clubesComElenco = draftResult.Value.Clubes;

        loop.ExecutarTeamSetup(clubesComElenco, temporada, usuarioClubeId, headlessTotal: true);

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
        loop.ExecutarTemporadaCompleta(temporada, calendario, torneios, clubesParticipantes, seasonEngine, eventBus);

        eventBus.Unsubscribe<EventoDePartida>(CapturarEvento);

        Assert.Equal(SeasonState.Encerrada, temporada.Estado);
        Assert.True(calendario.TemporadaCompleta);

        // Mapa jogador -> clube participante, construído a partir do elenco
        // pós-draft (única fonte confiável de vínculo clube/jogador
        // disponível para o oráculo de reconstrução: EventoDePartida.ClubeId
        // não é populado pela Match Engine para eventos de gol/finalização —
        // limitação pré-existente do motor, fora do escopo da Tarefa 9.1 —
        // então DerivarEstatisticasClubes não pode ser usado aqui para
        // identificar os clubes/gols de cada partida a partir do log puro).
        var jogadorParaClube = new Dictionary<JogadorId, ClubeParticipanteId>();
        foreach (var participante in clubesComElenco)
        {
            foreach (var jogador in participante.Elenco)
            {
                jogadorParaClube[jogador.Id] = participante.Id;
            }
        }

        return new ExecucaoDeTemporada(calendario, logCompleto, jogadorParaClube);
    }

    /// <summary>
    /// Reconstrói, de forma independente do loop de temporada, a lista de
    /// partidas (dois clubes + placar + gols por jogador) a partir do log
    /// bruto de <see cref="EventoDePartida"/>, agrupando por
    /// <see cref="EventoDePartida.MatchId"/> (ADR-009/L15). Identifica os
    /// clubes de cada partida via o mapa jogador→clube (<paramref name="jogadorParaClube"/>)
    /// aplicado aos autores dos eventos de gol — não via
    /// <see cref="EventoDePartida.ClubeId"/>, que a Match Engine atual não
    /// popula para esses eventos.
    /// </summary>
    private static List<(ClubeParticipanteId ClubeA, ClubeParticipanteId ClubeB, int GolsA, int GolsB, IReadOnlyDictionary<JogadorId, int> GolsPorJogador, long PrimeiroTimestamp)> ReconstruirPartidasDoLog(
        IReadOnlyList<EventoDePartida> logCompleto,
        IReadOnlyDictionary<JogadorId, ClubeParticipanteId> jogadorParaClube)
    {
        var resultado = new List<(ClubeParticipanteId, ClubeParticipanteId, int, int, IReadOnlyDictionary<JogadorId, int>, long)>();

        var partidas = logCompleto.GroupBy(e => e.MatchId);

        foreach (var partida in partidas)
        {
            var eventosDaPartida = partida.ToList();

            var golsPorJogador = EstatisticaAggregator.DerivarEstatisticasJogadores(eventosDaPartida)
                .Where(kv => kv.Value.Gols > 0)
                .ToDictionary(kv => kv.Key, kv => kv.Value.Gols);

            // Clubes da partida: derivados de qualquer jogador (autor ou
            // alvo) que apareça no log da partida, via o mapa jogador→clube
            // pós-draft.
            var clubesDaPartida = eventosDaPartida
                .SelectMany(e => new[] { e.AutorId, e.AlvoId })
                .Where(id => id is not null)
                .Select(id => id!.Value)
                .Distinct()
                .Where(jogadorParaClube.ContainsKey)
                .Select(id => jogadorParaClube[id])
                .Distinct()
                .OrderBy(c => c.Value)
                .ToList();

            if (clubesDaPartida.Count != 2)
            {
                // Partida sem exatamente dois clubes identificáveis (não
                // deveria ocorrer na Match Engine atual) — ignora
                // defensivamente, mesma postura conservadora de outros
                // pontos de agregação já existentes no projeto.
                continue;
            }

            var clubeA = clubesDaPartida[0];
            var clubeB = clubesDaPartida[1];

            // Placar (golsA/golsB): apenas gols de tempo regulamentar/prorrogação
            // contam para o placar da partida — gols convertidos durante a
            // disputa de pênaltis (TipoEvento.Gol emitido após
            // TipoEvento.InicioPenaltis, ver KnockoutRulesHandler) decidem o
            // confronto de mata-mata mas NUNCA incrementam o placar real
            // (MatchController.state.Placar só é incrementado antes da
            // disputa de pênaltis) — mesma fonte usada pela integração real
            // (MatchResult.PlacarFinal). golsPorJogador, por outro lado,
            // mantém TODOS os gols (inclusive de pênaltis), pois é exatamente
            // o que a integração real também acumula para o artilheiro
            // parcial (EstatisticaAggregator.DerivarEstatisticasJogadores
            // sobre o log completo da partida, sem filtrar a disputa de
            // pênaltis).
            var inicioPenaltisTick = eventosDaPartida
                .Where(e => e.Tipo == TipoEvento.InicioPenaltis)
                .Select(e => e.TimestampTick)
                .DefaultIfEmpty(long.MaxValue)
                .Min();

            var golsDeTempoRegulamentar = eventosDaPartida
                .Where(e => e.Tipo == TipoEvento.Gol && e.TimestampTick < inicioPenaltisTick && e.AutorId is not null)
                .ToList();

            int golsA = golsDeTempoRegulamentar
                .Count(e => jogadorParaClube.TryGetValue(e.AutorId!.Value, out var c) && c.Equals(clubeA));
            int golsB = golsDeTempoRegulamentar
                .Count(e => jogadorParaClube.TryGetValue(e.AutorId!.Value, out var c) && c.Equals(clubeB));

            var primeiroTimestamp = eventosDaPartida.Min(e => e.TimestampTick);

            resultado.Add((clubeA, clubeB, golsA, golsB, golsPorJogador, primeiroTimestamp));
        }

        return resultado;
    }

    private static void AssertGoleadaConsistenteComPartidas(
        SeasonRecords records,
        IReadOnlyList<(ClubeParticipanteId ClubeA, ClubeParticipanteId ClubeB, int GolsA, int GolsB, IReadOnlyDictionary<JogadorId, int> GolsPorJogador, long PrimeiroTimestamp)> partidas)
    {
        var maxDiferenca = partidas.Max(p => Math.Abs(p.GolsA - p.GolsB));
        Assert.Equal(maxDiferenca, records.MaiorGoleadaDiferenca);

        if (maxDiferenca <= 0)
            return;

        Assert.NotNull(records.MaiorGoleadaVencedorId);
        Assert.NotNull(records.MaiorGoleadaPerdedorId);

        // Em caso de empate no valor máximo de diferença entre múltiplas
        // partidas do conjunto, SeasonRecords.RegistrarPartida mantém o
        // primeiro a alcançar o valor (comportamento documentado — condição
        // "<=" estrita em AtualizarMaiorGoleada, Sprint 6) — o "quem" exato
        // depende da ordem de processamento, mas o vencedor/perdedor
        // reportados devem sempre corresponder a ALGUMA partida real do
        // conjunto com a diferença máxima.
        var correspondeAlgumaPartida = partidas.Any(p =>
            Math.Abs(p.GolsA - p.GolsB) == maxDiferenca &&
            ((p.ClubeA.Equals(records.MaiorGoleadaVencedorId!.Value) && p.ClubeB.Equals(records.MaiorGoleadaPerdedorId!.Value)
                && p.GolsA == records.MaiorGoleadaGolsVencedor && p.GolsB == records.MaiorGoleadaGolsPerdedor) ||
             (p.ClubeB.Equals(records.MaiorGoleadaVencedorId!.Value) && p.ClubeA.Equals(records.MaiorGoleadaPerdedorId!.Value)
                && p.GolsB == records.MaiorGoleadaGolsVencedor && p.GolsA == records.MaiorGoleadaGolsPerdedor)));

        Assert.True(correspondeAlgumaPartida,
            "MaiorGoleadaVencedorId/PerdedorId reportados devem corresponder a alguma partida do conjunto com a diferença máxima.");
    }

    private static void AssertArtilheiroConsistenteComPartidas(
        SeasonRecords records,
        IReadOnlyList<(ClubeParticipanteId ClubeA, ClubeParticipanteId ClubeB, int GolsA, int GolsB, IReadOnlyDictionary<JogadorId, int> GolsPorJogador, long PrimeiroTimestamp)> partidas)
    {
        var golsPorJogadorTotal = new Dictionary<JogadorId, int>();
        foreach (var partida in partidas)
        {
            foreach (var (jogadorId, gols) in partida.GolsPorJogador)
            {
                golsPorJogadorTotal[jogadorId] = golsPorJogadorTotal.GetValueOrDefault(jogadorId) + gols;
            }
        }

        if (golsPorJogadorTotal.Count == 0)
        {
            Assert.Equal(0, records.ArtilheiroParcialGols);
            return;
        }

        var maxGols = golsPorJogadorTotal.Values.Max();
        Assert.Equal(maxGols, records.ArtilheiroParcialGols);
        Assert.NotNull(records.ArtilheiroParcialId);
        Assert.Equal(maxGols, golsPorJogadorTotal.GetValueOrDefault(records.ArtilheiroParcialId!.Value));
    }

    /// <summary>
    /// Reconstrói, de forma inteiramente independente do loop de temporada
    /// (nenhum estado além do log bruto de <see cref="EventoDePartida"/>), o
    /// <see cref="Stats.SeasonRecords"/> final esperado: agrupa o log por
    /// <see cref="EventoDePartida.MatchId"/> (ADR-009/L15), deriva gols por
    /// clube/jogador de cada partida via <see cref="EstatisticaAggregator"/>
    /// (mesma API pública usada pela integração real), e aplica
    /// <see cref="Stats.SeasonRecords.RegistrarPartida"/> partida a partida —
    /// exatamente o mesmo algoritmo usado por
    /// <c>SeasonLoopOrquestrador.RegistrarPartidaEmSeasonRecords</c>, porém
    /// reimplementado aqui de forma independente, sobre o log capturado
    /// externamente, para servir de oráculo de comparação estrutural.
    /// </summary>
    private static SeasonRecords ReconstruirSeasonRecordsDoLog(
        IReadOnlyList<EventoDePartida> logCompleto,
        IReadOnlyDictionary<JogadorId, ClubeParticipanteId> jogadorParaClube)
    {
        var records = SeasonRecords.Inicial();

        var partidas = ReconstruirPartidasDoLog(logCompleto, jogadorParaClube)
            .OrderBy(p => p.PrimeiroTimestamp) // ordem de ocorrência dentro do log capturado
            .ToList();

        foreach (var partida in partidas)
        {
            records = records.RegistrarPartida(partida.ClubeA, partida.ClubeB, partida.GolsA, partida.GolsB, partida.GolsPorJogador);
        }

        return records;
    }

    [Fact]
    public void ExecutarTemporadaHeadless_SeasonRecordsFinal_EstruturalmenteConsistenteComLogAgregadoDaTemporada()
    {
        var execucao = ExecutarTemporadaHeadlessCapturandoLog(seed: 4242);

        Assert.NotEmpty(execucao.LogCompleto);

        var recordsEsperado = ReconstruirSeasonRecordsDoLog(execucao.LogCompleto, execucao.JogadorParaClube);
        var recordsReal = execucao.Calendario.Records;

        Assert.Equal(recordsEsperado.MaiorGoleadaDiferenca, recordsReal.MaiorGoleadaDiferenca);
        Assert.Equal(recordsEsperado.MaiorGoleadaVencedorId, recordsReal.MaiorGoleadaVencedorId);
        Assert.Equal(recordsEsperado.MaiorGoleadaPerdedorId, recordsReal.MaiorGoleadaPerdedorId);
        Assert.Equal(recordsEsperado.MaiorGoleadaGolsVencedor, recordsReal.MaiorGoleadaGolsVencedor);
        Assert.Equal(recordsEsperado.MaiorGoleadaGolsPerdedor, recordsReal.MaiorGoleadaGolsPerdedor);

        Assert.Equal(recordsEsperado.MaiorSequenciaVitoriasClubeId, recordsReal.MaiorSequenciaVitoriasClubeId);
        Assert.Equal(recordsEsperado.MaiorSequenciaVitorias, recordsReal.MaiorSequenciaVitorias);
        Assert.Equal(recordsEsperado.MaiorSequenciaInvencibilidadeClubeId, recordsReal.MaiorSequenciaInvencibilidadeClubeId);
        Assert.Equal(recordsEsperado.MaiorSequenciaInvencibilidade, recordsReal.MaiorSequenciaInvencibilidade);

        Assert.Equal(recordsEsperado.ArtilheiroParcialId, recordsReal.ArtilheiroParcialId);
        Assert.Equal(recordsEsperado.ArtilheiroParcialGols, recordsReal.ArtilheiroParcialGols);

        // Sanidade adicional: SeasonRecords real não é uma estrutura vazia —
        // ao menos um recorde de goleada foi registrado (a temporada headless
        // sempre produz gols em ao menos uma partida dos três torneios).
        Assert.True(recordsReal.MaiorGoleadaDiferenca >= 0);
        Assert.NotNull(recordsReal.MaiorGoleadaVencedorId);
    }

    [Fact]
    public void ExecutarTemporadaHeadless_ArtilheiroParcial_BateComSomaManualDeGolsPorJogadorNoLogInteiro()
    {
        var execucao = ExecutarTemporadaHeadlessCapturandoLog(seed: 777);

        var golsPorJogadorNoLogInteiro = new Dictionary<JogadorId, int>();
        foreach (var evento in execucao.LogCompleto)
        {
            if (evento.Tipo != TipoEvento.Gol || evento.AutorId is not { } autorId)
                continue;

            golsPorJogadorNoLogInteiro[autorId] = golsPorJogadorNoLogInteiro.GetValueOrDefault(autorId) + 1;
        }

        if (golsPorJogadorNoLogInteiro.Count == 0)
        {
            // Cenário raro (nenhum gol na temporada inteira, calibração de
            // probabilidade) — nada a comparar; o teste de consistência
            // estrutural acima já cobre este caso.
            return;
        }

        var artilheiroEsperadoId = golsPorJogadorNoLogInteiro
            .OrderByDescending(kv => kv.Value)
            .ThenBy(kv => kv.Key.Value)
            .First().Key;
        var artilheiroEsperadoGols = golsPorJogadorNoLogInteiro[artilheiroEsperadoId];

        Assert.Equal(artilheiroEsperadoGols, execucao.Calendario.Records.ArtilheiroParcialGols);

        // Em caso de empate no topo, o vencedor registrado por SeasonRecords
        // (primeiro a atingir o valor mais alto durante a acumulação
        // incremental) é um dos jogadores empatados no topo — nunca um
        // jogador com menos gols.
        Assert.Equal(
            artilheiroEsperadoGols,
            golsPorJogadorNoLogInteiro.GetValueOrDefault(execucao.Calendario.Records.ArtilheiroParcialId!.Value));
    }

    /// <summary>
    /// Idempotência de conjunto (critério de aceite da Tarefa 9.1): reprocessar
    /// o mesmo conjunto de partidas em ordem diferente não altera o resultado
    /// final de <see cref="Stats.SeasonRecords"/>. Escopo desta validação:
    /// um subconjunto de partidas em que nenhum clube se repete entre elas —
    /// condição suficiente e necessária para que a comparação seja
    /// genuinamente order-independent também nos campos de sequência
    /// (<see cref="SeasonRecords.MaiorSequenciaVitorias"/>/
    /// <see cref="SeasonRecords.MaiorSequenciaInvencibilidade"/>), que por
    /// natureza dependem da ordem cronológica quando o mesmo clube disputa
    /// múltiplas partidas (a métrica é, por definição, sobre partidas
    /// *consecutivas* de um mesmo clube). Para os campos de goleada e
    /// artilheiro (operações de máximo/soma), a comutatividade vale
    /// incondicionalmente para qualquer conjunto, com ou sem repetição de
    /// clube — validado à parte, sem essa restrição, no segundo Assert deste
    /// teste.
    /// </summary>
    [Fact]
    public void RegistrarPartida_MesmoConjuntoDePartidasSemClubeRepetido_OrdemDiferenteProduzResultadoIdentico()
    {
        var execucao = ExecutarTemporadaHeadlessCapturandoLog(seed: 909090);

        var partidas = ReconstruirPartidasDoLog(execucao.LogCompleto, execucao.JogadorParaClube);

        // Filtra para um subconjunto sem clube repetido — cada clube aparece
        // em, no máximo, uma partida do subconjunto (condição necessária para
        // idempotência de ordem também nos campos de sequência, ver docstring).
        var clubesJaUsados = new HashSet<ClubeParticipanteId>();
        var subconjuntoSemRepeticao = new List<(ClubeParticipanteId ClubeA, ClubeParticipanteId ClubeB, int GolsA, int GolsB, IReadOnlyDictionary<JogadorId, int> GolsPorJogador, long PrimeiroTimestamp)>();

        foreach (var partida in partidas)
        {
            if (clubesJaUsados.Contains(partida.ClubeA) || clubesJaUsados.Contains(partida.ClubeB))
                continue;

            clubesJaUsados.Add(partida.ClubeA);
            clubesJaUsados.Add(partida.ClubeB);
            subconjuntoSemRepeticao.Add(partida);
        }

        Assert.True(subconjuntoSemRepeticao.Count >= 2, "Fixture precisa produzir ao menos 2 partidas sem clube repetido para validar idempotência de ordem.");

        SeasonRecords AplicarNaOrdem(IEnumerable<(ClubeParticipanteId ClubeA, ClubeParticipanteId ClubeB, int GolsA, int GolsB, IReadOnlyDictionary<JogadorId, int> GolsPorJogador, long PrimeiroTimestamp)> ordem)
        {
            var records = SeasonRecords.Inicial();
            foreach (var partida in ordem)
            {
                records = records.RegistrarPartida(partida.ClubeA, partida.ClubeB, partida.GolsA, partida.GolsB, partida.GolsPorJogador);
            }
            return records;
        }

        var recordsOrdemOriginal = AplicarNaOrdem(subconjuntoSemRepeticao);
        var recordsOrdemInvertida = AplicarNaOrdem(subconjuntoSemRepeticao.AsEnumerable().Reverse());
        var recordsOrdemEmbaralhada = AplicarNaOrdem(
            subconjuntoSemRepeticao.OrderBy(p => p.ClubeA.Value).ThenBy(p => p.ClubeB.Value));

        // Idempotência de conjunto: os valores numéricos de máximo/soma são
        // idênticos independentemente da ordem de processamento — nunca o
        // "quem" exato quando há empate no valor máximo entre partidas do
        // conjunto (SeasonRecords.RegistrarPartida mantém o primeiro a
        // alcançar o valor em empates, comportamento documentado da Sprint 6,
        // inerentemente dependente da ordem quando o empate existe — ver
        // AssertGoleadaConsistenteComPartidas/AssertArtilheiroConsistenteComPartidas
        // abaixo para a validação estrutural do "quem").
        Assert.Equal(recordsOrdemOriginal.MaiorGoleadaDiferenca, recordsOrdemInvertida.MaiorGoleadaDiferenca);
        Assert.Equal(recordsOrdemOriginal.MaiorGoleadaGolsVencedor, recordsOrdemInvertida.MaiorGoleadaGolsVencedor);
        Assert.Equal(recordsOrdemOriginal.MaiorGoleadaGolsPerdedor, recordsOrdemInvertida.MaiorGoleadaGolsPerdedor);
        Assert.Equal(recordsOrdemOriginal.MaiorSequenciaVitorias, recordsOrdemInvertida.MaiorSequenciaVitorias);
        Assert.Equal(recordsOrdemOriginal.MaiorSequenciaInvencibilidade, recordsOrdemInvertida.MaiorSequenciaInvencibilidade);
        Assert.Equal(recordsOrdemOriginal.ArtilheiroParcialGols, recordsOrdemInvertida.ArtilheiroParcialGols);

        Assert.Equal(recordsOrdemOriginal.MaiorGoleadaDiferenca, recordsOrdemEmbaralhada.MaiorGoleadaDiferenca);
        Assert.Equal(recordsOrdemOriginal.MaiorGoleadaGolsVencedor, recordsOrdemEmbaralhada.MaiorGoleadaGolsVencedor);
        Assert.Equal(recordsOrdemOriginal.MaiorGoleadaGolsPerdedor, recordsOrdemEmbaralhada.MaiorGoleadaGolsPerdedor);
        Assert.Equal(recordsOrdemOriginal.MaiorSequenciaVitorias, recordsOrdemEmbaralhada.MaiorSequenciaVitorias);
        Assert.Equal(recordsOrdemOriginal.MaiorSequenciaInvencibilidade, recordsOrdemEmbaralhada.MaiorSequenciaInvencibilidade);
        Assert.Equal(recordsOrdemOriginal.ArtilheiroParcialGols, recordsOrdemEmbaralhada.ArtilheiroParcialGols);

        // Consistência estrutural do "quem" reportado (nunca um vencedor ou
        // artilheiro inventado, fora do conjunto de partidas processado) em
        // cada uma das três ordens.
        AssertGoleadaConsistenteComPartidas(recordsOrdemOriginal, subconjuntoSemRepeticao);
        AssertGoleadaConsistenteComPartidas(recordsOrdemInvertida, subconjuntoSemRepeticao);
        AssertGoleadaConsistenteComPartidas(recordsOrdemEmbaralhada, subconjuntoSemRepeticao);

        AssertArtilheiroConsistenteComPartidas(recordsOrdemOriginal, subconjuntoSemRepeticao);
        AssertArtilheiroConsistenteComPartidas(recordsOrdemInvertida, subconjuntoSemRepeticao);
        AssertArtilheiroConsistenteComPartidas(recordsOrdemEmbaralhada, subconjuntoSemRepeticao);
    }

    /// <summary>
    /// Complemento ao teste acima: para os campos de goleada e artilheiro
    /// (operações de máximo/soma, incondicionalmente comutativas), a
    /// idempotência de ordem vale mesmo com clubes repetidos — usa o
    /// conjunto COMPLETO de partidas da temporada (não apenas o subconjunto
    /// sem repetição).
    /// </summary>
    [Fact]
    public void RegistrarPartida_ConjuntoCompletoDaTemporada_OrdemDiferenteMantemGoleadaEArtilheiroIdenticos()
    {
        var execucao = ExecutarTemporadaHeadlessCapturandoLog(seed: 13579);

        var partidas = ReconstruirPartidasDoLog(execucao.LogCompleto, execucao.JogadorParaClube);

        Assert.NotEmpty(partidas);

        SeasonRecords AplicarNaOrdem(IEnumerable<(ClubeParticipanteId ClubeA, ClubeParticipanteId ClubeB, int GolsA, int GolsB, IReadOnlyDictionary<JogadorId, int> GolsPorJogador, long PrimeiroTimestamp)> ordem)
        {
            var records = SeasonRecords.Inicial();
            foreach (var partida in ordem)
            {
                records = records.RegistrarPartida(partida.ClubeA, partida.ClubeB, partida.GolsA, partida.GolsB, partida.GolsPorJogador);
            }
            return records;
        }

        var recordsOrdemOriginal = AplicarNaOrdem(partidas);
        var recordsOrdemInvertida = AplicarNaOrdem(partidas.AsEnumerable().Reverse());

        // Valores numéricos de máximo/soma são idênticos independentemente da
        // ordem — o "quem" exato em caso de empate no valor máximo (comum
        // neste conjunto completo, com repetição de clubes) é validado à
        // parte, estruturalmente, por AssertGoleadaConsistenteComPartidas/
        // AssertArtilheiroConsistenteComPartidas (mesmo racional do teste
        // acima).
        Assert.Equal(recordsOrdemOriginal.MaiorGoleadaDiferenca, recordsOrdemInvertida.MaiorGoleadaDiferenca);
        Assert.Equal(recordsOrdemOriginal.MaiorGoleadaGolsVencedor, recordsOrdemInvertida.MaiorGoleadaGolsVencedor);
        Assert.Equal(recordsOrdemOriginal.MaiorGoleadaGolsPerdedor, recordsOrdemInvertida.MaiorGoleadaGolsPerdedor);
        Assert.Equal(recordsOrdemOriginal.ArtilheiroParcialGols, recordsOrdemInvertida.ArtilheiroParcialGols);

        AssertGoleadaConsistenteComPartidas(recordsOrdemOriginal, partidas);
        AssertGoleadaConsistenteComPartidas(recordsOrdemInvertida, partidas);
        AssertArtilheiroConsistenteComPartidas(recordsOrdemOriginal, partidas);
        AssertArtilheiroConsistenteComPartidas(recordsOrdemInvertida, partidas);
    }
}
