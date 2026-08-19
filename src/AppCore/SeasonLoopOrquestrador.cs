using FutSimulator.CompetitionSystem;
using FutSimulator.Core;
using FutSimulator.Debug;
using FutSimulator.Draft;
using FutSimulator.MatchEngine;
using FutSimulator.Season;
using FutSimulator.Stats;
using FutSimulator.World;

namespace FutSimulator.App;

/// <summary>
/// Orquestra o loop macro de uma temporada completa (Sprint 8): Draft →
/// Team Setup → Calendário/Rodadas → Encerramento. Tarefa 8.2 implementa
/// apenas a primeira etapa (Draft) e a guarda de RN-10 que impede o loop de
/// avançar para as etapas seguintes (Team Setup, Tarefa 8.3+) enquanto o
/// Draft não estiver concluído.
/// </summary>
/// <remarks>
/// Não reimplementa nenhuma lógica de sorteio/escolha do Draft (Sprint 2) —
/// apenas delega para o <see cref="IDraftOrchestrator"/> já existente e
/// reforça, no nível de orquestração do loop, a transição de estado que o
/// próprio <see cref="Temporada"/>/<see cref="DraftOrchestrator"/> já
/// garantem internamente (defesa em profundidade de RN-10, não duplicação).
/// </remarks>
public sealed class SeasonLoopOrquestrador
{
    private readonly IDraftOrchestrator _draftOrchestrator;
    private readonly IEscalacaoValidator _escalacaoValidator;
    private readonly IIAEscalacaoGenerator _iaEscalacaoGenerator;
    private readonly IIATeamIdentityGenerator _iaTeamIdentityGenerator;
    private readonly CompetitionOrquestrador _competitionOrquestrador;
    private readonly MataMataOrquestrador _mataMataOrquestrador;
    private readonly IMatchSetupService _matchSetupService;
    private readonly Action? _aoIniciarExecucaoDeRodada;

    /// <summary>
    /// Correção pós-code-review da Sprint 9 (achado 🔴 — duplicação de
    /// fiação): agrupa o trio <see cref="IEventBus"/>/
    /// <see cref="EstatisticaAggregator"/>/<see cref="DebugInspector"/> já
    /// assinado entre si (BF9-13) como um único parâmetro opcional "tudo ou
    /// nada" — em vez de 3 parâmetros nuláveis independentes cuja
    /// combinação parcial só era rejeitada em runtime (achado 🟡 #2). Passado
    /// pelo chamador (em produção, <see cref="CompositionRoot"/>) quando já
    /// possui um conjunto pronto; omitido para que o orquestrador monte o seu
    /// próprio via <see cref="CriarConjuntoFresco"/>.
    /// </summary>
    public readonly record struct FiacaoInicial(
        IEventBus EventBus,
        EstatisticaAggregator EstatisticaAggregator,
        DebugInspector InspectorDebug);

    public SeasonLoopOrquestrador(
        IDraftOrchestrator draftOrchestrator,
        IEscalacaoValidator escalacaoValidator,
        IIAEscalacaoGenerator iaEscalacaoGenerator,
        IIATeamIdentityGenerator iaTeamIdentityGenerator,
        CompetitionOrquestrador competitionOrquestrador,
        MataMataOrquestrador mataMataOrquestrador,
        IMatchSetupService matchSetupService,
        Action? aoIniciarExecucaoDeRodada = null,
        FiacaoInicial? fiacaoInicial = null)
    {
        _draftOrchestrator = draftOrchestrator ?? throw new ArgumentNullException(nameof(draftOrchestrator));
        _escalacaoValidator = escalacaoValidator ?? throw new ArgumentNullException(nameof(escalacaoValidator));
        _iaEscalacaoGenerator = iaEscalacaoGenerator ?? throw new ArgumentNullException(nameof(iaEscalacaoGenerator));
        _iaTeamIdentityGenerator = iaTeamIdentityGenerator ?? throw new ArgumentNullException(nameof(iaTeamIdentityGenerator));
        _competitionOrquestrador = competitionOrquestrador ?? throw new ArgumentNullException(nameof(competitionOrquestrador));
        _mataMataOrquestrador = mataMataOrquestrador ?? throw new ArgumentNullException(nameof(mataMataOrquestrador));
        _matchSetupService = matchSetupService ?? throw new ArgumentNullException(nameof(matchSetupService));
        _aoIniciarExecucaoDeRodada = aoIniciarExecucaoDeRodada;

        // BF9-13 (fiação única): quando o chamador (em produção, o
        // CompositionRoot/AppHost) já possui um IEventBus/EstatisticaAggregator/
        // DebugInspector montados — e já assinados entre si — este orquestrador
        // os adota como o conjunto "corrente" (exposto por EventBus/
        // EstatisticaAggregator/InspectorDebug abaixo) em vez de criar os seus
        // próprios, desconectados. Quando nenhum é informado (uso isolado em
        // teste/CriarLoop), cria um conjunto próprio já assinado — mesmo
        // comportamento de antes, via CriarConjuntoFresco (fonte única desta
        // sequência, achado 🔴 do code review pós-Sprint 9 — nunca mais
        // duplicada entre construtor/IniciarNovaTemporada/CompositionRoot).
        // IniciarNovaTemporada (RF-01) sempre SUBSTITUI este conjunto corrente
        // por um conjunto 100% fresco a cada nova temporada (CA2 — nenhum
        // vazamento de estado entre execuções), nunca reaproveitando o
        // conjunto inicial após a primeira substituição.
        if (fiacaoInicial is { } fiacao)
        {
            EventBus = fiacao.EventBus;
            EstatisticaAggregator = fiacao.EstatisticaAggregator;
            InspectorDebug = fiacao.InspectorDebug;
        }
        else
        {
            (EventBus, EstatisticaAggregator, InspectorDebug) = CriarConjuntoFresco();
        }
    }

    /// <summary>
    /// Correção pós-code-review da Sprint 9 (achado 🔴 — duplicação de
    /// fiação): única fonte da sequência "criar <see cref="InProcessEventBus"/>
    /// + <see cref="EstatisticaAggregator"/> + <see cref="DebugInspector"/>,
    /// então assinar os dois últimos ao bus" — antes duplicada verbatim no
    /// construtor (branch sem <see cref="FiacaoInicial"/>) e em
    /// <see cref="IniciarNovaTemporada"/>. Uma mudança futura na
    /// ordem/lógica de assinatura precisa alterar apenas este método para
    /// valer nos dois pontos, eliminando o risco de reintroduzir
    /// silenciosamente a classe de bug corrigida pelo BF9-13 (fiação
    /// divergente/desconectada).
    /// </summary>
    internal static (IEventBus EventBus, EstatisticaAggregator EstatisticaAggregator, DebugInspector InspectorDebug) CriarConjuntoFresco()
    {
        var eventBus = new InProcessEventBus();
        var estatisticaAggregator = new EstatisticaAggregator();
        estatisticaAggregator.Subscribe(eventBus);
        var inspectorDebug = new DebugInspector();
        inspectorDebug.Subscribe(eventBus);

        return (eventBus, estatisticaAggregator, inspectorDebug);
    }

    /// <summary>
    /// BF9-13 — barramento de eventos "corrente" deste orquestrador: o mesmo
    /// recebido do <c>AppHost</c>/<c>CompositionRoot</c> no construtor (fiação
    /// única) até a primeira chamada de <see cref="IniciarNovaTemporada"/>, que
    /// o substitui por um bus 100% fresco por nova temporada (RF-01/CA2).
    /// Nunca criado paralelamente ao de <c>AppHost</c> — ver <see cref="AppHost.EventBus"/>.
    /// </summary>
    /// <remarks>
    /// <b>Armadilha para consumidores de vida longa (achado 🔴 do code
    /// review pós-Sprint 9):</b> esta propriedade É REATRIBUÍDA — não
    /// mutada — a cada <see cref="IniciarNovaTemporada"/>. Um consumidor que
    /// capture a instância (<c>var bus = appHost.EventBus;</c>) e
    /// <c>Subscribe</c> a ela ANTES de uma rejogabilidade fica preso ao bus
    /// órfão da temporada anterior, sem nenhum evento da nova — sem aviso em
    /// tempo de compilação ou de execução. <c>AppHost.EventBus</c> em si
    /// nunca fica desconectado (é um pass-through ao vivo para esta
    /// propriedade), mas qualquer assinatura feita diretamente na instância
    /// antiga fica. Consumidores da Sprint 10 (<c>Presentation.Text</c>) que
    /// precisem sobreviver a uma nova temporada devem re-assinar
    /// (<c>Subscribe</c>) após cada chamada a <see cref="IniciarNovaTemporada"/>,
    /// lendo <see cref="EventBus"/> de novo em vez de reaproveitar a
    /// referência antiga.
    /// </remarks>
    public IEventBus EventBus { get; private set; }

    /// <summary>
    /// BF9-13 — acumulador de estatísticas "corrente" deste orquestrador,
    /// já assinado a <see cref="EventBus"/>: o mesmo recebido do
    /// <c>AppHost</c>/<c>CompositionRoot</c> no construtor até a primeira
    /// chamada de <see cref="IniciarNovaTemporada"/>, que o substitui por um
    /// acumulador 100% fresco por nova temporada (RF-01/CA2).
    /// </summary>
    public EstatisticaAggregator EstatisticaAggregator { get; private set; }

    /// <summary>
    /// BF9-13 — inspetor de debug "corrente" deste orquestrador, já assinado a
    /// <see cref="EventBus"/>: o mesmo recebido do <c>AppHost</c>/
    /// <c>CompositionRoot</c> no construtor até a primeira chamada de
    /// <see cref="IniciarNovaTemporada"/>, que o substitui por um inspetor
    /// 100% fresco por nova temporada (RF-01/CA2).
    /// </summary>
    public DebugInspector InspectorDebug { get; private set; }

    /// <summary>
    /// Tarefa 8.12 — <c>true</c> quando o loop de temporada está num ponto
    /// seguro para save (NFR-08): entre rodadas, nunca durante a execução de
    /// uma rodada via <see cref="RodadaOrquestrador"/> (inclusive quando
    /// executada em paralelo, <c>Task.WhenAll</c>, ADR-005 — a rodada inteira,
    /// não cada partida isoladamente, é a unidade atômica de execução do
    /// ponto de vista deste orquestrador). Consultado por
    /// <see cref="Persistence.SeasonSaveService.Salvar"/> antes de qualquer
    /// save, reforçando no nível de orquestração do loop a mesma restrição já
    /// coberta no nível de <see cref="Confronto"/> isolado (Tarefa 8.8).
    /// Verdadeiro por padrão (fora de qualquer execução de rodada).
    /// </summary>
    public bool PodeSalvar { get; private set; } = true;

    /// <summary>
    /// Relatório de debug da temporada (Tarefa 9.7) gerado DE FATO ao final
    /// de <see cref="ExecutarTemporadaCompleta"/> — primeiro consumidor real
    /// de produção de <c>DebugInspector</c>/<c>EventLogFormatter</c> (Sprint
    /// 6, RF-28/RF-29, L17). <c>null</c> enquanto a temporada não foi
    /// encerrada pelo loop. Quando a execução rodou sem <c>modoDebug = true</c>
    /// (caminho headless padrão da Sprint 8), cada entrada reporta
    /// explicitamente "indisponível" (<see cref="DebugConsultaResultado.Indisponivel"/>)
    /// — nunca exceção nem falha silenciosa.
    /// </summary>
    public IReadOnlyList<RelatorioPartidaDebug>? RelatorioDebug { get; private set; }

    /// <summary>
    /// Resumo de fim de temporada (Tarefa 9.9, RF-08) composto DE FATO ao
    /// final de <see cref="ExecutarTemporadaCompleta"/> — no mesmo ponto em
    /// que <see cref="RelatorioDebug"/> é gerado. Output único, imutável e
    /// determinístico da temporada encerrada: campeões dos três torneios,
    /// classificação final do Brasileirão, artilheiro/assistente, recordes,
    /// estatísticas por clube e o relatório de debug. <c>null</c> enquanto a
    /// temporada não foi encerrada pelo loop — a consulta pública é feita via
    /// <see cref="ObterResumoDeTemporada"/>, que exige
    /// <see cref="SeasonState.Encerrada"/> (guarda explícita).
    /// </summary>
    public ResumoDeTemporada? Resumo { get; private set; }

    /// <summary>
    /// Executa o Draft global como primeira etapa obrigatória do loop de
    /// temporada, delegando integralmente para o <see cref="IDraftOrchestrator"/>
    /// já existente (Sprint 2) — nenhuma lógica de sorteio/escolha é
    /// reimplementada aqui. Ao final, se bem-sucedido, a própria
    /// <see cref="Temporada"/> já transiciona para <see cref="SeasonState.EmAndamento"/>.
    /// </summary>
    public Result<DraftResult> ExecutarDraft(
        IReadOnlyList<ClubeParticipante> clubes,
        Temporada temporada,
        DraftPool pool,
        IRandomEngine randomEngine,
        ClubeParticipanteId? usuarioClubeId = null,
        IUserInputStub? userInput = null)
    {
        return _draftOrchestrator.ExecutarDraft(
            clubes, temporada, pool, randomEngine, usuarioClubeId, userInput);
    }

    /// <summary>
    /// Reforça RN-10 no nível de orquestração do loop: a temporada só pode
    /// avançar para Team Setup/Calendário (Tarefa 8.3 em diante) quando o
    /// Draft já foi concluído — isto é, quando <see cref="Temporada.Estado"/>
    /// já transicionou para <see cref="SeasonState.EmAndamento"/>. Chamada
    /// pelas etapas seguintes do loop antes de qualquer processamento.
    /// </summary>
    /// <exception cref="ArgumentNullException">Quando <paramref name="temporada"/> é nula.</exception>
    /// <exception cref="InvalidOperationException">
    /// Lançada quando o Draft ainda não foi concluído (<see cref="Temporada.Estado"/>
    /// diferente de <see cref="SeasonState.EmAndamento"/>) — o loop nunca avança
    /// silenciosamente para uma etapa posterior sem o Draft resolvido.
    /// </exception>
    public void GarantirProntoParaProximaEtapa(Temporada temporada)
    {
        ArgumentNullException.ThrowIfNull(temporada);

        if (temporada.Estado != SeasonState.EmAndamento)
        {
            throw new InvalidOperationException(
                $"O loop de temporada não pode avançar para Team Setup/Calendário (RN-10): " +
                $"o Draft ainda não foi concluído. Estado atual: '{temporada.Estado}', " +
                $"esperado: '{SeasonState.EmAndamento}'.");
        }
    }

    /// <summary>
    /// Tarefa 9.9 — devolve o <see cref="ResumoDeTemporada"/> da temporada
    /// encerrada (RF-08). Reforça, no nível de orquestração do loop, que o
    /// resumo só pode ser consultado após o encerramento: quando
    /// <paramref name="temporada"/>.<see cref="Temporada.Estado"/> ainda não é
    /// <see cref="SeasonState.Encerrada"/>, a consulta falha explicitamente —
    /// nunca retorna um resumo parcial/inexistente. O resumo em si é
    /// composto pelo próprio loop (<see cref="ExecutarTemporadaCompleta"/>) —
    /// este método nunca recalcula nada, apenas devolve o estado já produzido.
    /// </summary>
    /// <exception cref="ArgumentNullException">Quando <paramref name="temporada"/> é nula.</exception>
    /// <exception cref="InvalidOperationException">
    /// Lançada quando a temporada ainda não foi encerrada (<see cref="Temporada.Estado"/>
    /// diferente de <see cref="SeasonState.Encerrada"/>) ou quando o resumo
    /// ainda não foi composto pelo loop (temporada encerrada fora de
    /// <see cref="ExecutarTemporadaCompleta"/>).
    /// </exception>
    public ResumoDeTemporada ObterResumoDeTemporada(Temporada temporada)
    {
        ArgumentNullException.ThrowIfNull(temporada);

        if (temporada.Estado != SeasonState.Encerrada)
        {
            throw new InvalidOperationException(
                $"O resumo de temporada (RF-08) só pode ser consultado após o encerramento: " +
                $"Estado atual: '{temporada.Estado}', esperado: '{SeasonState.Encerrada}'.");
        }

        if (Resumo is null)
        {
            throw new InvalidOperationException(
                "O resumo de temporada ainda não foi composto: a temporada foi encerrada fora do " +
                "fluxo de ExecutarTemporadaCompleta, que é quem produz o ResumoDeTemporada (Tarefa 9.9).");
        }

        return Resumo;
    }

    /// <summary>
    /// Executa a etapa de Team Setup (Escalação + TeamIdentity, Sprint 3) do
    /// loop de temporada, logo após o Draft: o clube do usuário
    /// (<paramref name="usuarioClubeId"/>) deve chegar com Escalação/TeamIdentity
    /// já definidas (nunca preenchidas automaticamente); os demais clubes
    /// recebem IA de fallback (<see cref="IIATeamIdentityGenerator"/>,
    /// <see cref="IIAEscalacaoGenerator"/>, já existentes desde a Sprint 3)
    /// apenas quando ainda não possuírem Escalação/TeamIdentity definidas.
    /// Ao final, todo clube é validado estruturalmente via
    /// <see cref="IEscalacaoValidator"/> (RN-27/RN-28) — nenhuma lógica de
    /// validação/geração é reimplementada aqui.
    /// </summary>
    /// <exception cref="ArgumentNullException">
    /// Quando <paramref name="clubes"/> ou <paramref name="temporada"/> são nulos.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// Lançada quando o Draft ainda não foi concluído (RN-10, via
    /// <see cref="GarantirProntoParaProximaEtapa"/>), quando a IA de fallback
    /// falha ao gerar uma Escalação válida, ou quando, ao final da etapa, algum
    /// <see cref="ClubeParticipante"/> permanece sem Escalação/TeamIdentity
    /// válida (RN-27/RN-28) — a mensagem identifica explicitamente qual clube falhou.
    /// </exception>
    /// <param name="headlessTotal">
    /// Tarefa 8.5 — quando <c>true</c>, toda decisão de configuração de
    /// equipe, inclusive a do clube do usuário (<paramref name="usuarioClubeId"/>),
    /// é resolvida pela mesma IA de fallback usada para os demais clubes, sem
    /// qualquer bloqueio de input — condição necessária para simular uma
    /// temporada completa em modo headless (benchmark da Tarefa 8.13 e testes
    /// de regressão automatizados). Quando <c>false</c> (padrão), preserva o
    /// comportamento da Tarefa 8.3: o clube do usuário nunca é preenchido
    /// automaticamente.
    /// </param>
    public void ExecutarTeamSetup(
        IReadOnlyList<ClubeParticipante> clubes,
        Temporada temporada,
        ClubeParticipanteId? usuarioClubeId = null,
        bool headlessTotal = false)
    {
        ArgumentNullException.ThrowIfNull(clubes);
        GarantirProntoParaProximaEtapa(temporada);

        foreach (var clube in clubes)
        {
            bool ehClubeDoUsuario = !headlessTotal && usuarioClubeId.HasValue && clube.Id == usuarioClubeId.Value;

            if (!ehClubeDoUsuario)
            {
                if (!clube.TeamIdentity.HasValue)
                {
                    clube.TeamIdentity = _iaTeamIdentityGenerator.GerarTeamIdentity();
                }

                if (!clube.Escalacao.HasValue)
                {
                    var escalacaoResult = _iaEscalacaoGenerator.GerarEscalacao(clube.Elenco, clube.Formacao);
                    if (escalacaoResult.IsFailure)
                    {
                        throw new InvalidOperationException(
                            $"Falha ao gerar Escalação de fallback via IA para o clube " +
                            $"'{clube.Clube.Nome}' (Id={clube.Id.Value}), RN-27/RN-28: " +
                            $"{escalacaoResult.Error.Message}");
                    }

                    clube.Escalacao = escalacaoResult.Value;
                }
            }

            GarantirClubeComTeamSetupValido(clube);
        }
    }

    /// <summary>
    /// Reforça RN-27/RN-28 no nível de orquestração do loop: um clube
    /// participante só está pronto para a geração de calendário quando possui
    /// TeamIdentity definida e uma Escalação válida (estruturalmente, via
    /// <see cref="IEscalacaoValidator"/>) para a sua Formação/Elenco.
    /// </summary>
    private void GarantirClubeComTeamSetupValido(ClubeParticipante clube)
    {
        if (!clube.TeamIdentity.HasValue)
        {
            throw new InvalidOperationException(
                $"O loop de temporada não pode avançar para geração de calendário (RN-27): " +
                $"o clube '{clube.Clube.Nome}' (Id={clube.Id.Value}) não possui TeamIdentity válida.");
        }

        if (!clube.Escalacao.HasValue)
        {
            throw new InvalidOperationException(
                $"O loop de temporada não pode avançar para geração de calendário (RN-28): " +
                $"o clube '{clube.Clube.Nome}' (Id={clube.Id.Value}) não possui Escalação válida.");
        }

        var validacaoResult = _escalacaoValidator.ValidarEscalacao(
            clube.Escalacao.Value, clube.Formacao, clube.Elenco);

        if (validacaoResult.IsFailure)
        {
            throw new InvalidOperationException(
                $"O loop de temporada não pode avançar para geração de calendário (RN-28): " +
                $"a Escalação do clube '{clube.Clube.Nome}' (Id={clube.Id.Value}) é inválida: " +
                $"{validacaoResult.Error.Message}");
        }
    }

    // ──────────────────────────────
    // Tarefa 8.4 — Calendário e Rodadas em Sequência
    // ──────────────────────────────

    /// <summary>
    /// Gera, uma única vez, o calendário completo dos três torneios da
    /// temporada (Brasileirão + Copa do Brasil + Libertadores), via os
    /// geradores já existentes (Sprint 7) — nenhuma lógica de sorteio de
    /// calendário é reimplementada aqui. Reforça RN-10 antes de gerar
    /// (o calendário só pode ser gerado após o Draft/Team Setup concluídos).
    /// </summary>
    /// <param name="temporada">Temporada em <see cref="SeasonState.EmAndamento"/> (RN-10).</param>
    /// <param name="torneios">Configuração e pool de clubes de cada um dos três torneios.</param>
    /// <param name="randomEngine">
    /// Motor de aleatoriedade mestre da temporada (ADR-006) — cada torneio
    /// recebe seu próprio sub-stream derivado por nome (<see cref="IRandomEngine.Derive"/>),
    /// nunca a mesma instância compartilhada entre torneios.
    /// </param>
    /// <exception cref="ArgumentNullException">Quando <paramref name="torneios"/> ou <paramref name="randomEngine"/> são nulos.</exception>
    /// <exception cref="InvalidOperationException">Quando o Draft ainda não foi concluído (RN-10).</exception>
    public SeasonCalendario GerarCalendario(
        Temporada temporada,
        TorneiosParticipantes torneios,
        IRandomEngine randomEngine)
    {
        ArgumentNullException.ThrowIfNull(torneios);
        ArgumentNullException.ThrowIfNull(randomEngine);
        GarantirProntoParaProximaEtapa(temporada);

        var faseBrasileirao = CalendarioBrasileiraoGenerator.Gerar(
            torneios.ConfigBrasileirao, torneios.ClubesBrasileirao, randomEngine.Derive("Brasileirao"));

        var fasesCopaDoBrasil = CalendarioCopaDoBrasilGenerator.Gerar(
            torneios.ConfigCopaDoBrasil, torneios.ClubesCopaDoBrasil, randomEngine.Derive("CopaDoBrasil"));

        var calendarioLibertadores = CalendarioLibertadoresGenerator.Gerar(
            torneios.ConfigLibertadores, torneios.ClubesLibertadores, randomEngine.Derive("Libertadores"));

        return new SeasonCalendario(faseBrasileirao, fasesCopaDoBrasil, calendarioLibertadores);
    }

    /// <summary>
    /// Itera as rodadas dos três torneios em sequência até que o calendário
    /// inteiro (<see cref="SeasonCalendario.TemporadaCompleta"/>) esteja
    /// resolvido, e só então encerra a <paramref name="temporada"/>
    /// (<see cref="Temporada.Encerrar"/>) — RF-07.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Critério de intercalação entre torneios (explícito, não implícito):</b>
    /// a cada ciclo, tenta-se executar, nesta ordem fixa, uma rodada pendente
    /// de (1) Brasileirão, (2) Copa do Brasil, (3) Libertadores — repetindo o
    /// ciclo até que nenhum dos três tenha mais trabalho pendente. A ordem em
    /// si é sempre a mesma (não depende do seed); o conteúdo de cada rodada
    /// (pares, resultados) é que é determinístico dado o mesmo seed mestre
    /// (RN-30) — nunca a ordem de iteração, que é fixa por construção.
    /// </para>
    /// <para>
    /// Cada rodada é executada exatamente uma vez, via cursores dedicados em
    /// <see cref="SeasonCalendario"/> — nenhuma rodada é pulada ou repetida.
    /// A execução da partida em si é inteiramente delegada a
    /// <see cref="CompetitionOrquestrador"/>/<see cref="RodadaOrquestrador"/>
    /// (Sprint 7), sem acessar <c>MatchState</c> (RN-06).
    /// </para>
    /// <para>
    /// Fases de mata-mata (Copa do Brasil inteira; Libertadores a partir das
    /// oitavas) só avançam para a fase seguinte quando todos os seus
    /// confrontos estão resolvidos — em caso de placar agregado empatado
    /// (jogo único, sem ida/volta neste modelo — mesma estrutura já gerada
    /// pelos geradores da Sprint 7), a partida de desempate
    /// (prorrogação/pênaltis) é disparada via <see cref="MataMataOrquestrador"/>
    /// antes de a fase ser considerada completa.
    /// </para>
    /// <para>
    /// <b>Tarefa 9.1/9.4 (recordes de temporada e log acumulado):</b> durante
    /// toda a execução, este método consome a acumulação do log de
    /// <c>EventoDePartida</c> da temporada inteira mantida pelo
    /// <see cref="Stats.EstatisticaAggregator"/> recebido em
    /// <paramref name="agregadorEstatisticas"/> — assinado pelo chamador
    /// (em produção: <c>AppHost</c>/<c>CompositionRoot</c>, Tarefa 9.4) ao
    /// <see cref="IEventBus"/> desde o início da temporada (Draft), nunca
    /// partida a partida (L15/ADR-009 — assinante de vida longa segmenta por
    /// <c>MatchId</c>). Nenhuma assinatura/acumulação é duplicada aqui: o
    /// loop apenas tira snapshots do log já acumulado para derivar, por
    /// partida encerrada — incluindo as partidas de desempate de mata-mata —
    /// os gols por jogador via
    /// <see cref="Stats.EstatisticaAggregator.DerivarEstatisticasJogadores"/>
    /// sobre o log filtrado pelo <c>MatchId</c> da partida em questão (nunca
    /// do log inteiro) e aplicá-los a
    /// <see cref="SeasonCalendario.Records"/> via
    /// <see cref="Stats.SeasonRecords.RegistrarPartida"/> (Sprint 6, sem
    /// reimplementação — RF-08, RN-09).
    /// </para>
    /// <para>
    /// <b>Tarefa 9.7 (relatório de debug — consumidor real de produção):</b>
    /// ao encerrar a temporada, este método gera de fato o
    /// <see cref="RelatorioDebugTemporada"/> a partir do log acumulado
    /// (Tarefa 9.4) e do <see cref="DebugInspector"/> recebido em
    /// <paramref name="inspectorDebug"/> — primeiro consumidor real de
    /// <c>DebugInspector</c>/<c>EventLogFormatter</c> (Sprint 6, L17),
    /// exposto em <see cref="RelatorioDebug"/>. Quando
    /// <paramref name="modoDebug"/> é <c>false</c> (caminho headless padrão
    /// da Sprint 8), as partidas rodam sem metadados de debug e o relatório
    /// reporta "indisponível" por partida, sem exceção.
    /// </para>
    /// </remarks>
    public void ExecutarTemporadaCompleta(
        Temporada temporada,
        SeasonCalendario calendario,
        TorneiosParticipantes torneios,
        IReadOnlyDictionary<ClubeParticipanteId, ClubeParticipante> clubesParticipantes,
        IRandomEngine seasonEngine,
        IEventBus eventBus,
        EstatisticaAggregator agregadorEstatisticas,
        DebugInspector inspectorDebug,
        bool modoDebug = false)
    {
        // Tarefa 10.1: ExecutarTemporadaCompleta deixa de conter sua própria
        // lógica de progressão de ciclo — passa a ser um laço fino em torno
        // de ExecutarProximoPasso, que é quem de fato tenta avançar os três
        // torneios e processa o encerramento (única fonte da lógica de
        // ciclo/cursor, nunca duplicada). Comportamento observável idêntico
        // ao já testado nas Sprints 8/9: roda até nenhum torneio progredir
        // mais em um ciclo, então valida completude/encerramento.
        ResultadoPassoExecucao passo;
        do
        {
            passo = ExecutarProximoPasso(
                temporada, calendario, torneios, clubesParticipantes, seasonEngine, eventBus,
                agregadorEstatisticas, inspectorDebug, modoDebug);
        } while (passo.AlgumTorneioProgrediu);

        if (!calendario.TemporadaCompleta)
        {
            throw new InvalidOperationException(
                "O calendário não pôde ser resolvido por completo (RF-07) — verifique se todos os " +
                "torneios foram gerados corretamente antes de chamar ExecutarTemporadaCompleta.");
        }
    }

    /// <summary>
    /// Tarefa 10.1 — resultado explícito de uma chamada a
    /// <see cref="ExecutarProximoPasso"/>: qual(is) torneio(s) progrediram
    /// naquele único ciclo de tentativa, se o calendário da temporada como
    /// um todo já está completo (<see cref="SeasonCalendario.TemporadaCompleta"/>)
    /// e se o encerramento (campeões, <see cref="Resumo"/>,
    /// <see cref="RelatorioDebug"/>) foi processado nesta chamada.
    /// </summary>
    public readonly record struct ResultadoPassoExecucao(
        bool BrasileiraoProgrediu,
        bool CopaDoBrasilProgrediu,
        bool LibertadoresProgrediu,
        bool TemporadaCompleta,
        bool EncerramentoProcessado)
    {
        /// <summary>
        /// <c>true</c> quando ao menos um dos três torneios avançou neste
        /// passo (uma rodada/etapa resolvida) — usado pelo próprio
        /// <see cref="ExecutarTemporadaCompleta"/> para saber quando parar de
        /// chamar <see cref="ExecutarProximoPasso"/> em loop (mesmo critério
        /// de parada do antigo <c>do/while</c> atômico, agora expresso aqui).
        /// </summary>
        public bool AlgumTorneioProgrediu =>
            BrasileiraoProgrediu || CopaDoBrasilProgrediu || LibertadoresProgrediu;

        /// <summary>
        /// Correção pós-Bug-Finder (Bug 2, <c>bug_report_iteration_10_bug_finder_v1.md</c>):
        /// os <see cref="RodadaOrquestrador.ResultadoConfronto"/> (cada um com
        /// o <c>MatchResult</c> publicado pela Match Engine) de TODAS as
        /// partidas encerradas neste passo, nos três torneios — antes
        /// descartados silenciosamente por <see cref="ExecutarProximoPasso"/>
        /// (só o total agregado em booleanos sobrevivia). Propriedade
        /// adicional (fora do construtor posicional, para não quebrar nenhum
        /// dos dois pontos de construção já existentes) que permite ao
        /// consumidor de produção (<c>SeasonLoopConsole</c>, Tarefa 10.3)
        /// oferecer <c>NarrativaDePartidaConsole</c> (Tarefa 10.7) sobre uma
        /// partida real e recém-concluída, sem fabricar nenhum
        /// <c>MatchResult</c> — nunca vazio quando <see cref="AlgumTorneioProgrediu"/>
        /// é <c>true</c> e ao menos uma partida (não apenas avanço de fase)
        /// foi resolvida no passo.
        /// </summary>
        public IReadOnlyList<RodadaOrquestrador.ResultadoConfronto> UltimosResultados { get; init; } =
            Array.Empty<RodadaOrquestrador.ResultadoConfronto>();
    }

    /// <summary>
    /// Tarefa 10.1 — executa <b>um único ciclo</b> de tentativa de progressão
    /// nos três torneios da temporada (mesma ordem fixa já documentada em
    /// <see cref="ExecutarTemporadaCompleta"/>: Brasileirão, Copa do Brasil,
    /// Libertadores), reaproveitando 100% das três funções privadas de
    /// progressão já existentes desde a Tarefa 8.4 — nenhuma lógica de
    /// ciclo/cursor é duplicada aqui ou em <see cref="ExecutarTemporadaCompleta"/>,
    /// que passa a ser apenas um laço fino em torno deste método. É o ponto
    /// real de pausa entre rodadas: um chamador (em produção,
    /// <c>Presentation.Text</c>, Tarefa 10.3) pode invocar este método uma
    /// vez, inspecionar o <see cref="ResultadoPassoExecucao"/> e o estado
    /// intermediário do <paramref name="calendario"/>/<see cref="Resumo"/>,
    /// e decidir livremente se continua, salva (<see cref="PodeSalvar"/> já
    /// volta a <c>true</c> assim que este método retorna) ou encerra a
    /// sessão — sem reimplementar nenhuma lógica de progressão do calendário.
    /// </summary>
    /// <remarks>
    /// Quando o passo resolve a última rodada/etapa pendente dos três
    /// torneios (<see cref="SeasonCalendario.TemporadaCompleta"/> passa a
    /// <c>true</c> nesta própria chamada) e a temporada ainda não estava
    /// encerrada, este método processa o encerramento na mesma chamada
    /// (<see cref="Temporada.Encerrar"/>, <see cref="RelatorioDebug"/>,
    /// <see cref="Resumo"/> — mesma composição que antes só acontecia ao
    /// final do laço atômico de <see cref="ExecutarTemporadaCompleta"/>),
    /// sinalizado por <see cref="ResultadoPassoExecucao.EncerramentoProcessado"/>.
    /// Chamadas seguintes com a temporada já completa/encerrada não
    /// progridem nenhum torneio nem reprocessam o encerramento.
    /// </remarks>
    /// <exception cref="ArgumentNullException">
    /// Quando <paramref name="calendario"/>, <paramref name="torneios"/>,
    /// <paramref name="clubesParticipantes"/>, <paramref name="seasonEngine"/>,
    /// <paramref name="eventBus"/>, <paramref name="agregadorEstatisticas"/>
    /// ou <paramref name="inspectorDebug"/> são nulos.
    /// </exception>
    /// <exception cref="InvalidOperationException">Quando o Draft ainda não foi concluído (RN-10).</exception>
    public ResultadoPassoExecucao ExecutarProximoPasso(
        Temporada temporada,
        SeasonCalendario calendario,
        TorneiosParticipantes torneios,
        IReadOnlyDictionary<ClubeParticipanteId, ClubeParticipante> clubesParticipantes,
        IRandomEngine seasonEngine,
        IEventBus eventBus,
        EstatisticaAggregator agregadorEstatisticas,
        DebugInspector inspectorDebug,
        bool modoDebug = false)
    {
        ArgumentNullException.ThrowIfNull(calendario);
        ArgumentNullException.ThrowIfNull(torneios);
        ArgumentNullException.ThrowIfNull(clubesParticipantes);
        ArgumentNullException.ThrowIfNull(seasonEngine);
        ArgumentNullException.ThrowIfNull(eventBus);
        ArgumentNullException.ThrowIfNull(agregadorEstatisticas);
        ArgumentNullException.ThrowIfNull(inspectorDebug);

        // Idempotência do "fim de fila" (Tarefa 10.1): quando o calendário já
        // está completo (encerramento já processado por uma chamada anterior
        // deste mesmo método), um passo extra não deve exigir RN-10 (o Draft
        // já não é mais o estado corrente — a temporada está Encerrada) nem
        // tentar progredir nada. Sem esta guarda, chamar ExecutarProximoPasso
        // uma vez a mais após a temporada terminar (comportamento normal do
        // laço fino de ExecutarTemporadaCompleta, que só para quando um ciclo
        // inteiro não progride nada) quebraria GarantirProntoParaProximaEtapa.
        if (calendario.TemporadaCompleta)
        {
            return new ResultadoPassoExecucao(
                BrasileiraoProgrediu: false, CopaDoBrasilProgrediu: false, LibertadoresProgrediu: false,
                TemporadaCompleta: true, EncerramentoProcessado: false);
        }

        GarantirProntoParaProximaEtapa(temporada);

        // Bug 2 (bug_finder v1): lista compartilhada onde os três métodos de
        // progressão acrescentam (nunca substituem) os ResultadoConfronto de
        // toda partida encerrada neste passo — pura coleta aditiva, nenhuma
        // mudança de controle de fluxo/retorno dos três métodos.
        var resultadosDoPasso = new List<RodadaOrquestrador.ResultadoConfronto>();

        bool brasileiraoProgrediu = ExecutarProximaRodadaBrasileirao(
            calendario, clubesParticipantes, seasonEngine, eventBus, agregadorEstatisticas, modoDebug, resultadosDoPasso);
        bool copaDoBrasilProgrediu = ExecutarProximaEtapaCopaDoBrasil(
            calendario, torneios, clubesParticipantes, seasonEngine, eventBus, agregadorEstatisticas, modoDebug, resultadosDoPasso);
        bool libertadoresProgrediu = ExecutarProximaEtapaLibertadores(
            calendario, torneios, clubesParticipantes, seasonEngine, eventBus, agregadorEstatisticas, modoDebug, resultadosDoPasso);

        bool temporadaCompleta = calendario.TemporadaCompleta;
        bool encerramentoProcessado = false;

        if (temporadaCompleta && temporada.Estado != SeasonState.Encerrada)
        {
            var encerramento = temporada.Encerrar();
            if (encerramento.IsFailure)
            {
                throw new InvalidOperationException(
                    $"Falha ao encerrar a temporada após o calendário completo: {encerramento.Error.Message}");
            }

            // Tarefa 9.7 (CA1): o relatório de debug da temporada é gerado DE
            // FATO aqui, no encerramento do loop — não apenas instanciado em
            // teste isolado do módulo Debug (L17). Composição pura sobre o log
            // acumulado (Tarefa 9.4) + a API pública do módulo Debug (Sprint 6);
            // nenhuma lógica de agregação de debug reimplementada.
            RelatorioDebug = RelatorioDebugTemporada.Gerar(
                agregadorEstatisticas.EventosAcumulados, inspectorDebug);

            // Tarefa 9.9: o resumo de fim de temporada (RF-08) é composto DE
            // FATO aqui, no encerramento do loop — composição pura e imutável
            // sobre o estado final já produzido pelas Tarefas 8.5/9.1/9.2/9.3/9.7,
            // sem recalcular nenhuma lógica existente (ver
            // ResumoDeTemporada.Compor). Consulta pública via
            // ObterResumoDeTemporada, que exige SeasonState.Encerrada.
            Resumo = ResumoDeTemporada.Compor(
                calendario,
                torneios.ConfigBrasileirao,
                agregadorEstatisticas.EventosAcumulados,
                RelatorioDebug);

            encerramentoProcessado = true;
        }

        return new ResultadoPassoExecucao(
            brasileiraoProgrediu, copaDoBrasilProgrediu, libertadoresProgrediu, temporadaCompleta, encerramentoProcessado)
        {
            UltimosResultados = resultadosDoPasso,
        };
    }

    /// <summary>
    /// Tarefa 8.12 — envelope único em torno de toda chamada a
    /// <see cref="CompetitionOrquestrador.ExecutarRodadaEAtualizarClassificacao"/>:
    /// marca <see cref="PodeSalvar"/> como <c>false</c> antes de iniciar a
    /// rodada (sequencial ou paralela — a rodada inteira é a unidade atômica
    /// de "em andamento" aqui, cobrindo o cenário de execução concorrente de
    /// partidas via <c>Task.WhenAll</c>, ADR-005) e o restaura para <c>true</c>
    /// (via <c>finally</c>, mesmo em caso de exceção) assim que a rodada
    /// termina. <paramref name="aoIniciarExecucaoDeRodada"/> é invocado
    /// imediatamente após marcar <see cref="PodeSalvar"/> como falso — hook
    /// usado exclusivamente por testes para sincronizar deterministicamente
    /// uma tentativa de save concorrente com o meio da execução da rodada.
    /// </summary>
    private IReadOnlyList<RodadaOrquestrador.ResultadoConfronto> ExecutarRodadaComGuardaDePodeSalvar(
        Rodada rodada,
        ClassificacaoFase? classificacaoFase,
        IReadOnlyDictionary<ClubeParticipanteId, ClubeParticipante> clubesParticipantes,
        IRandomEngine seasonEngine,
        IEventBus eventBus,
        string contextoId,
        bool modoDebug)
    {
        PodeSalvar = false;
        _aoIniciarExecucaoDeRodada?.Invoke();
        try
        {
            return _competitionOrquestrador.ExecutarRodadaEAtualizarClassificacao(
                rodada, classificacaoFase, clubesParticipantes, seasonEngine, eventBus, contextoId: contextoId,
                modoDebug: modoDebug);
        }
        finally
        {
            PodeSalvar = true;
        }
    }

    private bool ExecutarProximaRodadaBrasileirao(
        SeasonCalendario calendario,
        IReadOnlyDictionary<ClubeParticipanteId, ClubeParticipante> clubesParticipantes,
        IRandomEngine seasonEngine,
        IEventBus eventBus,
        EstatisticaAggregator agregadorEstatisticas,
        bool modoDebug,
        List<RodadaOrquestrador.ResultadoConfronto> resultadosColetados)
    {
        if (calendario.BrasileiraoConcluido)
        {
            return false;
        }

        var rodada = calendario.Brasileirao.Rodadas[calendario.BrasileiraoCursor];
        var resultados = ExecutarRodadaComGuardaDePodeSalvar(
            rodada, calendario.ClassificacaoBrasileirao, clubesParticipantes, seasonEngine, eventBus,
            contextoId: "Brasileirao", modoDebug: modoDebug);
        resultadosColetados.AddRange(resultados);

        // Tarefa 9.1: cada partida encerrada alimenta os recordes de temporada
        // (maior goleada, sequências, artilheiro parcial) — ver
        // RegistrarPartidaEncerrada. Snapshot pós-rodada do log acumulado
        // pelo EstatisticaAggregator (Tarefa 9.4): a publicação é síncrona,
        // portanto os eventos desta rodada já constam no snapshot.
        var eventosDaTemporada = agregadorEstatisticas.EventosAcumulados;
        foreach (var resultado in resultados)
        {
            RegistrarPartidaEncerrada(
                calendario, resultado.Resultado, resultado.Confronto.MandanteId, resultado.Confronto.VisitanteId, eventosDaTemporada);
        }

        calendario.BrasileiraoCursor++;
        return true;
    }

    private bool ExecutarProximaEtapaCopaDoBrasil(
        SeasonCalendario calendario,
        TorneiosParticipantes torneios,
        IReadOnlyDictionary<ClubeParticipanteId, ClubeParticipante> clubesParticipantes,
        IRandomEngine seasonEngine,
        IEventBus eventBus,
        EstatisticaAggregator agregadorEstatisticas,
        bool modoDebug,
        List<RodadaOrquestrador.ResultadoConfronto> resultadosColetados)
    {
        if (calendario.CopaDoBrasilConcluida)
        {
            return false;
        }

        var faseAtual = calendario.FasesCopaDoBrasil[calendario.FaseCopaDoBrasilAtualIndice];

        if (calendario.CopaDoBrasilCursor < faseAtual.Rodadas.Count)
        {
            var rodada = faseAtual.Rodadas[calendario.CopaDoBrasilCursor];
            var contextoId = $"CopaDoBrasil_fase{calendario.FaseCopaDoBrasilAtualIndice}";

            var resultados = ExecutarRodadaComGuardaDePodeSalvar(
                rodada, classificacaoFase: null, clubesParticipantes, seasonEngine, eventBus, contextoId: contextoId,
                modoDebug: modoDebug);
            resultadosColetados.AddRange(resultados);

            var lista = calendario.ObterOuCriarConfrontosMataMataCopaDoBrasil(faseAtual.Id);

            // Tarefa 9.4: snapshot pós-rodada do log acumulado (publicação
            // síncrona) — ver ExecutarProximaRodadaBrasileirao.
            var eventosDaTemporada = agregadorEstatisticas.EventosAcumulados;

            foreach (var resultado in resultados)
            {
                lista.Add(new ConfrontoMataMata(faseAtual.Id, resultado.Confronto, jogoUnico: true));

                // Tarefa 9.1: partida encerrada da rodada (jogo único de
                // mata-mata) alimenta os recordes de temporada.
                RegistrarPartidaEncerrada(
                    calendario, resultado.Resultado, resultado.Confronto.MandanteId, resultado.Confronto.VisitanteId, eventosDaTemporada);
            }

            ResolverEmpatesDaFase(calendario, lista, torneios.ConfigCopaDoBrasil, clubesParticipantes, seasonEngine, eventBus, contextoId, agregadorEstatisticas, modoDebug);

            calendario.CopaDoBrasilCursor++;
            return true;
        }

        return AvancarFaseDeMataMataSeCompleta(
            calendario.ConfrontosMataMataCopaDoBrasil.TryGetValue(faseAtual.Id, out var confrontosFase)
                ? confrontosFase
                : Array.Empty<ConfrontoMataMata>(),
            faseAtual,
            calendario.FaseCopaDoBrasilAtualIndice,
            calendario.FasesCopaDoBrasil,
            proximoIndice =>
            {
                calendario.FaseCopaDoBrasilAtualIndice = proximoIndice;
                calendario.CopaDoBrasilCursor = 0;
            },
            campeao => calendario.CampeaoCopaDoBrasil = campeao);
    }

    private bool ExecutarProximaEtapaLibertadores(
        SeasonCalendario calendario,
        TorneiosParticipantes torneios,
        IReadOnlyDictionary<ClubeParticipanteId, ClubeParticipante> clubesParticipantes,
        IRandomEngine seasonEngine,
        IEventBus eventBus,
        EstatisticaAggregator agregadorEstatisticas,
        bool modoDebug,
        List<RodadaOrquestrador.ResultadoConfronto> resultadosColetados)
    {
        if (!calendario.LibertadoresGruposResolvidos)
        {
            if (calendario.LibertadoresGruposCursor < calendario.LibertadoresGrupos.Rodadas.Count)
            {
                var rodada = calendario.LibertadoresGrupos.Rodadas[calendario.LibertadoresGruposCursor];
                var resultados = ExecutarRodadaComGuardaDePodeSalvar(
                    rodada, calendario.ClassificacaoLibertadoresGrupos, clubesParticipantes, seasonEngine, eventBus,
                    contextoId: "Libertadores_grupos", modoDebug: modoDebug);
                resultadosColetados.AddRange(resultados);

                // Tarefa 9.4: snapshot pós-rodada do log acumulado (publicação
                // síncrona) — ver ExecutarProximaRodadaBrasileirao.
                var eventosDaTemporada = agregadorEstatisticas.EventosAcumulados;

                // Tarefa 9.1: cada partida encerrada da fase de grupos também
                // alimenta os recordes de temporada.
                foreach (var resultado in resultados)
                {
                    RegistrarPartidaEncerrada(
                        calendario, resultado.Resultado, resultado.Confronto.MandanteId, resultado.Confronto.VisitanteId, eventosDaTemporada);
                }

                calendario.LibertadoresGruposCursor++;
                return true;
            }

            // Fase de grupos inteiramente resolvida: apura os classificados de
            // cada grupo (RN-20 — critérios de desempate declarados em
            // CompetitionConfig, nunca hardcoded) e, se houver mata-mata a
            // disputar, gera os confrontos da 1ª fase a partir deles.
            if (calendario.FasesMataMataLibertadores.Count > 0)
            {
                var primeiraFaseMataMata = calendario.FasesMataMataLibertadores[0];
                var classificados = ApurarClassificadosPorGrupo(calendario, torneios.ConfigLibertadores);
                GerarRodadaDeClassificados(primeiraFaseMataMata, classificados, torneios.ConfigLibertadores.Nome);
                calendario.FaseMataMataLibertadoresAtualIndice = 0;
            }

            calendario.LibertadoresGruposResolvidos = true;
            return true;
        }

        if (calendario.LibertadoresConcluida || calendario.FasesMataMataLibertadores.Count == 0)
        {
            return false;
        }

        var faseAtual = calendario.FasesMataMataLibertadores[calendario.FaseMataMataLibertadoresAtualIndice];

        if (calendario.LibertadoresMataMataCursor < faseAtual.Rodadas.Count)
        {
            var rodada = faseAtual.Rodadas[calendario.LibertadoresMataMataCursor];
            var contextoId = $"Libertadores_mataMata_fase{calendario.FaseMataMataLibertadoresAtualIndice}";

            var resultados = ExecutarRodadaComGuardaDePodeSalvar(
                rodada, classificacaoFase: null, clubesParticipantes, seasonEngine, eventBus, contextoId: contextoId,
                modoDebug: modoDebug);
            resultadosColetados.AddRange(resultados);

            var lista = calendario.ObterOuCriarConfrontosMataMataLibertadores(faseAtual.Id);

            // Tarefa 9.4: snapshot pós-rodada do log acumulado (publicação
            // síncrona) — ver ExecutarProximaRodadaBrasileirao.
            var eventosDaTemporada = agregadorEstatisticas.EventosAcumulados;

            foreach (var resultado in resultados)
            {
                lista.Add(new ConfrontoMataMata(faseAtual.Id, resultado.Confronto, jogoUnico: true));

                // Tarefa 9.1: partida encerrada da rodada de mata-mata também
                // alimenta os recordes de temporada.
                RegistrarPartidaEncerrada(
                    calendario, resultado.Resultado, resultado.Confronto.MandanteId, resultado.Confronto.VisitanteId, eventosDaTemporada);
            }

            ResolverEmpatesDaFase(calendario, lista, torneios.ConfigLibertadores, clubesParticipantes, seasonEngine, eventBus, contextoId, agregadorEstatisticas, modoDebug);

            calendario.LibertadoresMataMataCursor++;
            return true;
        }

        return AvancarFaseDeMataMataSeCompleta(
            calendario.ConfrontosMataMataLibertadores.TryGetValue(faseAtual.Id, out var confrontosFase)
                ? confrontosFase
                : Array.Empty<ConfrontoMataMata>(),
            faseAtual,
            calendario.FaseMataMataLibertadoresAtualIndice,
            calendario.FasesMataMataLibertadores,
            proximoIndice =>
            {
                calendario.FaseMataMataLibertadoresAtualIndice = proximoIndice;
                calendario.LibertadoresMataMataCursor = 0;
            },
            campeao => calendario.CampeaoLibertadores = campeao);
    }

    /// <summary>
    /// Se todos os confrontos da fase atual já estão resolvidos
    /// (<see cref="CompetitionOrquestrador.FaseMataMataCompleta"/>), avança
    /// para a fase seguinte (gerando seus confrontos a partir dos
    /// classificados reais, via <see cref="CompetitionOrquestrador.AvancarFaseMataMata"/>)
    /// e atualiza os cursores através de <paramref name="avancar"/>. Nunca
    /// avança uma fase incompleta. Quando a fase resolvida é a última do
    /// mata-mata (nenhuma fase seguinte) e possui exatamente um confronto —
    /// a final — registra o campeão via <paramref name="registrarCampeao"/>
    /// (Tarefa 8.5), consumindo <see cref="ConfrontoMataMata.ClassificadoFinal"/>
    /// (placar agregado ou classificado por desempate), nunca reimplementando
    /// a resolução de empate (RN-22).
    /// </summary>
    private static bool AvancarFaseDeMataMataSeCompleta(
        IReadOnlyList<ConfrontoMataMata> confrontosFaseAtual,
        Fase faseAtual,
        int indiceFaseAtual,
        IReadOnlyList<Fase> todasAsFases,
        Action<int> avancar,
        Action<ClubeParticipanteId>? registrarCampeao = null)
    {
        if (!CompetitionOrquestrador.FaseMataMataCompleta(confrontosFaseAtual))
        {
            return false;
        }

        int proximoIndice = indiceFaseAtual + 1;

        if (proximoIndice < todasAsFases.Count)
        {
            var proximaFase = todasAsFases[proximoIndice];
            CompetitionOrquestrador.AvancarFaseMataMata(proximaFase, confrontosFaseAtual);
        }
        else if (registrarCampeao is not null && confrontosFaseAtual.Count == 1)
        {
            registrarCampeao(confrontosFaseAtual[0].ClassificadoFinal());
        }

        avancar(proximoIndice);
        return true;
    }

    /// <summary>
    /// Clube campeão do Brasileirão (Tarefa 8.5): o 1º colocado da
    /// classificação final de pontos corridos, ordenado pelos mesmos
    /// critérios de desempate declarados em <see cref="World.CompetitionConfig"/>
    /// (RN-20, via <see cref="CriterioDesempateResolver"/>) — nenhum critério
    /// de desempate próprio ou hardcoded.
    /// </summary>
    /// <exception cref="ArgumentNullException">
    /// Quando <paramref name="calendario"/> ou <paramref name="configBrasileirao"/> são nulos.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// Lançada quando o Brasileirão ainda não terminou todas as suas rodadas.
    /// </exception>
    public static ClubeParticipanteId ObterCampeaoBrasileirao(
        SeasonCalendario calendario, World.CompetitionConfig configBrasileirao)
    {
        ArgumentNullException.ThrowIfNull(calendario);
        ArgumentNullException.ThrowIfNull(configBrasileirao);

        if (!calendario.BrasileiraoConcluido)
        {
            throw new InvalidOperationException(
                "O campeão do Brasileirão só pode ser apurado após todas as rodadas terem sido resolvidas.");
        }

        var ordenado = CriterioDesempateResolver.Ordenar(
            calendario.ClassificacaoBrasileirao.Classificacoes.Values, configBrasileirao.CriteriosDesempate);

        return ordenado[0].ClubeId;
    }

    /// <summary>
    /// Dispara a partida de desempate (<see cref="MataMataOrquestrador"/>,
    /// prorrogação/pênaltis via <see cref="World.KnockoutRules"/> da
    /// competição) para todo confronto de mata-mata da fase cujo placar
    /// agregado terminou empatado e ainda não tem classificado por desempate
    /// registrado — necessário porque, neste modelo (jogo único gerado pelos
    /// geradores da Sprint 7), a partida "normal" executada por
    /// <see cref="RodadaOrquestrador"/> não aplica <see cref="World.KnockoutRules"/>
    /// (RN-22: nenhuma lógica de desempate duplicada aqui, apenas o
    /// disparo da Match Engine já existente).
    /// </summary>
    private void ResolverEmpatesDaFase(
        SeasonCalendario calendario,
        IReadOnlyList<ConfrontoMataMata> confrontosFase,
        World.CompetitionConfig config,
        IReadOnlyDictionary<ClubeParticipanteId, ClubeParticipante> clubesParticipantes,
        IRandomEngine seasonEngine,
        IEventBus eventBus,
        string contextoId,
        EstatisticaAggregator agregadorEstatisticas,
        bool modoDebug)
    {
        foreach (var confronto in confrontosFase)
        {
            if (!confronto.EmpateAgregado() || confronto.ClassificadoPorDesempate is not null)
            {
                continue;
            }

            var clubeA = ObterClube(clubesParticipantes, confronto.ClubeAId);
            var clubeB = ObterClube(clubesParticipantes, confronto.ClubeBId);

            var chaveDesempate = $"{contextoId}_desempate_{confronto.ClubeAId.Value}_{confronto.ClubeBId.Value}";

            var setupResult = _matchSetupService.PrepararPartida(clubeA, clubeB, partidaIndex: 0, seasonEngine, contextoId: chaveDesempate);
            if (setupResult.IsFailure)
            {
                throw new InvalidOperationException(
                    $"Falha ao preparar a partida de desempate entre '{clubeA.Clube.Nome}' e '{clubeB.Clube.Nome}': " +
                    $"{setupResult.Error.Message}");
            }

            var request = setupResult.Value;
            var matchRandomEngine = seasonEngine.Derive(chaveDesempate);

            // Tarefa 9.1/9.4: a partida de desempate (prorrogação/pênaltis)
            // encerrada também é uma partida de temporada e alimenta os
            // recordes — mesmo fluxo dos jogos normais. Snapshot pós-partida
            // do log acumulado pelo EstatisticaAggregator (publicação
            // síncrona) — ver ExecutarProximaRodadaBrasileirao.
            var resultado = _mataMataOrquestrador.ResolverEmpateAgregado(
                confronto, config.KnockoutRules, request, clubeA.Formacao, clubeB.Formacao, matchRandomEngine, eventBus,
                modoDebug: modoDebug);
            RegistrarPartidaEncerrada(calendario, resultado, request.MandanteId, request.VisitanteId, agregadorEstatisticas.EventosAcumulados);
        }
    }

    /// <summary>
    /// Tarefa 9.1: aplica uma partida encerrada aos recordes de temporada
    /// (<see cref="SeasonCalendario.Records"/> via
    /// <see cref="SeasonRecords.RegistrarPartida"/> — Sprint 6, sem
    /// reimplementação da acumulação, RF-08). Os gols por jogador são
    /// derivados de <see cref="Stats.EstatisticaAggregator.DerivarEstatisticasJogadores"/>
    /// sobre o log acumulado da temporada filtrado pelo <c>MatchId</c> da
    /// partida em questão — nunca do log inteiro (L15/ADR-009): os eventos
    /// das demais partidas (já executadas ou não) permanecem inertes para
    /// esta chamada. A ordem de processamento do conjunto de partidas pode
    /// variar sem alterar o resultado final, porque o registro de cada
    /// partida é puro e independente dos demais.
    /// </summary>
    /// <param name="calendario">
    /// Calendário cujo <see cref="SeasonCalendario.Records"/> é atualizado.
    /// </param>
    /// <param name="resultado">
    /// Resultado publicado pela Match Engine para a partida encerrada — o
    /// <c>MatchId</c> é obtido dos próprios eventos publicados
    /// (<see cref="MatchResult.Eventos"/>, todos compartilham o mesmo
    /// <c>MatchId</c> = <c>matchSeed</c>, ADR-009).
    /// </param>
    /// <param name="mandanteId">Clube mandante da partida encerrada.</param>
    /// <param name="visitanteId">Clube visitante da partida encerrada.</param>
    /// <param name="eventosDaTemporada">
    /// Log acumulado da temporada (L15) — snapshot read-only do
    /// <see cref="Stats.EstatisticaAggregator.EventosAcumulados"/> (Tarefa
    /// 9.4) — filtrado por <c>MatchId</c> antes da derivação das
    /// estatísticas.
    /// </param>
    private static void RegistrarPartidaEncerrada(
        SeasonCalendario calendario,
        MatchResult resultado,
        ClubeParticipanteId mandanteId,
        ClubeParticipanteId visitanteId,
        IReadOnlyList<EventoDePartida> eventosDaTemporada)
    {
        // A Match Engine sempre publica ao menos os eventos de abertura e
        // fechamento (ApitoInicial/ApitoFinal) — todos com o mesmo MatchId.
        // Correção pós-code-review da Sprint 9 (achado 🟡 #1): guarda
        // explícita em vez de deixar estourar IndexOutOfRangeException — se
        // uma variante futura da Match Engine (ou um MatchResult de teste)
        // publicar eventos vazios, o loop de temporada inteiro não pode
        // derrubar por uma exceção genérica sem contexto diagnosticável.
        if (resultado.Eventos.Count == 0)
        {
            throw new InvalidOperationException(
                "Não foi possível registrar a partida encerrada nos recordes de temporada (Tarefa 9.1): " +
                $"o MatchResult entre os clubes {mandanteId.Value} e {visitanteId.Value} não publicou " +
                "nenhum EventoDePartida (Eventos vazio) — a Match Engine deveria sempre publicar ao menos " +
                "os eventos de abertura/fechamento (ApitoInicial/ApitoFinal), dos quais o MatchId é obtido.");
        }

        var matchId = resultado.Eventos[0].MatchId;

        var eventosDaPartida = eventosDaTemporada.Where(e => e.MatchId == matchId).ToList();

        var golsPorJogador = EstatisticaAggregator.DerivarEstatisticasJogadores(eventosDaPartida)
            .ToDictionary(j => j.Key, j => j.Value.Gols);

        calendario.Records = calendario.Records.RegistrarPartida(
            mandanteId: mandanteId,
            visitanteId: visitanteId,
            golsMandante: resultado.PlacarFinal.Mandante,
            golsVisitante: resultado.PlacarFinal.Visitante,
            golsPorJogadorNaPartida: golsPorJogador);
    }

    /// <summary>
    /// Apura, para cada grupo da fase de grupos da Libertadores, os
    /// <see cref="CompetitionConfig.ClassificadosPorFase"/> primeiros
    /// colocados (ordenados via <see cref="CriterioDesempateResolver"/>,
    /// RN-20 — nenhum critério fixo hardcoded), na ordem de chaveamento
    /// (grupo 0, depois grupo 1, ...) — insumo determinístico para gerar os
    /// confrontos da 1ª fase de mata-mata.
    /// </summary>
    private static List<ClubeParticipanteId> ApurarClassificadosPorGrupo(
        SeasonCalendario calendario, World.CompetitionConfig configLibertadores)
    {
        var todosOsConfrontos = calendario.LibertadoresGrupos.Rodadas
            .SelectMany(r => r.Confrontos)
            .ToList();

        var classificados = new List<ClubeParticipanteId>();

        foreach (var grupo in calendario.GruposLibertadores)
        {
            var clubesDoGrupo = grupo.ToHashSet();
            var confrontosDoGrupo = todosOsConfrontos
                .Where(c => clubesDoGrupo.Contains(c.MandanteId) && clubesDoGrupo.Contains(c.VisitanteId))
                .ToList();

            var classificacaoDoGrupo = ClassificacaoFase.RecalcularClassificacao(
                calendario.LibertadoresGrupos.Id, confrontosDoGrupo);

            var ordenado = CriterioDesempateResolver.Ordenar(
                classificacaoDoGrupo.Values, configLibertadores.CriteriosDesempate);

            classificados.AddRange(ordenado.Take(configLibertadores.ClassificadosPorFase).Select(c => c.ClubeId));
        }

        return classificados;
    }

    /// <summary>
    /// Gera a rodada (índice 0) da fase de mata-mata a partir de uma lista
    /// plana de classificados já ordenada por chaveamento — parear
    /// sequencialmente (classificado 0 x classificado 1, 2 x 3, ...), mesmo
    /// critério já usado por <see cref="CompetitionOrquestrador.AvancarFaseMataMata"/>.
    /// </summary>
    private static void GerarRodadaDeClassificados(
        Fase fase, IReadOnlyList<ClubeParticipanteId> classificados, string competicaoNome)
    {
        if (classificados.Count % 2 != 0)
        {
            throw new InvalidOperationException(
                $"Número ímpar de classificados da fase de grupos ({classificados.Count}) — " +
                "não é possível formar os confrontos da 1ª fase de mata-mata da Libertadores.");
        }

        var confrontos = new List<Confronto>(classificados.Count / 2);

        for (int i = 0; i < classificados.Count; i += 2)
        {
            confrontos.Add(new Confronto(
                ConfrontoId.New(), classificados[i], classificados[i + 1], competicaoNome, fase.Id, rodadaIndice: 0));
        }

        var rodada = new Rodada(RodadaId.New(), indice: 0, confrontos);
        fase.AdicionarRodada(rodada);
    }

    private static ClubeParticipante ObterClube(
        IReadOnlyDictionary<ClubeParticipanteId, ClubeParticipante> clubesParticipantes, ClubeParticipanteId id)
    {
        if (!clubesParticipantes.TryGetValue(id, out var clube))
        {
            throw new ArgumentException(
                $"Clube participante {id.Value} não encontrado em '{nameof(clubesParticipantes)}'.",
                nameof(clubesParticipantes));
        }

        return clube;
    }

    // ──────────────────────────────
    // Tarefa 9.11 — Rejogabilidade (RF-01)
    // ──────────────────────────────

    /// <summary>
    /// Inicia e executa uma NOVA temporada completa — Draft → Team Setup →
    /// Calendário/Rodadas → Encerramento — criando internamente todas as
    /// instâncias frescas da execução: nova <see cref="Temporada"/> (seed
    /// informado), novo <see cref="RandomEngine"/> (seed), novo
    /// <see cref="InProcessEventBus"/> e novos <see cref="ClubeParticipante"/>s
    /// (CA1). O fluxo em si reaproveita 100% das etapas já existentes
    /// (<see cref="ExecutarDraft"/>, <see cref="ExecutarTeamSetup"/> headless,
    /// <see cref="GerarCalendario"/> e <see cref="ExecutarTemporadaCompleta"/>) —
    /// nenhuma lógica de inicialização de temporada é duplicada.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>CA1 (reutilização sem duplicação):</b> a sequência interna replica
    /// exatamente o caminho headless da Sprint 8/9 usando os métodos públicos
    /// já existentes do orquestrador. O Draft é executado integralmente pelo
    /// <see cref="IDraftOrchestrator"/> (sem <c>usuarioClubeId</c>, IA para
    /// todos — transita a nova temporada para <see cref="SeasonState.EmAndamento"/>),
    /// o Team Setup roda com <c>headlessTotal = true</c> e o
    /// calendário/execução/encerramento são delegados a
    /// <see cref="GerarCalendario"/> e <see cref="ExecutarTemporadaCompleta"/>.
    /// </para>
    /// <para>
    /// <b>CA2 (nenhum vazamento de estado entre execuções):</b> os
    /// <see cref="ClubeParticipante"/>s são criados novos a partir de
    /// <paramref name="clubesBase"/> (o elenco de um participante só pode ser
    /// preenchido uma vez — <c>ELENCO_ALREADY_FILLED</c> —, portanto instâncias
    /// da temporada anterior nunca são reutilizadas). Os acumuladores
    /// (<see cref="Stats.EstatisticaAggregator"/> e <see cref="DebugInspector"/>)
    /// são criados e assinados ao bus novo nesta chamada (mesmo padrão do
    /// composition root das Tarefas 9.4/9.7), começando vazios — o log/estado
    /// da temporada anterior não vaza. Ao final, <see cref="Resumo"/> e
    /// <see cref="RelatorioDebug"/> do orquestrador são substituídos pelo
    /// estado da nova temporada.
    /// </para>
    /// <para>
    /// <b>Retorno:</b> um <see cref="NovaTemporada"/> reúne todo o estado
    /// fresco da execução (temporada, calendário, torneios, participantes,
    /// engine, bus, acumuladores e o resumo já composto no encerramento).
    /// </para>
    /// </remarks>
    /// <param name="seed">
    /// Seed informado da nova temporada (também usado como seed do motor
    /// mestre, ADR-006). Seeds diferentes → temporadas/resultados
    /// independentes; o mesmo seed reproduz a mesma temporada (RN-30).
    /// </param>
    /// <param name="clubesBase">Clubes de base do mundo participantes da nova temporada.</param>
    /// <param name="formacao">Formação usada por todos os clubes da nova temporada.</param>
    /// <param name="jogadoresDoMundo">Pool global de jogadores do mundo (insumo do Draft).</param>
    /// <param name="montarTorneios">
    /// Costura de nível App que distribui os clubes (já com elenco definido
    /// pelo Draft) nos três torneios da temporada — mesma responsabilidade
    /// que já cabe ao chamador do loop (Tarefa 8.5). Nunca reimplementada aqui.
    /// </param>
    /// <param name="modoDebug">Repassado a <see cref="ExecutarTemporadaCompleta"/> (RF-28).</param>
    /// <exception cref="ArgumentNullException">Quando um argumento obrigatório é nulo.</exception>
    /// <exception cref="InvalidOperationException">
    /// Lançada quando o Draft da nova temporada falha — a nova temporada nunca
    /// avança silenciosamente para as etapas seguintes (RN-10).
    /// </exception>
    public NovaTemporada IniciarNovaTemporada(
        int seed,
        IReadOnlyList<Clube> clubesBase,
        Formacao formacao,
        IReadOnlyList<Jogador> jogadoresDoMundo,
        Func<IReadOnlyList<ClubeParticipante>, TorneiosParticipantes> montarTorneios,
        bool modoDebug = false)
    {
        ArgumentNullException.ThrowIfNull(clubesBase);
        ArgumentNullException.ThrowIfNull(jogadoresDoMundo);
        ArgumentNullException.ThrowIfNull(montarTorneios);

        // CA2: estado 100% fresco por execução — nova Temporada, novo motor,
        // novo bus e novos acumuladores (nunca reaproveita a instância da
        // temporada anterior, nem o conjunto corrente herdado do construtor —
        // BF9-13: a partir daqui, EventBus/EstatisticaAggregator/InspectorDebug
        // deste orquestrador passam a refletir esta nova temporada).
        var temporada = new Temporada((ulong)seed);
        var seasonEngine = new RandomEngine(seed);
        var (eventBus, agregadorEstatisticas, inspectorDebug) = CriarConjuntoFresco();

        EventBus = eventBus;
        EstatisticaAggregator = agregadorEstatisticas;
        InspectorDebug = inspectorDebug;

        // CA1/CA2: ClubeParticipantes novos por temporada — o elenco de um
        // participante só é preenchido uma vez (ELENCO_ALREADY_FILLED), então
        // instâncias da execução anterior nunca são reutilizadas. O Draft
        // preserva a ordem de entrada.
        var participantes = clubesBase
            .Select(clube => new ClubeParticipante(clube, formacao))
            .ToList();

        var pool = DraftPool.Criar(participantes, jogadoresDoMundo);

        var draftResult = ExecutarDraft(participantes, temporada, pool, seasonEngine);
        if (draftResult.IsFailure)
        {
            throw new InvalidOperationException(
                $"Falha ao iniciar a nova temporada (seed {seed}): o Draft não foi concluído (RF-01/RF-03): " +
                $"{draftResult.Error.Message}");
        }

        var clubesComElenco = draftResult.Value.Clubes;

        ExecutarTeamSetup(clubesComElenco, temporada, headlessTotal: true);

        var torneios = montarTorneios(clubesComElenco);
        var clubesParticipantes = clubesComElenco.ToDictionary(clube => clube.Id, clube => clube);

        var calendario = GerarCalendario(temporada, torneios, seasonEngine);

        ExecutarTemporadaCompleta(
            temporada,
            calendario,
            torneios,
            clubesParticipantes,
            seasonEngine,
            eventBus,
            agregadorEstatisticas,
            inspectorDebug,
            modoDebug);

        return new NovaTemporada(
            temporada,
            calendario,
            torneios,
            clubesParticipantes,
            seasonEngine,
            eventBus,
            agregadorEstatisticas,
            inspectorDebug,
            ObterResumoDeTemporada(temporada));
    }
}
