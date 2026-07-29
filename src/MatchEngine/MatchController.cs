using System;
using System.Collections.Generic;
using FutSimulator.Core;
using FutSimulator.Season;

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
    /// <returns>Resultado imutável da partida.</returns>
    internal MatchResult Executar(
        MatchSetupRequest request,
        Formacao formacaoMandante,
        Formacao formacaoVisitante,
        IRandomEngine matchEngine,
        IEventBus eventBus)
    {
        // ---- Setup ----
        var state = MatchState.Criar(request, formacaoMandante, formacaoVisitante, matchEngine);
        var rulesEngine = new RulesEngine();
        rulesEngine.IniciarPartida(state);

        // ---- Sistemas stateless ----
        var perception = new PerceptionSystem();
        var decisionSystem = new PlaceholderDecisionSystem();
        var movement = new MovementEngine();
        var ballEngine = new BallEngine();

        // ---- Acumulador de eventos para o MatchResult ----
        var todosEventos = new List<EventoDePartida>();

        // Publica eventos iniciais (ApitoInicial)
        PublicarEventosTick(state, eventBus, todosEventos);

        // ---- Simular acréscimos do primeiro tempo ----
        rulesEngine.SimularAcrescimos(state, matchEngine);
        PublicarEventosTick(state, eventBus, todosEventos);

        // ---- Tick loop ----
        bool partidaEncerrada = false;
        int totalTicks = 0;

        while (!partidaEncerrada)
        {
            // 1. Avançar relógio
            Clock clock = state.Relogio.AvancarTick(SegundosPorTick);
            state.Relogio = clock;

            // 2. Percepção + Decisão + Movimento para cada jogador em campo
            var snapshot = state.ClonarParaPercepcao();

            for (int i = 0; i < 22; i++)
            {
                if (!state.Jogadores[i].EmCampo)
                    continue;

                // Percepção
                var contexto = perception.Perceber(snapshot, i);

                // Decisão
                var decisao = decisionSystem.Decidir(contexto, matchEngine);

                // Movimento do jogador
                movement.MoverJogador(state, i, decisao.AlvoX, decisao.AlvoY, decisao.Intensidade);

                // --- Processa ações da bola para o jogador que está com ela ---
                if (JogadorTemABola(state, i))
                {
                    ProcessarAcaoComBola(
                        state, i, decisao, matchEngine,
                        ballEngine, eventBus, todosEventos);
                }
            }

            // 3. Resolver posse após eventos da bola
            ballEngine.ResolverPosseAposEvento(state);

            // 4. Aplicar regras (tempo, posse)
            rulesEngine.ProcessarTick(state, state.EventosTickCorrente);

            // --- Simular acréscimos na transição para o segundo tempo ---
            if (!state.Relogio.PrimeiroTempo && state.Relogio.AcrescimosSegundos == 0)
            {
                rulesEngine.SimularAcrescimos(state, matchEngine);
            }

            // 5. Publicar eventos do tick no EventBus
            PublicarEventosTick(state, eventBus, todosEventos);

            // 6. Verificar condições de encerramento
            if (state.Relogio.PartidaEncerrada)
                partidaEncerrada = true;

            totalTicks++;
        }

        // ---- Encerramento ----
        rulesEngine.FinalizarPartida(state);
        PublicarEventosTick(state, eventBus, todosEventos);

        // ---- Construir MatchResult ----
        return new MatchResult(
            placarFinal: state.Placar,
            eventos: todosEventos,
            motivoEncerramento: MotivoEncerramento.TempoNormal,
            totalTicksExecutados: totalTicks,
            duracaoReal: TimeSpan.FromSeconds(state.Relogio.TempoDecorridoSegundos));
    }

    // ---------------------------------------------------------------
    // Processamento de ações com a bola
    // ---------------------------------------------------------------

    /// <summary>
    /// Processa a ação de um jogador que está com a posse da bola.
    /// </summary>
    private void ProcessarAcaoComBola(
        MatchState state,
        int indiceJogador,
        DecisaoJogador decisao,
        IRandomEngine matchEngine,
        BallEngine ballEngine,
        IEventBus eventBus,
        List<EventoDePartida> todosEventos)
    {
        if (decisao.Acao == "passe")
        {
            ExecutarPasse(state, indiceJogador, decisao, matchEngine, ballEngine);
        }
        else if (decisao.Acao == "finalizar")
        {
            ExecutarFinalizacao(state, indiceJogador, decisao, matchEngine, ballEngine);
        }
        else
        {
            // Conduzir, virar: bola acompanha o jogador
            ballEngine.MoverBolaComJogador(state, indiceJogador);
        }
    }

    /// <summary>
    /// Executa um passe: calcula a força na direção do alvo e aplica à bola.
    /// </summary>
    private void ExecutarPasse(
        MatchState state,
        int indiceJogador,
        DecisaoJogador decisao,
        IRandomEngine matchEngine,
        BallEngine ballEngine)
    {
        var jogador = state.Jogadores[indiceJogador];
        long timestamp = state.Relogio.TempoDecorridoSegundos * 1000L;

        // Calcula direção normalizada do passe
        double dx = decisao.AlvoX - state.Bola.X;
        double dy = decisao.AlvoY - state.Bola.Y;
        double dist = Math.Sqrt(dx * dx + dy * dy);

        if (dist < 0.1)
            return; // passe muito curto, ignora

        double forcaX = (dx / dist) * VelocidadeBasePasse;
        double forcaY = (dy / dist) * VelocidadeBasePasse;

        // Bola não está mais com o jogador
        state.Bola = state.Bola with { ComBola = false };

        // Aplica força à bola
        ballEngine.AtualizarBola(state, forcaX, forcaY);

        // Publica evento de passe
        bool isMandante = indiceJogador < 11;
        var eventoPasse = new EventoDePartida(
            timestampTick: timestamp,
            tipo: TipoEvento.Passe,
            autorId: jogador.Id,
            alvoId: null,
            clubeId: null,
            posX: state.Bola.X,
            posY: state.Bola.Y,
            descricao: isMandante
                ? $"Passe do jogador mandante {jogador.Id}."
                : $"Passe do jogador visitante {jogador.Id}.",
            metadata: new Dictionary<string, object>
            {
                { "forca_x", forcaX },
                { "forca_y", forcaY },
                { "acao", "passe" }
            });

        state.EventosTickCorrente.Add(eventoPasse);
    }

    /// <summary>
    /// Executa uma finalização: calcula a força na direção do gol adversário
    /// e verifica se resultou em gol.
    /// </summary>
    private void ExecutarFinalizacao(
        MatchState state,
        int indiceJogador,
        DecisaoJogador decisao,
        IRandomEngine matchEngine,
        BallEngine ballEngine)
    {
        var jogador = state.Jogadores[indiceJogador];
        long timestamp = state.Relogio.TempoDecorridoSegundos * 1000L;

        // Calcula direção normalizada para o alvo (gol adversário)
        double dx = decisao.AlvoX - state.Bola.X;
        double dy = decisao.AlvoY - state.Bola.Y;
        double dist = Math.Sqrt(dx * dx + dy * dy);

        if (dist < 0.1)
            return;

        double forcaX = (dx / dist) * VelocidadeBaseFinalizacao;
        double forcaY = (dy / dist) * VelocidadeBaseFinalizacao;

        // Calcula posição futura da bola (antes de aplicar decaimento)
        double futuroX = state.Bola.X + forcaX;

        // Bola não está mais com o jogador
        state.Bola = state.Bola with { ComBola = false };

        // Verifica se é gol ANTES de atualizar (a bola ainda está na posição do chute)
        bool isGol = VerificarGol(futuroX, state.Bola.Y + forcaY);

        // Publica evento de finalização
        bool isMandante = indiceJogador < 11;

        var eventoFinalizacao = new EventoDePartida(
            timestampTick: timestamp,
            tipo: TipoEvento.Finalizacao,
            autorId: jogador.Id,
            alvoId: null,
            clubeId: null,
            posX: state.Bola.X,
            posY: state.Bola.Y,
            descricao: isMandante
                ? $"Finalização do jogador mandante {jogador.Id}!"
                : $"Finalização do jogador visitante {jogador.Id}!",
            metadata: new Dictionary<string, object>
            {
                { "forca_x", forcaX },
                { "forca_y", forcaY },
                { "distancia_gol", dist },
                { "acao", "finalizar" }
            });

        state.EventosTickCorrente.Add(eventoFinalizacao);

        // Aplica força à bola (a posição será atualizada)
        ballEngine.AtualizarBola(state, forcaX, forcaY);

        // Verifica gol após a bola se mover
        if (isGol)
        {
            bool golMandante = indiceJogador < 11;
            state.Placar = golMandante
                ? state.Placar.IncrementarMandante()
                : state.Placar.IncrementarVisitante();

            var eventoGol = new EventoDePartida(
                timestampTick: timestamp,
                tipo: TipoEvento.Gol,
                autorId: jogador.Id,
                alvoId: null,
                clubeId: null,
                posX: state.Bola.X,
                posY: state.Bola.Y,
                descricao: golMandante
                    ? $"Gol do mandante ({jogador.Id})!"
                    : $"Gol do visitante ({jogador.Id})!",
                metadata: new Dictionary<string, object>
                {
                    { "gol_mandante", golMandante },
                    { "placar_mandante", state.Placar.Mandante },
                    { "placar_visitante", state.Placar.Visitante }
                });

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
        }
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
