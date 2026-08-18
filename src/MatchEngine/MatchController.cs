using System;
using System.Collections.Generic;
using FutSimulator.Core;
using FutSimulator.Season;
using FutSimulator.World;

namespace FutSimulator.MatchEngine;

/// <summary>
/// Orquestrador do fluxo completo de uma partida.
/// Gerencia o setup, tick loop (Perception → Decision → Movement/Ball → Rules → EventBus)
/// e o encerramento, produzindo um <see cref="MatchResult"/> imutável.
/// </summary>
internal sealed class MatchController
{
    // ---------------------------------------------------------------
    // Constantes
    // ---------------------------------------------------------------

    /// <summary>Segundos de jogo por tick (padrão: 15s).</summary>
    private const int SegundosPorTick = 15;

    /// <summary>Velocidade base para passes (unidades/tick).</summary>
    private const double VelocidadeBasePasse = 3.0;

    /// <summary>Velocidade base para finalizações (unidades/tick).</summary>
    private const double VelocidadeBaseFinalizacao = 5.0;

    /// <summary>Limiar para considerar bola dentro do gol (eixo X).</summary>
    private const double LimiarGolX = 0.5;

    /// <summary>Posição Y mínima do gol.</summary>
    private const double GolYMin = 30.0;

    /// <summary>Posição Y máxima do gol.</summary>
    private const double GolYMax = 70.0;

    /// <summary>Bola no centro do campo (X) após gol.</summary>
    private const double BolaCentroX = 50.0;

    /// <summary>Bola no centro do campo (Y) após gol.</summary>
    private const double BolaCentroY = 34.0;

    // ---------------------------------------------------------------
    // Executar
    // ---------------------------------------------------------------

    /// <summary>
    /// Executa a partida completa: setup → tick loop → encerramento.
    /// </summary>
    /// <param name="request">Configuração da partida (clubes, escalações, seed).</param>
    /// <param name="formacaoMandante">Formação tática do clube mandante.</param>
    /// <param name="formacaoVisitante">Formação tática do clube visitante.</param>
    /// <param name="matchEngine">Gerador de aleatoriedade para a partida.</param>
    /// <param name="eventBus">Barramento de eventos para publicação.</param>
    /// <param name="knockoutRules">
    /// Regras de mata-mata. Se não-nulo e a partida terminar empatada, a Match Engine
    /// executa prorrogação (se <c>TemProrrogacao</c>) e/ou disputa de pênaltis
    /// (se <c>TemPenaltis</c>). A Match Engine apenas <b>lê</b> estas configurações.
    /// </param>
    /// <param name="atributosProvider">
    /// Fornecedor de atributos por índice de jogador, usado na disputa de pênaltis
    /// e na Utility AI/Probability Engine. Se <c>null</c>, usa atributos neutros.
    /// </param>
    /// <param name="modoDebug">
    /// Quando <c>true</c>, a Utility AI e a Probability Engine anexam metadados
    /// de decisão/resolução aos eventos de ação (RF-28). Padrão: <c>false</c>.
    /// </param>
    /// <returns>Resultado imutável da partida.</returns>
    internal MatchResult Executar(
        MatchSetupRequest request,
        Formacao formacaoMandante,
        Formacao formacaoVisitante,
        IRandomEngine matchEngine,
        IEventBus eventBus,
        KnockoutRules? knockoutRules = null,
        AtributosJogadorProvider? atributosProvider = null,
        bool modoDebug = false)
    {
        // ---- Validação (B-16) ----
        if (matchEngine is null)
            throw new ArgumentNullException(nameof(matchEngine));
        if (eventBus is null)
            throw new ArgumentNullException(nameof(eventBus));
        if (formacaoMandante.Slots is null || formacaoMandante.Slots.Count < 11)
            throw new ArgumentException("Formação mandante inválida.", nameof(formacaoMandante));
        if (formacaoVisitante.Slots is null || formacaoVisitante.Slots.Count < 11)
            throw new ArgumentException("Formação visitante inválida.", nameof(formacaoVisitante));

        // ---- Setup ----
        var state = MatchState.Criar(request, formacaoMandante, formacaoVisitante, matchEngine);
        var rulesEngine = new RulesEngine(modoDebug: modoDebug);
        rulesEngine.IniciarPartida(state);

        // ---- Sistemas stateless ----
        var perception = new PerceptionSystem();
        var movement = new MovementEngine();
        var ballEngine = new BallEngine();
        var probabilityEngine = new ProbabilityEngine();

        // Fornecedor de atributos por jogador (fallback: neutros 50).
        var atributosProviderFinal = atributosProvider ?? AtributosNeutros;

        // Utility AI (T5.1-T5.3): um sistema de decisão por jogador, derivado
        // da formação (posição → função tática), identidade do clube e atributos.
        // As instâncias são cacheadas para todo o jogo; a fadiga flui a cada
        // tick via PerceptionContext.FadigaAtual (não é parâmetro de construção).
        var funcoesMandante = new FuncaoTatica[11];
        for (int i = 0; i < 11; i++)
            funcoesMandante[i] = ConverterPosicaoEmFuncao(formacaoMandante.Slots[i].Posicao);

        var funcoesVisitante = new FuncaoTatica[11];
        for (int i = 0; i < 11; i++)
            funcoesVisitante[i] = ConverterPosicaoEmFuncao(formacaoVisitante.Slots[i].Posicao);

        var utilityAIs = new UtilityAIDecisionSystem[22];
        for (int i = 0; i < 22; i++)
        {
            bool isMandante = i < 11;
            var (tec, fis, men) = atributosProviderFinal(i);

            utilityAIs[i] = new UtilityAIDecisionSystem(
                tec, fis, men,
                isMandante ? funcoesMandante[i] : funcoesVisitante[i - 11],
                isMandante ? request.TeamIdentityMandante : request.TeamIdentityVisitante,
                fadigaAtual: 0,
                modoDebug);
        }

        // Sistema de fadiga intra-partida (RN-13). Usa um contexto aleatório
        // próprio (Derive) para não consumir o fluxo principal (RN-30).
        var fatigueSystem = new FatigueSystem(matchEngine.Derive("fatigue"));

        // ---- Acumulador de eventos para o MatchResult ----
        var todosEventos = new List<EventoDePartida>();

        // ---- Decisões completas da Utility AI por tick (T5.12, apenas modo debug) ----
        Dictionary<long, List<AcaoCandidata>>? decisoesCompletas = null;
        if (modoDebug)
            decisoesCompletas = new Dictionary<long, List<AcaoCandidata>>();

        // Publica eventos iniciais (ApitoInicial)
        PublicarEventosTick(state, eventBus, todosEventos);

        // ---- Tick loop ----
        bool partidaEncerrada = false;
        bool acrescimosPrimeiroTempoProcessados = false;
        bool acrescimosSegundoTempoProcessados = false;
        bool acrescimosProrrogacaoPrimeiroProcessados = false;
        bool acrescimosProrrogacaoSegundoProcessados = false;
        bool prorrogacaoJogada = false;
        bool fimProrrogacaoPublicado = false;
        bool penaltisJogados = false;
        string? placarPenaltisStr = null;
        int totalTicks = 0;

        while (!partidaEncerrada)
        {
            bool emProrrogacao = prorrogacaoJogada && !fimProrrogacaoPublicado;

            // 0a. Simular acréscimos do primeiro tempo / primeiro período da prorrogação
            if (state.Relogio.PrimeiroTempo)
            {
                bool disparaPrimeiroPeriodo = emProrrogacao
                    ? !acrescimosProrrogacaoPrimeiroProcessados
                    : !acrescimosPrimeiroTempoProcessados;

                if (disparaPrimeiroPeriodo
                    && state.Relogio.TempoDecorridoSegundos >= (state.Relogio.TempoTotalSegundos / 2) - SegundosPorTick)
                {
                    rulesEngine.SimularAcrescimos(state, matchEngine);
                    if (emProrrogacao)
                        acrescimosProrrogacaoPrimeiroProcessados = true;
                    else
                        acrescimosPrimeiroTempoProcessados = true;
                }
            }

            // 1. Avançar relógio
            Clock clock = state.Relogio.AvancarTick(SegundosPorTick);
            state.Relogio = clock;

            // 2. Percepção + Decisão + Movimento para cada jogador em campo
            var snapshot = state.ClonarParaPercepcao();
            var decisoes = new List<DecisaoJogador>(22);

            for (int i = 0; i < 22; i++)
            {
                if (!state.Jogadores[i].EmCampo || state.Jogadores[i].Suspenso)
                {
                    decisoes.Add(default);
                    continue;
                }

                // Percepção
                var contexto = perception.Perceber(snapshot, i);

                // Decisão (Utility AI — substitui o PlaceholderDecisionSystem)
                var decisao = utilityAIs[i].Decidir(contexto, matchEngine);
                decisoes.Add(decisao);

                // Coleta as candidaturas completas do tick (T5.12 — debug)
                if (decisoesCompletas is not null
                    && utilityAIs[i].UltimosCandidatos is { Count: > 0 } candidatos)
                {
                    long timestampTick = state.Relogio.TempoDecorridoSegundos * 1000L;
                    if (!decisoesCompletas.TryGetValue(timestampTick, out var listaTick))
                    {
                        listaTick = new List<AcaoCandidata>();
                        decisoesCompletas[timestampTick] = listaTick;
                    }

                    listaTick.AddRange(candidatos);
                }

                // Movimento do jogador
                movement.MoverJogador(state, i, decisao.AlvoX, decisao.AlvoY, decisao.Intensidade);

                // --- Processa ações da bola para o jogador que está com ela ---
                if (JogadorTemABola(state, i))
                {
                    ExecutarAcaoComBola(
                        state, i, decisao, contexto, matchEngine,
                        ballEngine, rulesEngine, probabilityEngine,
                        atributosProviderFinal, request, modoDebug);
                }
            }

            // 2.5. Atualizar fadiga (RN-13): acumula por ação/distância, nunca diminui
            fatigueSystem.AtualizarFadiga(state, decisoes);

            // 3. Resolver posse após eventos da bola
            ballEngine.ResolverPosseAposEvento(state);

            // 4. Aplicar regras (tempo, posse)
            rulesEngine.ProcessarTick(state, state.EventosTickCorrente);

            // --- Simular acréscimos do segundo tempo / segundo período da prorrogação ---
            if (!state.Relogio.PrimeiroTempo)
            {
                bool disparaSegundoPeriodo = emProrrogacao
                    ? !acrescimosProrrogacaoSegundoProcessados
                    : !acrescimosSegundoTempoProcessados;

                if (disparaSegundoPeriodo
                    && state.Relogio.TempoDecorridoSegundos >= state.Relogio.TempoTotalSegundos - SegundosPorTick)
                {
                    rulesEngine.SimularAcrescimos(state, matchEngine);
                    if (emProrrogacao)
                        acrescimosProrrogacaoSegundoProcessados = true;
                    else
                        acrescimosSegundoTempoProcessados = true;
                }
            }

            // 5. Publicar eventos do tick no EventBus
            PublicarEventosTick(state, eventBus, todosEventos);

            // 6. Verificar condições de encerramento
            if (state.Relogio.PartidaEncerrada)
            {
                bool precisaDecisao = knockoutRules != null
                    && state.Placar.Mandante == state.Placar.Visitante;

                if (precisaDecisao && !prorrogacaoJogada && knockoutRules!.TemProrrogacao)
                {
                    // Prorrogação: reseta regras, publica InicioProrrogacao e continua o loop
                    prorrogacaoJogada = true;
                    rulesEngine.PrepararProrrogacao();
                    IniciarProrrogacao(state, knockoutRules.MinutosProrrogacao, modoDebug);
                }
                else if (precisaDecisao && !penaltisJogados && knockoutRules!.TemPenaltis)
                {
                    // Disputa de pênaltis após prorrogação (ou tempo normal sem prorrogação)
                    penaltisJogados = true;

                    if (prorrogacaoJogada && !fimProrrogacaoPublicado)
                    {
                        fimProrrogacaoPublicado = true;
                        PublicarFimProrrogacao(state, eventBus, todosEventos, modoDebug);
                    }

                    var handler = new KnockoutRulesHandler();
                    var placarPenaltis = handler.ExecutarDisputaPenaltis(
                        state, matchEngine, eventBus, todosEventos, atributosProvider, modoDebug);
                    placarPenaltisStr = $"{placarPenaltis.Mandante}x{placarPenaltis.Visitante}";
                    partidaEncerrada = true;
                }
                else
                {
                    if (prorrogacaoJogada && !fimProrrogacaoPublicado)
                    {
                        fimProrrogacaoPublicado = true;
                        PublicarFimProrrogacao(state, eventBus, todosEventos, modoDebug);
                    }

                    partidaEncerrada = true;
                }
            }

            totalTicks++;
        }

        // ---- Encerramento ----
        rulesEngine.FinalizarPartida(state);
        PublicarEventosTick(state, eventBus, todosEventos);

        // ---- Construir MatchResult ----
        var motivo = penaltisJogados
            ? MotivoEncerramento.Penaltis
            : prorrogacaoJogada
                ? MotivoEncerramento.Prorrogacao
                : MotivoEncerramento.TempoNormal;

        return new MatchResult(
            placarFinal: state.Placar,
            eventos: todosEventos,
            motivoEncerramento: motivo,
            totalTicksExecutados: totalTicks,
            duracaoReal: TimeSpan.FromSeconds(state.Relogio.TempoRealSegundos),
            placarPenaltis: placarPenaltisStr,
            decisoesCompletas: decisoesCompletas);
    }

    // ---------------------------------------------------------------
    // Prorrogação
    // ---------------------------------------------------------------

    /// <summary>
    /// Inicia a prorrogação: publica <see cref="TipoEvento.InicioProrrogacao"/>
    /// e reinicia o relógio para <paramref name="minutosProrrogacao"/> minutos
    /// totais (2 períodos de <c>minutos/2</c>), preservando o tempo real
    /// acumulado. A fadiga dos jogadores não é resetada (RN-13).
    /// </summary>
    private static void IniciarProrrogacao(
        MatchState state, int minutosProrrogacao, bool modoDebug)
    {
        long timestamp = state.Relogio.TempoRealSegundos * 1000L;
        int minutosPorTempo = minutosProrrogacao / 2;

        state.EventosTickCorrente.Add(new EventoDePartida(
            timestampTick: timestamp,
            tipo: TipoEvento.InicioProrrogacao,
            autorId: null,
            alvoId: null,
            clubeId: null,
            matchId: state.MatchId,
            posX: 50,
            posY: 34,
            descricao: "Início da prorrogação!",
            metadata: modoDebug ? new Dictionary<string, object>
            {
                ["minutos_por_tempo"] = minutosPorTempo,
                ["tempo_total_minutos"] = minutosProrrogacao
            } : null));

        // Relógio da prorrogação: reinicia o tempo decorrido, preserva o real
        state.Relogio = new Clock(
            tempoTotalSegundos: minutosProrrogacao * 60,
            tempoDecorridoSegundos: 0,
            tempoRealSegundos: state.Relogio.TempoRealSegundos,
            acrescimosSegundos: 0,
            primeiroTempo: true,
            partidaEncerrada: false);
    }

    /// <summary>
    /// Publica <see cref="TipoEvento.FimProrrogacao"/> com metadados de tempo.
    /// </summary>
    private static void PublicarFimProrrogacao(
        MatchState state,
        IEventBus eventBus,
        List<EventoDePartida> todosEventos,
        bool modoDebug)
    {
        long timestamp = state.Relogio.TempoRealSegundos * 1000L;

        state.EventosTickCorrente.Add(new EventoDePartida(
            timestampTick: timestamp,
            tipo: TipoEvento.FimProrrogacao,
            autorId: null,
            alvoId: null,
            clubeId: null,
            matchId: state.MatchId,
            posX: 50,
            posY: 34,
            descricao: "Fim da prorrogação!",
            metadata: modoDebug ? new Dictionary<string, object>
            {
                ["minutos_jogados"] = 30
            } : null));

        PublicarEventosTick(state, eventBus, todosEventos);
    }

    // ---------------------------------------------------------------
    // Processamento de ações com a bola
    // ---------------------------------------------------------------

    /// <summary>
    /// Processa a ação de um jogador que está com a posse da bola.
    /// A ação é resolvida pela <see cref="ProbabilityEngine"/> (sucesso/falha,
    /// T5.4) e executada aplicando o resultado no estado (T5.11).
    /// </summary>
    private void ExecutarAcaoComBola(
        MatchState state,
        int indiceJogador,
        DecisaoJogador decisao,
        PerceptionContext contexto,
        IRandomEngine matchEngine,
        BallEngine ballEngine,
        RulesEngine rulesEngine,
        ProbabilityEngine probabilityEngine,
        AtributosJogadorProvider atributosProvider,
        MatchSetupRequest request,
        bool modoDebug)
    {
        var (tec, fis, men) = atributosProvider(indiceJogador);

        // Probability Engine: resolve sucesso/falha da ação (determinístico, RN-30)
        var resultado = probabilityEngine.Resolver(
            decisao.Acao, contexto, tec, fis, men, matchEngine, modoDebug);

        switch (decisao.Acao)
        {
            case TipoAcao.Passe:
                ExecutarPasse(state, indiceJogador, decisao, contexto, matchEngine,
                    ballEngine, rulesEngine, resultado, modoDebug);
                break;

            case TipoAcao.Finalizar:
                ExecutarFinalizacao(state, indiceJogador, decisao, matchEngine,
                    ballEngine, resultado, modoDebug);
                break;

            case TipoAcao.Conduzir:
                ExecutarConduzir(state, indiceJogador, contexto, matchEngine,
                    ballEngine, rulesEngine, resultado, atributosProvider, request);
                break;

            default:
                // Cruzar/Virar e demais ações com posse: mantém a bola com o jogador
                ballEngine.MoverBolaComJogador(state, indiceJogador);
                break;
        }
    }

    /// <summary>
    /// Executa um passe: calcula a força na direção do alvo e aplica à bola.
    /// Se a Probability Engine resolver <see cref="ResultadoTipo.Falha"/>, a bola
    /// fica solta (posse re-resolvida por <see cref="BallEngine.ResolverPosseAposEvento"/>).
    /// No sucesso, verifica impedimento no receptor provável (OffsideDetector).
    /// </summary>
    private void ExecutarPasse(
        MatchState state,
        int indiceJogador,
        DecisaoJogador decisao,
        PerceptionContext contexto,
        IRandomEngine matchEngine,
        BallEngine ballEngine,
        RulesEngine rulesEngine,
        ResultadoAcao resultado,
        bool modoDebug)
    {
        var jogador = state.Jogadores[indiceJogador];
        long timestamp = state.Relogio.TempoDecorridoSegundos * 1000L;

        // Calcula direção normalizada do passe
        double dx = decisao.AlvoX - state.Bola.X;
        double dy = decisao.AlvoY - state.Bola.Y;
        double dist = Math.Sqrt(dx * dx + dy * dy);

        if (dist < 0.1)
            return; // passe muito curto, ignora

        // Passe mal-sucedido (interceptado): bola fica solta, sem evento.
        if (resultado.Tipo == ResultadoTipo.Falha)
        {
            state.Bola = state.Bola with
            {
                ComBola = false,
                UltimoToque = null,
                VelocidadeX = 0,
                VelocidadeY = 0
            };
            return;
        }

        double forcaX = (dx / dist) * VelocidadeBasePasse;
        double forcaY = (dy / dist) * VelocidadeBasePasse;

        // Bola não está mais com o jogador
        state.Bola = state.Bola with { ComBola = false };

        // Aplica força à bola
        ballEngine.AtualizarBola(state, forcaX, forcaY);

        // Publica evento de passe
        bool isMandante = indiceJogador < 11;

        Dictionary<string, object>? metadata = null;
        if (modoDebug)
        {
            metadata = new Dictionary<string, object>
            {
                { "forca_x", forcaX },
                { "forca_y", forcaY },
                { "acao", "passe" },
                { "resultado", resultado.Tipo.ToString() }
            };
            MesclarMetadataDebug(metadata, decisao.Metadata, resultado.Metadados);
        }

        var eventoPasse = new EventoDePartida(
            timestampTick: timestamp,
            tipo: TipoEvento.Passe,
            autorId: jogador.Id,
            alvoId: null,
            clubeId: isMandante ? state.MandanteId : state.VisitanteId,
            matchId: state.MatchId,
            posX: state.Bola.X,
            posY: state.Bola.Y,
            descricao: isMandante
                ? $"Passe do jogador mandante {jogador.Id}."
                : $"Passe do jogador visitante {jogador.Id}.",
            metadata: metadata);

        state.EventosTickCorrente.Add(eventoPasse);

        // Impedimento no receptor provável do passe (OffsideDetector — T5.6).
        // O receptor é o companheiro mais próximo da nova posição da bola.
        int? receptor = EncontrarCompanheiroMaisProximo(state, indiceJogador, state.Bola.X, state.Bola.Y);
        if (receptor.HasValue)
            rulesEngine.VerificarImpedimento(state, receptor.Value, isExcecao: false);
    }

    /// <summary>
    /// Executa uma finalização: a Probability Engine decide o resultado e a
    /// força aplicada varia conforme ele (Sucesso = força plena + verificação
    /// de gol; SucessoParcial = meia força, sem gol; Falha = chute bloqueado/fora).
    /// </summary>
    private void ExecutarFinalizacao(
        MatchState state,
        int indiceJogador,
        DecisaoJogador decisao,
        IRandomEngine matchEngine,
        BallEngine ballEngine,
        ResultadoAcao resultado,
        bool modoDebug)
    {
        var jogador = state.Jogadores[indiceJogador];
        long timestamp = state.Relogio.TempoDecorridoSegundos * 1000L;

        double dx = decisao.AlvoX - state.Bola.X;
        double dy = decisao.AlvoY - state.Bola.Y;
        double dist = Math.Sqrt(dx * dx + dy * dy);

        if (dist < 0.1)
            return;

        double fatorForca = resultado.Tipo switch
        {
            ResultadoTipo.Falha => 0.0,
            ResultadoTipo.SucessoParcial => 0.5,
            _ => 1.0
        };

        double forcaX = (dx / dist) * VelocidadeBaseFinalizacao * fatorForca;
        double forcaY = (dy / dist) * VelocidadeBaseFinalizacao * fatorForca;

        bool isMandante = indiceJogador < 11;

        // Aplica força à bola primeiro (B-08). Em Falha a força é 0 — a bola
        // fica solta na posição e a posse é re-resolvida no fim do tick.
        state.Bola = state.Bola with { ComBola = false };
        ballEngine.AtualizarBola(state, forcaX, forcaY);

        Dictionary<string, object>? metadata = null;
        if (modoDebug)
        {
            metadata = new Dictionary<string, object>
            {
                { "forca_x", forcaX },
                { "forca_y", forcaY },
                { "distancia_gol", dist },
                { "acao", "finalizar" },
                { "resultado", resultado.Tipo.ToString() }
            };
            MesclarMetadataDebug(metadata, decisao.Metadata, resultado.Metadados);
        }

        // Publica evento de finalização
        var eventoFinalizacao = new EventoDePartida(
            timestampTick: timestamp,
            tipo: TipoEvento.Finalizacao,
            autorId: jogador.Id,
            alvoId: null,
            clubeId: isMandante ? state.MandanteId : state.VisitanteId,
            matchId: state.MatchId,
            posX: state.Bola.X,
            posY: state.Bola.Y,
            descricao: isMandante
                ? $"Finalização do jogador mandante {jogador.Id}!"
                : $"Finalização do jogador visitante {jogador.Id}!",
            metadata: metadata);

        state.EventosTickCorrente.Add(eventoFinalizacao);

        // Gol apenas em chute bem-sucedido (na direção, com força plena)
        bool isGol = resultado.Tipo == ResultadoTipo.Sucesso
            && VerificarGol(state.Bola.X, state.Bola.Y);

        if (isGol)
        {
            // Remove BolaFora event if ball went out while also crossing goal line (Bug 9)
            state.EventosTickCorrente.RemoveAll(e => e.Tipo == TipoEvento.BolaFora);

            bool golMandante = indiceJogador < 11;
            state.Placar = golMandante
                ? state.Placar.IncrementarMandante()
                : state.Placar.IncrementarVisitante();

            var eventoGol = new EventoDePartida(
                timestampTick: timestamp,
                tipo: TipoEvento.Gol,
                autorId: jogador.Id,
                alvoId: null,
                clubeId: golMandante ? state.MandanteId : state.VisitanteId,
                matchId: state.MatchId,
                posX: state.Bola.X,
                posY: state.Bola.Y,
                descricao: golMandante
                    ? $"Gol do mandante ({jogador.Id})!"
                    : $"Gol do visitante ({jogador.Id})!",
                metadata: modoDebug ? new Dictionary<string, object>
                {
                    { "gol_mandante", golMandante },
                    { "placar_mandante", state.Placar.Mandante },
                    { "placar_visitante", state.Placar.Visitante }
                } : null);

            state.EventosTickCorrente.Add(eventoGol);

            // Reposiciona bola no centro para o reinício
            state.Bola = state.Bola with
            {
                X = BolaCentroX,
                Y = BolaCentroY,
                VelocidadeX = 0,
                VelocidadeY = 0,
                ComBola = false,
                UltimoToque = null
            };

            // Publica evento de Kickoff (B-09)
            var eventoKickoff = new EventoDePartida(
                timestampTick: timestamp,
                tipo: TipoEvento.ApitoInicial,
                autorId: null,
                alvoId: null,
                clubeId: null,
                matchId: state.MatchId,
                posX: BolaCentroX,
                posY: BolaCentroY,
                descricao: "Reinício após gol.",
                metadata: null);

            state.EventosTickCorrente.Add(eventoKickoff);
        }
    }

    /// <summary>
    /// Executa uma condução (drible): no sucesso a bola acompanha o jogador;
    /// na falha a bola fica solta e o desarme do adversário mais próximo pode
    /// virar falta/cartão/pênalti via <see cref="RulesEngine.ProcessarFalta"/>
    /// (FoulDetector + CardSystem + PenaltyResolver — T5.5/T5.8).
    /// </summary>
    private void ExecutarConduzir(
        MatchState state,
        int indiceJogador,
        PerceptionContext contexto,
        IRandomEngine matchEngine,
        BallEngine ballEngine,
        RulesEngine rulesEngine,
        ResultadoAcao resultado,
        AtributosJogadorProvider atributosProvider,
        MatchSetupRequest request)
    {
        if (resultado.Tipo == ResultadoTipo.Sucesso)
        {
            ballEngine.MoverBolaComJogador(state, indiceJogador);
            return;
        }

        // Drible perdido: bola fica solta, posse re-resolvida no fim do tick.
        state.Bola = state.Bola with
        {
            ComBola = false,
            UltimoToque = null,
            VelocidadeX = 0,
            VelocidadeY = 0
        };

        // Aplica as regras de falta sobre o desarme (FoulDetector + CardSystem).
        int? indiceDefensor = EncontrarAdversarioMaisProximo(state, indiceJogador, 12.0);
        if (!indiceDefensor.HasValue)
            return;

        var (tecDef, fisDef, menDef) = atributosProvider(indiceDefensor.Value);
        var (tecAtk, _, menAtk) = atributosProvider(indiceJogador);

        bool defensorMandante = indiceDefensor.Value < 11;
        int pressao = defensorMandante
            ? request.TeamIdentityMandante.Pressao
            : request.TeamIdentityVisitante.Pressao;

        // Atributos do goleiro do time defensor — permitem elevar a falta
        // na área a pênalti (PenaltyResolver, T5.8).
        int indiceGoleiro = defensorMandante ? 0 : 11;
        var (_, fisGoleiro, menGoleiro) = atributosProvider(indiceGoleiro);

        rulesEngine.ProcessarFalta(
            state,
            indiceDefensor.Value,
            indiceJogador,
            tecDef, fisDef, menDef,
            tecAtk, menAtk,
            pressao,
            contexto.AdversariosProximos,
            matchEngine,
            fisGoleiro,
            menGoleiro);
    }

    // ---------------------------------------------------------------
    // Verificação de gol
    // ---------------------------------------------------------------

    /// <summary>
    /// Verifica se a bola está em posição de gol (dentro da trave).
    /// </summary>
    private static bool VerificarGol(double bolaX, double bolaY)
    {
        // Gol é marcado quando a bola ultrapassa a linha de fundo (X ≤ 0 ou X ≥ 100)
        // e está dentro da altura do gol (Y entre 30 e 70, aproximadamente)
        bool cruzouLinha = bolaX <= LimiarGolX || bolaX >= (100.0 - LimiarGolX);
        bool dentroAlturaGol = bolaY >= GolYMin && bolaY <= GolYMax;

        return cruzouLinha && dentroAlturaGol;
    }

    // ---------------------------------------------------------------
    // Utilitários
    // ---------------------------------------------------------------

    /// <summary>
    /// Converte a <see cref="Posicao"/> de um slot da formação na
    /// <see cref="FuncaoTatica"/> usada pela Utility AI (T5.3).
    /// </summary>
    private static FuncaoTatica ConverterPosicaoEmFuncao(Posicao posicao) => posicao switch
    {
        Posicao.Goleiro => FuncaoTatica.Goleiro,
        Posicao.Zagueiro => FuncaoTatica.Zagueiro,
        Posicao.LateralDireito or Posicao.LateralEsquerdo => FuncaoTatica.LateralApoiador,
        Posicao.VolanteDefensivo => FuncaoTatica.VolanteDefensivo,
        Posicao.Meia => FuncaoTatica.Meia,
        Posicao.MeiaAtacante => FuncaoTatica.MeiaAtacante,
        Posicao.PontaDireita or Posicao.PontaEsquerda => FuncaoTatica.Ponta,
        Posicao.CentroAvante => FuncaoTatica.CentroAvante,
        _ => FuncaoTatica.Padrao
    };

    /// <summary>
    /// Atributos neutros (50) usados quando nenhum <see cref="AtributosJogadorProvider"/>
    /// é fornecido — mesmo fallback da disputa de pênaltis.
    /// </summary>
    private static (AtributosTecnicos, AtributosFisicos, AtributosMentais) AtributosNeutros(int _)
        => (new AtributosTecnicos(50, 50, 50, 50, 50, 50),
            new AtributosFisicos(50, 50, 50, 50),
            new AtributosMentais(50, 50, 50, 50));

    /// <summary>
    /// Encontra o companheiro do mesmo clube mais próximo de um ponto
    /// (usado para identificar o receptor provável de um passe).
    /// </summary>
    private static int? EncontrarCompanheiroMaisProximo(
        MatchState state, int indiceJogador, double bolaX, double bolaY)
    {
        bool isMandante = indiceJogador < 11;
        int inicio = isMandante ? 0 : 11;
        int fim = isMandante ? 10 : 21;

        int? melhor = null;
        double melhorDistancia = double.MaxValue;

        for (int i = inicio; i <= fim; i++)
        {
            if (i == indiceJogador)
                continue;

            var jogador = state.Jogadores[i];
            if (!jogador.EmCampo || jogador.Suspenso)
                continue;

            double d = Math.Sqrt(
                (jogador.X - bolaX) * (jogador.X - bolaX) +
                (jogador.Y - bolaY) * (jogador.Y - bolaY));

            if (d < melhorDistancia)
            {
                melhorDistancia = d;
                melhor = i;
            }
        }

        return melhor;
    }

    /// <summary>
    /// Encontra o adversário mais próximo do jogador dentro de um raio.
    /// </summary>
    private static int? EncontrarAdversarioMaisProximo(
        MatchState state, int indiceJogador, double raio)
    {
        bool isMandante = indiceJogador < 11;
        int inicio = isMandante ? 11 : 0;
        int fim = isMandante ? 21 : 10;

        var referencia = state.Jogadores[indiceJogador];

        int? melhor = null;
        double melhorDistancia = raio;

        for (int i = inicio; i <= fim; i++)
        {
            var jogador = state.Jogadores[i];
            if (!jogador.EmCampo || jogador.Suspenso)
                continue;

            double d = Math.Sqrt(
                (jogador.X - referencia.X) * (jogador.X - referencia.X) +
                (jogador.Y - referencia.Y) * (jogador.Y - referencia.Y));

            if (d <= melhorDistancia)
            {
                melhorDistancia = d;
                melhor = i;
            }
        }

        return melhor;
    }

    /// <summary>
    /// Anexa os metadados de debug da Utility AI (decisão) e da Probability
    /// Engine (resolução) aos metadados do evento de ação (T5.12 — modo debug).
    /// </summary>
    private static void MesclarMetadataDebug(
        Dictionary<string, object> destino,
        Dictionary<string, object>? decisaoMetadata,
        Dictionary<string, object>? resultadoMetadata)
    {
        if (decisaoMetadata is not null)
        {
            foreach (var kvp in decisaoMetadata)
                destino[kvp.Key] = kvp.Value;
        }

        if (resultadoMetadata is not null)
        {
            foreach (var kvp in resultadoMetadata)
                destino[kvp.Key] = kvp.Value;
        }
    }

    /// <summary>
    /// Verifica se o jogador no índice informado está com a posse da bola.
    /// </summary>
    private static bool JogadorTemABola(MatchState state, int indice)
    {
        if (!state.Bola.ComBola || !state.Bola.UltimoToque.HasValue)
            return false;

        return state.Jogadores[indice].Id == state.Bola.UltimoToque.Value;
    }

    /// <summary>
    /// Publica todos os eventos do buffer do state no EventBus e acumula
    /// na lista global para o MatchResult. Em seguida, limpa o buffer.
    /// </summary>
    private static void PublicarEventosTick(
        MatchState state,
        IEventBus eventBus,
        List<EventoDePartida> todosEventos)
    {
        foreach (var evento in state.EventosTickCorrente)
        {
            eventBus.Publish(evento);
            todosEventos.Add(evento);
        }

        state.EventosTickCorrente.Clear();
    }
}
