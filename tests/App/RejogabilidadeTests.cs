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
/// Tarefa 9.11 — Loop de Rejogabilidade: Nova Temporada Após Encerramento
/// (RF-01). Valida que <see cref="SeasonLoopOrquestrador.IniciarNovaTemporada"/>
/// inicia uma nova temporada completa (Draft → Team Setup → Calendário/Rodadas
/// → Encerramento) após o encerramento da anterior, reaproveitando 100% do
/// fluxo da Sprint 8 sem duplicar lógica de inicialização (CA1), com estado
/// 100% fresco por execução — nova <see cref="Temporada"/>, novo motor, novo
/// bus, novos acumuladores (<see cref="EstatisticaAggregator"/> e
/// <c>DebugInspector</c>) e novos <see cref="ClubeParticipante"/>s — sem
/// nenhum vazamento de estado entre as execuções (CA2), produzindo resumos de
/// temporada independentes para seeds diferentes (CA3).
/// </summary>
public class RejogabilidadeTests
{
    // ──────────────────────────────
    // Fixture — mesmo padrão de SeasonLoopHeadlessCompletoTests (Tarefa 8.5),
    // mas expondo os clubes base e o pool de jogadores do mundo para o
    // IniciarNovaTemporada criar instâncias novas a cada chamada (CA1/CA2).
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
    /// Mundo base reutilizável entre temporadas: 12 clubes (4 por torneio, sem
    /// sobreposição) e um pool global de jogadores suficiente para o Draft
    /// global (Sprint 2) preencher 20 jogadores por clube. Os
    /// <see cref="ClubeParticipante"/>s propriamente ditos NUNCA vêm deste
    /// fixture — são criados novos pelo <see cref="SeasonLoopOrquestrador.IniciarNovaTemporada"/>
    /// a cada execução (CA1/CA2: elenco de um participante só se preenche uma vez).
    /// </summary>
    private static (IReadOnlyList<Clube> ClubesBase, IReadOnlyList<Jogador> Jogadores) CriarMundoParaDraft(int numeroDeClubes)
    {
        var clubes = Enumerable.Range(0, numeroDeClubes)
            .Select(i => CriarClube($"c{i:D3}", $"Clube {i}"))
            .ToList();

        var jogadores = new List<Jogador>();
        int jogadorIdx = 0;
        foreach (Posicao pos in Enum.GetValues<Posicao>())
        {
            for (int i = 0; i < 80; i++)
            {
                jogadores.Add(CriarJogador(
                    $"j{jogadorIdx:D5}", $"Jogador {jogadorIdx}", pos, clubes[i % clubes.Count].Id));
                jogadorIdx++;
            }
        }

        return (clubes, jogadores);
    }

    /// <summary>
    /// Costura de nível App (mesmo padrão da Tarefa 8.5): distribui os clubes
    /// já com elenco (ordem do Draft preservada) nos três torneios da temporada.
    /// </summary>
    private static TorneiosParticipantes MontarTorneios(IReadOnlyList<ClubeParticipante> clubesComElenco)
    {
        return new TorneiosParticipantes(
            CriarConfigBrasileirao(4), clubesComElenco.Take(4).ToList(),
            CriarConfigCopaDoBrasil(4), clubesComElenco.Skip(4).Take(4).ToList(),
            CriarConfigLibertadores(4, tamanhoGrupo: 4, classificadosPorFase: 2), clubesComElenco.Skip(8).Take(4).ToList());
    }

    public static IEnumerable<object[]> ParesDeSeedsDiferentes()
    {
        yield return new object[] { 111, 222 };
        yield return new object[] { 333, 444 };
    }

    // ──────────────────────────────
    // CA3 — independência entre temporadas executadas em sequência no MESMO
    // orquestrador (mesmo processo).
    // ──────────────────────────────

    [Theory]
    [MemberData(nameof(ParesDeSeedsDiferentes))]
    public void IniciarNovaTemporada_EmSequenciaNoMesmoLoop_ProduzTemporadasIndependentesSemVazamentoDeEstado(int seed1, int seed2)
    {
        var (clubesBase, jogadores) = CriarMundoParaDraft(12);
        var formacao = Formacao.Criar("4-4-2").Value;
        var loop = CriarLoop();

        // CA1: duas temporadas completas em sequência, no mesmo processo,
        // com o MESMO orquestrador — a segunda reaproveita 100% do fluxo sem
        // reutilizar nenhuma instância de estado da primeira (CA2).
        var temporada1 = loop.IniciarNovaTemporada(seed1, clubesBase, formacao, jogadores, MontarTorneios);
        var temporada2 = loop.IniciarNovaTemporada(seed2, clubesBase, formacao, jogadores, MontarTorneios);

        Assert.Equal(SeasonState.Encerrada, temporada1.Temporada.Estado);
        Assert.Equal(SeasonState.Encerrada, temporada2.Temporada.Estado);
        Assert.True(temporada1.Calendario.TemporadaCompleta);
        Assert.True(temporada2.Calendario.TemporadaCompleta);

        // CA2 — instâncias de estado distintas entre as duas execuções:
        // temporada, calendário, engine, bus e acumuladores nunca são
        // reaproveitados (cada SeasonCalendario/acumulador começa vazio).
        Assert.NotSame(temporada1.Temporada, temporada2.Temporada);
        Assert.NotEqual(temporada1.Temporada.Id, temporada2.Temporada.Id);
        Assert.NotEqual(temporada1.Temporada.Seed, temporada2.Temporada.Seed);
        Assert.NotSame(temporada1.Calendario, temporada2.Calendario);
        Assert.NotSame(temporada1.SeasonRandomEngine, temporada2.SeasonRandomEngine);
        Assert.NotSame(temporada1.EventBus, temporada2.EventBus);
        Assert.NotSame(temporada1.EstatisticaAggregator, temporada2.EstatisticaAggregator);
        Assert.NotSame(temporada1.InspectorDebug, temporada2.InspectorDebug);
        Assert.NotSame(temporada1.Resumo, temporada2.Resumo);

        // CA2 — ClubeParticipantes são instâncias novas por temporada (o
        // elenco de um participante só é preenchido uma vez): nenhum
        // participante é compartilhado entre as execuções.
        Assert.Empty(temporada1.ClubesParticipantes.Keys.Intersect(temporada2.ClubesParticipantes.Keys));

        // CA2 — o estado público do loop é SUBSTITUÍDO pela nova temporada no
        // encerramento, nunca acumulado: após a segunda, o resumo/reporte do
        // orquestrador é o da segunda temporada, e o da primeira permanece
        // apenas como captura do NovaTemporada.
        Assert.NotSame(temporada1.Resumo, loop.Resumo);
        Assert.Same(temporada2.Resumo, loop.Resumo);
        Assert.NotSame(temporada1.Resumo.RelatorioDebug, loop.RelatorioDebug);
        Assert.Same(temporada2.Resumo.RelatorioDebug, loop.RelatorioDebug);

        // CA3 — o log acumulado da segunda temporada (agregador novo, assinado
        // ao bus novo) não contém NENHUM evento da primeira, e vice-versa:
        // nenhum vazamento de log/estado entre execuções.
        var log1 = temporada1.EstatisticaAggregator.EventosAcumulados;
        var log2 = temporada2.EstatisticaAggregator.EventosAcumulados;
        Assert.NotEmpty(log1);
        Assert.NotEmpty(log2);
        Assert.DoesNotContain(log2, e => log1.Contains(e));
        Assert.DoesNotContain(log1, e => log2.Contains(e));

        // CA3 — resumos independentes para seeds diferentes: ao menos uma das
        // famílias comparadas por identidade estável (artilharia por JogadorId,
        // records por ClubeId, campeões por ClubeId — nunca pelos Guids novos
        // de ClubeParticipanteId) diverge entre as duas temporadas.
        bool artilhariaIgual = temporada1.Resumo.RankingJogadores.Artilharia
            .SequenceEqual(temporada2.Resumo.RankingJogadores.Artilharia);
        bool recordsIguais = ProjetarRecords(temporada1, temporada1.Resumo.Records)
            .Equals(ProjetarRecords(temporada2, temporada2.Resumo.Records));
        bool campeoesIguais = CampeoesPorClube(temporada1) == CampeoesPorClube(temporada2);

        Assert.True(
            !artilhariaIgual || !recordsIguais || !campeoesIguais,
            "Temporadas com seeds diferentes deveriam produzir resumos independentes (CA3).");
    }

    /// <summary>
    /// Projeção de <see cref="SeasonRecords"/> para comparação estrutural por
    /// identidade estável entre temporadas (mesmo padrão de
    /// <c>SeasonLoopDeterminismoTests</c>, Tarefa 9.5): os identificadores de
    /// <see cref="ClubeParticipanteId"/> são traduzidos para o <see cref="ClubeId"/>
    /// do clube de base (estável entre temporadas — o participante é novo a
    /// cada execução, CA2). Nunca se compara <see cref="SeasonRecords"/>
    /// diretamente: por ser um <c>record struct</c> com dicionários privados
    /// (<c>ImmutableDictionary</c>), a igualdade gerada compara esses
    /// dicionários por referência (L9).
    /// </summary>
    private static (
        int MaiorGoleadaDiferenca,
        ClubeId? MaiorGoleadaVencedorId,
        ClubeId? MaiorGoleadaPerdedorId,
        int MaiorGoleadaGolsVencedor,
        int MaiorGoleadaGolsPerdedor,
        ClubeId? MaiorSequenciaVitoriasClubeId,
        int MaiorSequenciaVitorias,
        ClubeId? MaiorSequenciaInvencibilidadeClubeId,
        int MaiorSequenciaInvencibilidade,
        JogadorId? ArtilheiroParcialId,
        int ArtilheiroParcialGols) ProjetarRecords(NovaTemporada temporada, SeasonRecords records) => (
            records.MaiorGoleadaDiferenca,
            ClubeDoCampeao(temporada, records.MaiorGoleadaVencedorId),
            ClubeDoCampeao(temporada, records.MaiorGoleadaPerdedorId),
            records.MaiorGoleadaGolsVencedor,
            records.MaiorGoleadaGolsPerdedor,
            ClubeDoCampeao(temporada, records.MaiorSequenciaVitoriasClubeId),
            records.MaiorSequenciaVitorias,
            ClubeDoCampeao(temporada, records.MaiorSequenciaInvencibilidadeClubeId),
            records.MaiorSequenciaInvencibilidade,
            records.ArtilheiroParcialId,
            records.ArtilheiroParcialGols);

    /// <summary>
    /// Campeões dos três torneios traduzidos para a identidade estável do
    /// <see cref="ClubeId"/> (o <see cref="ClubeParticipanteId"/> é um Guid
    /// novo a cada temporada — CA2 — e não pode ser comparado entre execuções).
    /// </summary>
    private static (ClubeId?, ClubeId?, ClubeId?) CampeoesPorClube(NovaTemporada temporada) => (
        ClubeDoCampeao(temporada, temporada.Resumo.CampeaoBrasileirao),
        ClubeDoCampeao(temporada, temporada.Resumo.CampeaoCopaDoBrasil),
        ClubeDoCampeao(temporada, temporada.Resumo.CampeaoLibertadores));

    private static ClubeId? ClubeDoCampeao(NovaTemporada temporada, ClubeParticipanteId? participanteId)
    {
        if (participanteId is not { } id || !temporada.ClubesParticipantes.TryGetValue(id, out var participante))
        {
            return null;
        }

        return participante.Clube.Id;
    }

    // ──────────────────────────────
    // CA1 — entry point de produção (CompositionRoot) expõe o orquestrador do
    // loop completo, e o IniciarNovaTemporada de fato encerra a nova temporada.
    // ──────────────────────────────

    [Fact]
    public void CompositionRoot_CriarSeasonLoopOrquestrador_IniciaNovaTemporada_EncerraTemporadaComResumoCompleto()
    {
        var (clubesBase, jogadores) = CriarMundoParaDraft(12);
        var formacao = Formacao.Criar("4-4-2").Value;

        // Caminho de produção: o composition root monta o orquestrador do
        // loop completo (mesma fiação de dependências reais do Build) e a
        // rejogabilidade é acionada por ele (CA1).
        var loop = CompositionRoot.CriarSeasonLoopOrquestrador();

        var resultado = loop.IniciarNovaTemporada(2024, clubesBase, formacao, jogadores, MontarTorneios);

        Assert.Equal(SeasonState.Encerrada, resultado.Temporada.Estado);
        Assert.True(resultado.Calendario.TemporadaCompleta);
        Assert.NotEmpty(resultado.EstatisticaAggregator.EventosAcumulados);
        Assert.NotEmpty(resultado.Resumo.RankingJogadores.Artilharia);
        Assert.NotNull(resultado.Resumo.CampeaoCopaDoBrasil);
        Assert.NotNull(resultado.Resumo.CampeaoLibertadores);
        Assert.NotEmpty(resultado.Resumo.RelatorioDebug);
        Assert.Same(resultado.Resumo, loop.Resumo);
    }

    // ──────────────────────────────
    // Guardas — nenhuma temporada avança com insumos nulos.
    // ──────────────────────────────

    [Fact]
    public void IniciarNovaTemporada_ArgumentosNulos_LancaArgumentNullException()
    {
        var (clubesBase, jogadores) = CriarMundoParaDraft(4);
        var loop = CriarLoop();
        var formacao = Formacao.Criar("4-4-2").Value;

        Assert.Throws<ArgumentNullException>(() =>
            loop.IniciarNovaTemporada(1, null!, formacao, jogadores, MontarTorneios));
        Assert.Throws<ArgumentNullException>(() =>
            loop.IniciarNovaTemporada(1, clubesBase, formacao, null!, MontarTorneios));
        Assert.Throws<ArgumentNullException>(() =>
            loop.IniciarNovaTemporada(1, clubesBase, formacao, jogadores, null!));
    }
}
