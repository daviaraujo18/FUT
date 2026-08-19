using FutSimulator.CompetitionSystem;
using FutSimulator.Core;
using FutSimulator.DataLoader;
using FutSimulator.Debug;
using FutSimulator.Draft;
using FutSimulator.MatchEngine;
using FutSimulator.Persistence;
using FutSimulator.Season;
using FutSimulator.Stats;
using FutSimulator.World;

namespace FutSimulator.App;

/// <summary>
/// Composition root único da solution (Tarefa 8.1, RF-01, NFR-06): monta as
/// instâncias de <see cref="IRandomEngine"/>, <see cref="IEventBus"/>,
/// carregamento de dados (<c>DataLoader</c>) e os orquestradores já
/// existentes (<see cref="RodadaOrquestrador"/>/<see cref="CompetitionOrquestrador"/>,
/// Sprint 7) com as dependências corretas injetadas. Desde a Tarefa 9.4,
/// também assina o <see cref="Stats.EstatisticaAggregator"/> da temporada ao
/// <see cref="IEventBus"/> no build (desde o início da temporada), expondo-o
/// via <see cref="AppHost"/> para o <c>SeasonLoopOrquestrador</c> e demais
/// consumidores consultarem o log completo de eventos (RN-09).
/// </summary>
/// <remarks>
/// Nenhuma lógica de negócio própria — apenas fiação (wiring). Todo módulo de
/// domínio (<c>Core</c>, <c>DataLoader</c>, <c>World</c>, <c>Season</c>,
/// <c>Draft</c>, <c>MatchEngine</c>, <c>CompetitionSystem</c>, <c>Stats</c>,
/// <c>Persistence</c>) é referenciado apenas através de sua fachada pública;
/// nenhum deles referencia <c>App</c> de volta.
/// </remarks>
public static class CompositionRoot
{
    /// <summary>
    /// Carrega os dados do mundo a partir de <paramref name="worldDataPaths"/>
    /// e monta um <see cref="AppHost"/> com todas as dependências resolvidas
    /// para o loop completo de temporada.
    /// </summary>
    /// <param name="worldDataPaths">Caminhos dos arquivos JSON de dados estáticos do mundo.</param>
    /// <param name="seed">Seed do motor de aleatoriedade mestre da temporada (ADR-006).</param>
    /// <exception cref="InvalidOperationException">
    /// Lançada quando o carregamento dos dados do mundo falha (arquivo
    /// ausente/inválido) — o composition root nunca produz um
    /// <see cref="AppHost"/> parcialmente construído.
    /// </exception>
    public static AppHost Build(WorldDataPaths worldDataPaths, int seed)
    {
        ArgumentNullException.ThrowIfNull(worldDataPaths);

        var worldDataResult = WorldLoader.Load(worldDataPaths);
        if (worldDataResult.IsFailure)
        {
            throw new InvalidOperationException(
                $"Falha ao carregar os dados do mundo: {worldDataResult.Error.Message}");
        }

        return Build(worldDataResult.Value, seed);
    }

    /// <summary>
    /// Monta um <see cref="AppHost"/> a partir de dados do mundo já
    /// carregados — variante usada por testes/cenários que já possuem um
    /// <see cref="WorldData"/> em memória, sem repetir a leitura de disco.
    /// </summary>
    public static AppHost Build(WorldData worldData, int seed)
    {
        ArgumentNullException.ThrowIfNull(worldData);

        IRandomEngine seasonRandomEngine = new RandomEngine(seed);

        return MontarAppHost(worldData, seasonRandomEngine);
    }

    /// <summary>
    /// Tarefa 10.2 — única fonte da sequência de fiação de <see cref="AppHost"/>
    /// (Draft/Team Setup/Match Engine/competições + o trio
    /// <see cref="IEventBus"/>/<see cref="EstatisticaAggregator"/>/
    /// <see cref="DebugInspector"/> "corrente" do <see cref="SeasonLoopOrquestrador"/>),
    /// antes duplicada verbatim entre <see cref="Build(WorldData, int)"/> e o
    /// novo <see cref="CarregarERetomar"/> — a mesma disciplina de fonte
    /// única já aplicada por <see cref="SeasonLoopOrquestrador.CriarConjuntoFresco"/>
    /// (correção pós-code-review da Sprint 9), agora estendida ao nível do
    /// composition root. Quando <paramref name="fiacaoInicial"/> é omitida
    /// (uso de <see cref="Build(WorldData, int)"/> — jogo novo), um conjunto
    /// 100% fresco é montado; quando informada (uso de
    /// <see cref="CarregarERetomar"/> — retomada de um save), o
    /// <see cref="SeasonLoopOrquestrador"/> resultante adota EXATAMENTE o
    /// trio informado como seu conjunto corrente — nunca criando um par
    /// paralelo desconectado (L19/BF9-13).
    /// </summary>
    private static AppHost MontarAppHost(
        WorldData worldData,
        IRandomEngine seasonRandomEngine,
        SeasonLoopOrquestrador.FiacaoInicial? fiacaoInicial = null)
    {
        IEscalacaoValidator escalacaoValidator = new EscalacaoValidator();
        IPreMatchValidator preMatchValidator = new PreMatchValidator(escalacaoValidator);
        IIAEscalacaoGenerator iaEscalacaoGenerator = new IAEscalacaoGenerator();
        IIATeamIdentityGenerator iaTeamIdentityGenerator = new IATeamIdentityGenerator();

        IMatchSetupService matchSetupService = new MatchSetupService(
            preMatchValidator,
            iaEscalacaoGenerator,
            iaTeamIdentityGenerator);

        IMatchEngine matchEngine = new MatchEngineService();

        // Tarefa 9.4/9.7 (CA1/CA2), correção pós-code-review da Sprint 9
        // (achado 🔴 — duplicação de fiação): o IEventBus/EstatisticaAggregator/
        // DebugInspector da temporada são criados e assinados entre si desde
        // o início da temporada (antes do Draft), nunca partida a partida —
        // acumulando o log de EventoDePartida (RN-09, RF-20) e as decisões da
        // Utility AI (RF-28) de toda a execução de forma consultável. A
        // sequência em si é a mesma usada pelo construtor "sem fiação
        // inicial" de SeasonLoopOrquestrador e por IniciarNovaTemporada — uma
        // única fonte (SeasonLoopOrquestrador.CriarConjuntoFresco), nunca
        // duplicada aqui.
        IEventBus eventBus;
        EstatisticaAggregator estatisticaAggregator;
        DebugInspector inspectorDebug;

        if (fiacaoInicial is { } fiacao)
        {
            eventBus = fiacao.EventBus;
            estatisticaAggregator = fiacao.EstatisticaAggregator;
            inspectorDebug = fiacao.InspectorDebug;
        }
        else
        {
            (eventBus, estatisticaAggregator, inspectorDebug) = SeasonLoopOrquestrador.CriarConjuntoFresco();
        }

        var rodadaOrquestrador = new RodadaOrquestrador(matchEngine, matchSetupService);
        var competitionOrquestrador = new CompetitionOrquestrador(rodadaOrquestrador);

        // BF9-13 (fiação única): o SeasonLoopOrquestrador exposto por AppHost
        // recebe EXATAMENTE o eventBus/estatisticaAggregator/inspectorDebug
        // montados acima como seu conjunto inicial "corrente" — nunca cria os
        // seus próprios em paralelo. AppHost.EventBus/EstatisticaAggregator/
        // InspectorDebug encaminham para este mesmo orquestrador, garantindo
        // uma única fonte de verdade mesmo através de
        // SeasonLoopOrquestrador.IniciarNovaTemporada (RF-01).
        var seasonLoopOrquestrador = new SeasonLoopOrquestrador(
            new DraftOrchestrator(new DraftSorter(), new DraftChoiceHandler()),
            escalacaoValidator,
            iaEscalacaoGenerator,
            iaTeamIdentityGenerator,
            competitionOrquestrador,
            new MataMataOrquestrador(matchEngine),
            matchSetupService,
            fiacaoInicial: new SeasonLoopOrquestrador.FiacaoInicial(eventBus, estatisticaAggregator, inspectorDebug));

        return new AppHost(
            seasonRandomEngine,
            worldData,
            matchEngine,
            matchSetupService,
            rodadaOrquestrador,
            competitionOrquestrador,
            seasonLoopOrquestrador);
    }

    /// <summary>
    /// Tarefa 9.11 — cria um <see cref="SeasonLoopOrquestrador"/> com a mesma
    /// fiação de dependências reais usada por <see cref="Build"/> (Draft,
    /// Team Setup, Match Engine e competições), permitindo que a camada de
    /// apresentação (Sprint 10) obtenha o orquestrador do loop completo e
    /// acione <see cref="SeasonLoopOrquestrador.IniciarNovaTemporada"/>
    /// (RF-01 — rejogabilidade) sem reconstruir manualmente as dependências.
    /// Nenhuma lógica de negócio própria — apenas wiring, como o restante do
    /// composition root.
    /// </summary>
    public static SeasonLoopOrquestrador CriarSeasonLoopOrquestrador()
    {
        IEscalacaoValidator escalacaoValidator = new EscalacaoValidator();
        IPreMatchValidator preMatchValidator = new PreMatchValidator(escalacaoValidator);
        IIAEscalacaoGenerator iaEscalacaoGenerator = new IAEscalacaoGenerator();
        IIATeamIdentityGenerator iaTeamIdentityGenerator = new IATeamIdentityGenerator();

        IMatchSetupService matchSetupService = new MatchSetupService(
            preMatchValidator,
            iaEscalacaoGenerator,
            iaTeamIdentityGenerator);

        IMatchEngine matchEngine = new MatchEngineService();
        var rodadaOrquestrador = new RodadaOrquestrador(matchEngine, matchSetupService);

        return new SeasonLoopOrquestrador(
            new DraftOrchestrator(new DraftSorter(), new DraftChoiceHandler()),
            escalacaoValidator,
            iaEscalacaoGenerator,
            iaTeamIdentityGenerator,
            new CompetitionOrquestrador(rodadaOrquestrador),
            new MataMataOrquestrador(matchEngine),
            matchSetupService);
    }

    /// <summary>
    /// Tarefa 10.2 — fiação real de save (RF-23, NFR-08/09, débito herdado da
    /// Tarefa 8.12/L17): reúne os agregados já expostos por
    /// <paramref name="appHost"/>/<see cref="AppHost.SeasonLoopOrquestrador"/>
    /// (log acumulado via <see cref="AppHost.EstatisticaAggregator"/>,
    /// <see cref="SeasonCalendario.Records"/>, cursores de orquestração do
    /// calendário, confrontos de mata-mata, classificações) e encaminha para
    /// <see cref="SeasonSaveService.Salvar"/> — nenhuma lógica de
    /// serialização é reimplementada aqui, apenas o mapeamento dos agregados
    /// de domínio já existentes para os parâmetros esperados (mesmo padrão de
    /// fiação de <see cref="Build(WorldData, int)"/>).
    /// </summary>
    /// <exception cref="ArgumentNullException">
    /// Quando <paramref name="appHost"/>, <paramref name="temporada"/>,
    /// <paramref name="calendario"/> ou <paramref name="clubesParticipantes"/>
    /// são nulos.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// Propagada por <see cref="SeasonSaveService.Salvar"/> quando o loop não
    /// está num ponto seguro para save (<see cref="SeasonLoopOrquestrador.PodeSalvar"/>
    /// <c>false</c>, NFR-08) ou quando existe algum confronto ainda em
    /// andamento.
    /// </exception>
    public static void Salvar(
        AppHost appHost,
        Temporada temporada,
        SeasonCalendario calendario,
        IReadOnlyDictionary<ClubeParticipanteId, ClubeParticipante> clubesParticipantes,
        string caminho)
    {
        ArgumentNullException.ThrowIfNull(appHost);
        ArgumentNullException.ThrowIfNull(temporada);
        ArgumentNullException.ThrowIfNull(calendario);
        ArgumentNullException.ThrowIfNull(clubesParticipantes);

        var eventosAcumulados = appHost.EstatisticaAggregator.EventosAcumulados;
        var estatisticasClubes = EstatisticaAggregator.DerivarEstatisticasClubes(eventosAcumulados);

        SeasonSaveService.Salvar(
            temporada,
            clubesParticipantes.Values.ToList(),
            calendario.ObterTodasAsFases(),
            new List<ClassificacaoFase> { calendario.ClassificacaoBrasileirao, calendario.ClassificacaoLibertadoresGrupos },
            appHost.EstatisticaAggregator.EstatisticasJogadores,
            estatisticasClubes,
            caminho,
            eventosAcumulados: ParaSnapshotsDeEventos(eventosAcumulados),
            records: SeasonSaveService.ParaSnapshotDeRecords(calendario.Records),
            podeSalvar: appHost.SeasonLoopOrquestrador.PodeSalvar,
            confrontosMataMata: calendario.ObterTodosOsConfrontosMataMata(),
            orquestracao: calendario.ParaOrquestracaoSnapshot());
    }

    /// <summary>
    /// Tarefa 10.2 — fiação real de load (RF-24, RF-25, débito herdado da
    /// Tarefa 8.12/L17): carrega o save em <paramref name="caminho"/> via
    /// <see cref="SeasonLoadService.Carregar"/> e reconstrói um
    /// <see cref="AppHost"/> — pela mesma <see cref="MontarAppHost"/> usada
    /// por <see cref="Build(WorldData, int)"/> — cujo
    /// <see cref="AppHost.SeasonLoopOrquestrador"/> está pronto para
    /// continuar via <see cref="SeasonLoopOrquestrador.ExecutarProximoPasso"/>
    /// a partir do ponto salvo.
    /// </summary>
    /// <remarks>
    /// <b>Aplicação explícita de L19:</b> um trio fresco de
    /// <see cref="IEventBus"/>/<see cref="EstatisticaAggregator"/>/
    /// <see cref="DebugInspector"/> (<see cref="SeasonLoopOrquestrador.CriarConjuntoFresco"/>)
    /// é criado e recebe, ANTES de ser passado a <see cref="MontarAppHost"/>,
    /// a republicação de todo o log de <see cref="EventoDePartida"/>
    /// reconstruído do save — de modo que o <see cref="SeasonLoopOrquestrador"/>/
    /// <see cref="AppHost"/> resultantes já observam o histórico completo da
    /// temporada (necessário para <see cref="SeasonRecords"/>/artilharia/
    /// <see cref="ResumoDeTemporada"/> corretos ao continuar a execução) —
    /// nunca um par desconectado criado à parte durante o load (mesma classe
    /// de bug já corrigida como BF9-13).
    /// </remarks>
    /// <exception cref="ArgumentNullException">Quando <paramref name="worldDataPaths"/> é nulo.</exception>
    /// <exception cref="InvalidOperationException">
    /// Lançada quando o carregamento dos dados do mundo falha, quando o save
    /// não contém dados de orquestração do calendário (schemaVersion anterior
    /// à Tarefa 8.15), ou propagada por <see cref="SeasonLoadService.Carregar"/>
    /// quando a <c>schemaVersion</c> do arquivo é incompatível com
    /// <see cref="SchemaVersion.Atual"/> (RF-24).
    /// </exception>
    public static TemporadaCarregada CarregarERetomar(WorldDataPaths worldDataPaths, string caminho)
    {
        ArgumentNullException.ThrowIfNull(worldDataPaths);

        var worldDataResult = WorldLoader.Load(worldDataPaths);
        if (worldDataResult.IsFailure)
        {
            throw new InvalidOperationException(
                $"Falha ao carregar os dados do mundo: {worldDataResult.Error.Message}");
        }

        var worldData = worldDataResult.Value;
        var loadResult = SeasonLoadService.Carregar(caminho);

        if (loadResult.Orquestracao is null)
        {
            throw new InvalidOperationException(
                $"Save '{caminho}' não contém dados de orquestração do calendário (SeasonCalendario) — " +
                "incompatível com a retomada real do loop de temporada (Tarefa 10.2, schemaVersion anterior " +
                "à Tarefa 8.15).");
        }

        // As três CompetitionConfig são identificadas pelo FormatoCompeticao
        // de cada uma (RN-20 — nunca por nome hardcoded, já que o nome de
        // exibição de cada competição é dado externo do mundo carregado, ex.:
        // fixtures usam "Copa do Brasil", com espaço).
        var configBrasileirao = worldData.CompetitionConfigs.Single(c => c.Formato == FormatoCompeticao.PontosCorridos);
        var configCopaDoBrasil = worldData.CompetitionConfigs.Single(c => c.Formato == FormatoCompeticao.MataMataPuro);
        var configLibertadores = worldData.CompetitionConfigs.Single(c => c.Formato == FormatoCompeticao.GruposMaisMatamate);

        var clubesParticipantes = loadResult.Clubes.ToDictionary(c => c.Id, c => c);
        var records = SeasonLoadService.ReconstruirRecords(loadResult.Records);

        var calendario = SeasonCalendario.ReconstruirDeSnapshot(
            loadResult.Fases,
            loadResult.Classificacoes,
            loadResult.ConfrontosMataMata,
            loadResult.Orquestracao,
            configBrasileirao.Nome,
            configCopaDoBrasil.Nome,
            configLibertadores.Nome,
            records);

        // L19 — ver <remarks> acima: trio fresco, log reconstruído republicado
        // ANTES de fiar o AppHost, nunca depois.
        var (eventBus, estatisticaAggregator, inspectorDebug) = SeasonLoopOrquestrador.CriarConjuntoFresco();
        foreach (var evento in ReconstruirEventos(loadResult.EventosAcumulados))
        {
            eventBus.Publish(evento);
        }

        // RN-30: RandomEngine.Derive é puro em função da seed + contextKey
        // (nunca consome _random.Next()) — reconstruir o motor mestre a
        // partir da mesma Temporada.Seed persistida é suficiente para que
        // toda derivação futura (matchSeed por confronto, ADR-006/009)
        // continue idêntica à de uma execução sem interrupção, mesmo sem
        // persistir o estado de draws já consumidos.
        IRandomEngine seasonRandomEngine = new RandomEngine((int)loadResult.Temporada.Seed);

        var appHost = MontarAppHost(
            worldData,
            seasonRandomEngine,
            new SeasonLoopOrquestrador.FiacaoInicial(eventBus, estatisticaAggregator, inspectorDebug));

        // ClubesXXX só são consumidos por SeasonLoopOrquestrador.GerarCalendario
        // (geração inicial do calendário) — nunca chamada de novo numa
        // retomada, então os três pools reaproveitam os mesmos clubes já
        // carregados (nenhuma lógica de particionamento por torneio é
        // recalculada aqui).
        var torneios = new TorneiosParticipantes(
            configBrasileirao, loadResult.Clubes,
            configCopaDoBrasil, loadResult.Clubes,
            configLibertadores, loadResult.Clubes);

        return new TemporadaCarregada(appHost, loadResult.Temporada, calendario, torneios, clubesParticipantes);
    }

    /// <summary>
    /// Tarefa 10.2 — conversão <see cref="EventoDePartida"/> →
    /// <see cref="EventoDePartidaSnapshot"/>: vive em <c>App</c> (nunca em
    /// <c>Persistence</c>) porque só <c>App</c> pode referenciar o assembly
    /// do <c>MatchEngine</c> — <c>Persistence</c> recebe/devolve sempre
    /// snapshots já achatados (RN-06/ADR-003), nunca o tipo do
    /// <c>MatchEngine</c> em si.
    /// </summary>
    private static IReadOnlyList<EventoDePartidaSnapshot> ParaSnapshotsDeEventos(IReadOnlyList<EventoDePartida> eventos) =>
        eventos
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

    /// <summary>Contraparte de <see cref="ParaSnapshotsDeEventos"/> — mesma justificativa de localização.</summary>
    private static IReadOnlyList<EventoDePartida> ReconstruirEventos(IReadOnlyList<EventoDePartidaSnapshot> snapshots) =>
        snapshots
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
