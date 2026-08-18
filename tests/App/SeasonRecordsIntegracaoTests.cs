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
/// Tarefa 9.1 — valida, em temporada headless completa (mesma fixture
/// reduzida de <c>SeasonLoopDeterminismoTests</c>, Tarefa 8.4: 12 clubes, 3
/// torneios de 4), que os <see cref="SeasonCalendario.Records"/> produzidos
/// pelo <see cref="SeasonLoopOrquestrador"/> são consistentes com o log de
/// eventos agregado — comparação estrutural, não apenas "não nulo":
///
/// (1) volume: o número de partidas efetivamente jogadas (agrupadas por
///     <c>MatchId</c> no log — L15/ADR-009) coincide com os confrontos do
///     calendário + partidas de desempate de mata-mata;
/// (2) artilheiro parcial: derivação exata via
///     <see cref="EstatisticaAggregator.DerivarEstatisticasJogadores"/>
///     segmentada por <c>MatchId</c> sobre o log acumulado — a mesma
///     L15/ADR-009 usada pelo loop (se o loop somasse o log inteiro, os gols
///     de jogadores de partidas diferentes seriam atribuídos ao mesmo jogador
///     e o artilheiro explodiria — o teste pegaria a violação);
/// (3) maior goleada: o acumulado do loop cobre, no mínimo, a maior goleada
///     observável nos placares exatos dos confrontos do calendário (partidas
///     de desempate de mata-mata não são observáveis no calendário — apenas o
///     classificado é persistido — então sua contribuição é coberta por (1),
///     (2) e (4));
/// (4) idempotência/determinismo: reprocessar a mesma temporada (mesmo seed)
///     produz exatamente os mesmos records ("reprocessar as mesmas partidas
///     não altera o resultado final"), e seeds diferentes produzem ao menos
///     uma divergência (controle negativo, mesmo padrão de
///     <c>SeasonLoopDeterminismoTests</c>, Tarefa 8.6).
/// </summary>
public class SeasonRecordsIntegracaoTests
{
    // ──────────────────────────────
    // Fixture — mesmo padrão de SeasonLoopDeterminismoTests (Tarefa 8.4).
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

    public static IEnumerable<object[]> TresSeedsVariadas()
    {
        yield return new object[] { 111 };
        yield return new object[] { 222 };
        yield return new object[] { 333 };
    }

    /// <summary>
    /// Projeção do estado público e semântico de <see cref="SeasonRecords"/>
    /// para comparação estrutural. Não se compara <see cref="SeasonRecords"/>
    /// diretamente: por ser um <c>record struct</c> com campos privados do
    /// tipo <see cref="System.Collections.Immutable.ImmutableDictionary{TKey,TValue}"/>,
    /// a igualdade gerada compara esses dicionários por referência — duas
    /// execuções válidas com o mesmo conteúdo semântico seriam consideradas
    /// diferentes. A projeção compara exatamente o que a tarefa expõe como
    /// "resultado final": goleada, sequências e artilheiro.
    /// </summary>
    private static (
        int MaiorGoleadaDiferenca,
        ClubeParticipanteId? MaiorGoleadaVencedorId,
        ClubeParticipanteId? MaiorGoleadaPerdedorId,
        int MaiorGoleadaGolsVencedor,
        int MaiorGoleadaGolsPerdedor,
        ClubeParticipanteId? MaiorSequenciaVitoriasClubeId,
        int MaiorSequenciaVitorias,
        ClubeParticipanteId? MaiorSequenciaInvencibilidadeClubeId,
        int MaiorSequenciaInvencibilidade,
        JogadorId? ArtilheiroParcialId,
        int ArtilheiroParcialGols) ProjetarRecords(SeasonRecords records) => (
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
            records.ArtilheiroParcialGols);

    /// <summary>
    /// Executa a temporada headless completa e devolve o calendário (com os
    /// records), o log agregado de eventos (assinante de vida longa — L15) e
    /// os inventários observáveis de partidas: confrontos "normais" do
    /// calendário (placar exato persistido) e confrontos de mata-mata
    /// resolvidos por desempate (apenas o classificado é persistido).
    /// </summary>
    private static (SeasonCalendario Calendario, List<EventoDePartida> Log,
        List<Confronto> ConfrontosNormais, List<ConfrontoMataMata> Desempates) ExecutarTemporada(
            int seedMestre,
            TorneiosParticipantes torneios,
            IReadOnlyDictionary<ClubeParticipanteId, ClubeParticipante> clubesParticipantes)
    {
        var temporada = new Temporada((ulong)seedMestre);
        temporada.AvancarParaEmAndamento();

        var loop = CriarLoop();
        var seasonEngine = new RandomEngine(seedMestre);
        var calendario = loop.GerarCalendario(temporada, torneios, seasonEngine);

        // Tarefa 9.4 (CA1): agregador da temporada assinado ao bus desde
        // antes do início do loop — acumula 100% reaproveitando o
        // EstatisticaAggregator da Sprint 6 (RN-09) o log de todas as
        // partidas, e o loop consome exatamente esta mesma acumulação (sem
        // duplicá-la). O log observável do teste é o snapshot read-only
        // exposto pelo agregador (L15/ADR-009).
        var agregadorEstatisticas = new EstatisticaAggregator();
        var eventBus = new InProcessEventBus();
        agregadorEstatisticas.Subscribe(eventBus);

        loop.ExecutarTemporadaCompleta(temporada, calendario, torneios, clubesParticipantes, seasonEngine, eventBus, agregadorEstatisticas, new FutSimulator.Debug.DebugInspector());

        var log = agregadorEstatisticas.EventosAcumulados.ToList();

        var confrontosNormais = calendario.Brasileirao.Rodadas.SelectMany(r => r.Confrontos)
            .Concat(calendario.FasesCopaDoBrasil.SelectMany(f => f.Rodadas).SelectMany(r => r.Confrontos))
            .Concat(calendario.LibertadoresGrupos.Rodadas.SelectMany(r => r.Confrontos))
            .Concat(calendario.FasesMataMataLibertadores.SelectMany(f => f.Rodadas).SelectMany(r => r.Confrontos))
            .ToList();

        var desempates = calendario.ObterTodosOsConfrontosMataMata()
            .Where(c => c.ClassificadoPorDesempate is not null)
            .ToList();

        return (calendario, log, confrontosNormais, desempates);
    }

    // ──────────────────────────────
    // Tarefa 9.1 — consistência estrutural com o log de eventos agregado.
    // ──────────────────────────────

    [Theory]
    [MemberData(nameof(TresSeedsVariadas))]
    public void ExecutarTemporadaCompleta_RecordsConsistentesComLogDeEventosAgregado(int seedMestre)
    {
        var (torneios, clubesParticipantes) = CriarFixtureTresTorneios();
        var (calendario, log, confrontosNormais, desempates) = ExecutarTemporada(seedMestre, torneios, clubesParticipantes);

        // (1) Volume: cada partida jogada (normal + desempate de mata-mata)
        // aparece exatamente uma vez no log, identificada pelo seu MatchId
        // (ADR-009) — se o loop pulasse, repetisse ou não registrasse alguma
        // partida, a contagem divergiria.
        var numeroDePartidasJogadas = log.GroupBy(e => e.MatchId).Count();
        Assert.Equal(confrontosNormais.Count + desempates.Count, numeroDePartidasJogadas);

        // (2) Artilheiro parcial: derivação exata a partir do log segmentado
        // por MatchId (L15/ADR-009) — nunca do log inteiro. A soma, por
        // jogador, dos gols de cada partida (via DerivarEstatisticasJogadores
        // por MatchId) é o artilheiro esperado; o artilheiro dos records deve
        // ter exatamente essa contagem.
        var golsTotaisPorJogador = new Dictionary<JogadorId, int>();
        foreach (var grupo in log.GroupBy(e => e.MatchId))
        {
            foreach (var (jogadorId, estatistica) in EstatisticaAggregator.DerivarEstatisticasJogadores(grupo.ToList()))
            {
                golsTotaisPorJogador[jogadorId] = golsTotaisPorJogador.GetValueOrDefault(jogadorId) + estatistica.Gols;
            }
        }

        int golsDoArtilheiroEsperado = golsTotaisPorJogador.Values.DefaultIfEmpty(0).Max();
        Assert.Equal(golsDoArtilheiroEsperado, calendario.Records.ArtilheiroParcialGols);

        if (golsDoArtilheiroEsperado > 0)
        {
            var artilheiroDosRecords = calendario.Records.ArtilheiroParcialId;
            Assert.NotNull(artilheiroDosRecords);
            Assert.True(
                golsTotaisPorJogador[artilheiroDosRecords!.Value] == golsDoArtilheiroEsperado,
                "O artilheiro apontado pelos records deve ter exatamente a maior contagem de gols do log.");
        }
        else
        {
            Assert.Null(calendario.Records.ArtilheiroParcialId);
        }

        // (3) Maior goleada: o acumulado do loop cobre, no mínimo, a maior
        // goleada observável nos placares exatos dos confrontos do calendário
        // (partidas de desempate só podem adicionar goleadas maiores — nunca
        // menores). Se o loop deixasse de registrar alguma partida normal
        // relevante, esta fronteira seria violada.
        int maiorGoleadaDoCalendario = confrontosNormais
            .Select(c => Math.Abs(c.Placar!.Value.Mandante - c.Placar!.Value.Visitante))
            .DefaultIfEmpty(0)
            .Max();
        Assert.True(
            calendario.Records.MaiorGoleadaDiferenca >= maiorGoleadaDoCalendario,
            $"MaiorGoleadaDiferenca={calendario.Records.MaiorGoleadaDiferenca} não cobre o calendário ({maiorGoleadaDoCalendario}).");

        // Os records não são a estrutura vazia: houve acumulação real de
        // partidas encerradas (não é "apenas não nulo" — é consistência com
        // conteúdo derivado do log acima).
        Assert.True(
            calendario.Records.MaiorGoleadaDiferenca > 0
            || calendario.Records.MaiorSequenciaVitorias > 0
            || calendario.Records.MaiorSequenciaInvencibilidade > 0
            || calendario.Records.ArtilheiroParcialGols > 0,
            "Os records deveriam refletir partidas encerradas reais (estado não vazio).");
    }

    // ──────────────────────────────
    // Tarefa 9.1 — idempotência: reprocessar a mesma temporada não altera os
    // records; seeds diferentes divergem (controle negativo).
    // ──────────────────────────────

    [Theory]
    [MemberData(nameof(TresSeedsVariadas))]
    public void ExecutarTemporadaCompleta_MesmoSeed_ReprocessamentoProduzMesmosRecords(int seedMestre)
    {
        var (torneios, clubesParticipantes) = CriarFixtureTresTorneios();

        var execucao1 = ExecutarTemporada(seedMestre, torneios, clubesParticipantes);
        var execucao2 = ExecutarTemporada(seedMestre, torneios, clubesParticipantes);

        // Reprocessar as mesmas partidas (mesmo seed mestre, RN-30) produz
        // exatamente os mesmos records — cada execução parte de um
        // SeasonCalendario novo (Records = Inicial) e acumula partida a
        // partida; qualquer acúmulo residual entre execuções divergiria.
        // Comparação via projeção semântica (ver ProjetarRecords).
        Assert.True(
            execucao1.Calendario.Records.MaiorGoleadaDiferenca > 0
            || execucao1.Calendario.Records.MaiorSequenciaVitorias > 0
            || execucao1.Calendario.Records.MaiorSequenciaInvencibilidade > 0
            || execucao1.Calendario.Records.ArtilheiroParcialGols > 0,
            "Os records deveriam refletir partidas encerradas reais (estado não vazio).");
        Assert.Equal(ProjetarRecords(execucao1.Calendario.Records), ProjetarRecords(execucao2.Calendario.Records));
    }

    [Fact]
    public void ExecutarTemporadaCompleta_SeedsDiferentes_ProduzemRecordsDivergentes()
    {
        var (torneios, clubesParticipantes) = CriarFixtureTresTorneios();

        var records = new[] { 111, 222, 333 }
            .Select(seed => ExecutarTemporada(seed, torneios, clubesParticipantes).Calendario.Records)
            .ToList();

        // Controle negativo (mesmo padrão de SeasonLoopDeterminismoTests):
        // nem todos os records são idênticos entre seeds diferentes — prova
        // que a comparação acima exerce conteúdo distinto (goleadas,
        // sequências, artilheiro reais), não apenas a mesma estrutura
        // vazia/constante. Comparação via projeção semântica (ver
        // ProjetarRecords) — a igualdade de <c>record struct</c> compararia
        // dicionários privados por referência e mascararia a semântica.
        Assert.True(
            records.Select(ProjetarRecords).Distinct().Count() > 1,
            "Seeds diferentes deveriam produzir ao menos uma divergência estrutural nos records.");
    }
}
