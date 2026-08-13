using System.Linq;
using FutSimulator.CompetitionSystem;
using FutSimulator.Core;
using FutSimulator.Draft;
using FutSimulator.MatchEngine;
using FutSimulator.Season;
using FutSimulator.Stats;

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

    public SeasonLoopOrquestrador(
        IDraftOrchestrator draftOrchestrator,
        IEscalacaoValidator escalacaoValidator,
        IIAEscalacaoGenerator iaEscalacaoGenerator,
        IIATeamIdentityGenerator iaTeamIdentityGenerator,
        CompetitionOrquestrador competitionOrquestrador,
        MataMataOrquestrador mataMataOrquestrador,
        IMatchSetupService matchSetupService,
        Action? aoIniciarExecucaoDeRodada = null)
    {
        _draftOrchestrator = draftOrchestrator ?? throw new ArgumentNullException(nameof(draftOrchestrator));
        _escalacaoValidator = escalacaoValidator ?? throw new ArgumentNullException(nameof(escalacaoValidator));
        _iaEscalacaoGenerator = iaEscalacaoGenerator ?? throw new ArgumentNullException(nameof(iaEscalacaoGenerator));
        _iaTeamIdentityGenerator = iaTeamIdentityGenerator ?? throw new ArgumentNullException(nameof(iaTeamIdentityGenerator));
        _competitionOrquestrador = competitionOrquestrador ?? throw new ArgumentNullException(nameof(competitionOrquestrador));
        _mataMataOrquestrador = mataMataOrquestrador ?? throw new ArgumentNullException(nameof(mataMataOrquestrador));
        _matchSetupService = matchSetupService ?? throw new ArgumentNullException(nameof(matchSetupService));
        _aoIniciarExecucaoDeRodada = aoIniciarExecucaoDeRodada;
    }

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
    /// </remarks>
    public void ExecutarTemporadaCompleta(
        Temporada temporada,
        SeasonCalendario calendario,
        TorneiosParticipantes torneios,
        IReadOnlyDictionary<ClubeParticipanteId, ClubeParticipante> clubesParticipantes,
        IRandomEngine seasonEngine,
        IEventBus eventBus)
    {
        ArgumentNullException.ThrowIfNull(calendario);
        ArgumentNullException.ThrowIfNull(torneios);
        ArgumentNullException.ThrowIfNull(clubesParticipantes);
        ArgumentNullException.ThrowIfNull(seasonEngine);
        ArgumentNullException.ThrowIfNull(eventBus);
        GarantirProntoParaProximaEtapa(temporada);

        bool progrediuNesteCiclo;
        do
        {
            progrediuNesteCiclo = false;

            progrediuNesteCiclo |= ExecutarProximaRodadaBrasileirao(calendario, clubesParticipantes, seasonEngine, eventBus);
            progrediuNesteCiclo |= ExecutarProximaEtapaCopaDoBrasil(
                calendario, torneios, clubesParticipantes, seasonEngine, eventBus);
            progrediuNesteCiclo |= ExecutarProximaEtapaLibertadores(
                calendario, torneios, clubesParticipantes, seasonEngine, eventBus);
        } while (progrediuNesteCiclo);

        if (!calendario.TemporadaCompleta)
        {
            throw new InvalidOperationException(
                "O calendário não pôde ser resolvido por completo (RF-07) — verifique se todos os " +
                "torneios foram gerados corretamente antes de chamar ExecutarTemporadaCompleta.");
        }

        var encerramento = temporada.Encerrar();
        if (encerramento.IsFailure)
        {
            throw new InvalidOperationException(
                $"Falha ao encerrar a temporada após o calendário completo: {encerramento.Error.Message}");
        }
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
        SeasonCalendario calendario,
        Rodada rodada,
        ClassificacaoFase? classificacaoFase,
        IReadOnlyDictionary<ClubeParticipanteId, ClubeParticipante> clubesParticipantes,
        IRandomEngine seasonEngine,
        IEventBus eventBus,
        string contextoId)
    {
        PodeSalvar = false;
        _aoIniciarExecucaoDeRodada?.Invoke();
        try
        {
            var resultados = _competitionOrquestrador.ExecutarRodadaEAtualizarClassificacao(
                rodada, classificacaoFase, clubesParticipantes, seasonEngine, eventBus, contextoId: contextoId);

            RegistrarResultadosEmSeasonRecords(calendario, resultados);

            return resultados;
        }
        finally
        {
            PodeSalvar = true;
        }
    }

    /// <summary>
    /// Tarefa 9.1 — atualiza <see cref="SeasonCalendario.Records"/>
    /// (<see cref="Stats.SeasonRecords"/>, Sprint 6) para cada partida
    /// encerrada de <paramref name="resultados"/>, imediatamente após o
    /// resultado ser conhecido, de qualquer um dos três torneios. Nenhuma
    /// lógica de acumulação é reimplementada aqui — apenas compõe os
    /// argumentos de <see cref="Stats.SeasonRecords.RegistrarPartida"/> a
    /// partir do <see cref="MatchResult"/> já publicado por
    /// <see cref="RodadaOrquestrador"/>.
    /// </summary>
    private static void RegistrarResultadosEmSeasonRecords(
        SeasonCalendario calendario,
        IReadOnlyList<RodadaOrquestrador.ResultadoConfronto> resultados)
    {
        foreach (var resultado in resultados)
        {
            calendario.Records = RegistrarPartidaEmSeasonRecords(
                calendario.Records,
                resultado.Confronto.MandanteId,
                resultado.Confronto.VisitanteId,
                resultado.Resultado.PlacarFinal.Mandante,
                resultado.Resultado.PlacarFinal.Visitante,
                resultado.Resultado.Eventos);
        }
    }

    /// <summary>
    /// Deriva os gols por jogador desta partida via
    /// <see cref="EstatisticaAggregator.DerivarEstatisticasJogadores"/>,
    /// filtrado pelo <see cref="EventoDePartida.MatchId"/> da própria partida
    /// (reaproveita o padrão ADR-009/L15 — segmentação por <c>MatchId</c> —
    /// mesmo quando o log já pertence a uma única partida, como defesa
    /// consistente contra qualquer mistura futura de eventos de partidas
    /// concorrentes), e aplica o resultado a <see cref="Stats.SeasonRecords.RegistrarPartida"/>.
    /// </summary>
    private static SeasonRecords RegistrarPartidaEmSeasonRecords(
        SeasonRecords recordsAtuais,
        ClubeParticipanteId mandanteId,
        ClubeParticipanteId visitanteId,
        int golsMandante,
        int golsVisitante,
        IReadOnlyList<EventoDePartida> eventosDaPartida)
    {
        var matchId = eventosDaPartida.Count > 0 ? eventosDaPartida[0].MatchId : 0UL;
        var eventosSegmentadosPorMatchId = eventosDaPartida.Where(e => e.MatchId == matchId).ToList();

        var estatisticasJogadores = EstatisticaAggregator.DerivarEstatisticasJogadores(eventosSegmentadosPorMatchId);
        var golsPorJogador = estatisticasJogadores
            .Where(kv => kv.Value.Gols > 0)
            .ToDictionary(kv => kv.Key, kv => kv.Value.Gols);

        return recordsAtuais.RegistrarPartida(mandanteId, visitanteId, golsMandante, golsVisitante, golsPorJogador);
    }

    private bool ExecutarProximaRodadaBrasileirao(
        SeasonCalendario calendario,
        IReadOnlyDictionary<ClubeParticipanteId, ClubeParticipante> clubesParticipantes,
        IRandomEngine seasonEngine,
        IEventBus eventBus)
    {
        if (calendario.BrasileiraoConcluido)
        {
            return false;
        }

        var rodada = calendario.Brasileirao.Rodadas[calendario.BrasileiraoCursor];
        ExecutarRodadaComGuardaDePodeSalvar(
            calendario, rodada, calendario.ClassificacaoBrasileirao, clubesParticipantes, seasonEngine, eventBus,
            contextoId: "Brasileirao");

        calendario.BrasileiraoCursor++;
        return true;
    }

    private bool ExecutarProximaEtapaCopaDoBrasil(
        SeasonCalendario calendario,
        TorneiosParticipantes torneios,
        IReadOnlyDictionary<ClubeParticipanteId, ClubeParticipante> clubesParticipantes,
        IRandomEngine seasonEngine,
        IEventBus eventBus)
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
                calendario, rodada, classificacaoFase: null, clubesParticipantes, seasonEngine, eventBus, contextoId: contextoId);

            var lista = calendario.ObterOuCriarConfrontosMataMataCopaDoBrasil(faseAtual.Id);

            foreach (var resultado in resultados)
            {
                lista.Add(new ConfrontoMataMata(faseAtual.Id, resultado.Confronto, jogoUnico: true));
            }

            ResolverEmpatesDaFase(calendario, lista, torneios.ConfigCopaDoBrasil, clubesParticipantes, seasonEngine, eventBus, contextoId);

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
        IEventBus eventBus)
    {
        if (!calendario.LibertadoresGruposResolvidos)
        {
            if (calendario.LibertadoresGruposCursor < calendario.LibertadoresGrupos.Rodadas.Count)
            {
                var rodada = calendario.LibertadoresGrupos.Rodadas[calendario.LibertadoresGruposCursor];
                ExecutarRodadaComGuardaDePodeSalvar(
                    calendario, rodada, calendario.ClassificacaoLibertadoresGrupos, clubesParticipantes, seasonEngine, eventBus,
                    contextoId: "Libertadores_grupos");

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
                calendario, rodada, classificacaoFase: null, clubesParticipantes, seasonEngine, eventBus, contextoId: contextoId);

            var lista = calendario.ObterOuCriarConfrontosMataMataLibertadores(faseAtual.Id);

            foreach (var resultado in resultados)
            {
                lista.Add(new ConfrontoMataMata(faseAtual.Id, resultado.Confronto, jogoUnico: true));
            }

            ResolverEmpatesDaFase(calendario, lista, torneios.ConfigLibertadores, clubesParticipantes, seasonEngine, eventBus, contextoId);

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
        string contextoId)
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

            var resultado = _mataMataOrquestrador.ResolverEmpateAgregado(
                confronto, config.KnockoutRules, request, clubeA.Formacao, clubeB.Formacao, matchRandomEngine, eventBus);

            // Tarefa 9.1 — a partida de desempate também é uma partida
            // encerrada de mata-mata (Copa do Brasil/Libertadores) e deve
            // atualizar SeasonRecords, mesmo padrão das partidas "normais"
            // de RodadaOrquestrador.
            calendario.Records = RegistrarPartidaEmSeasonRecords(
                calendario.Records,
                request.MandanteId,
                request.VisitanteId,
                resultado.PlacarFinal.Mandante,
                resultado.PlacarFinal.Visitante,
                resultado.Eventos);
        }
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
}
