using System;
using System.Collections.Generic;
using FutSimulator.Core;
using FutSimulator.Season;

using FutSimulator.World;

namespace FutSimulator.MatchEngine;

/// <summary>
/// Aplicação das regras básicas de jogo: tempo (transição entre tempos,
/// acréscimos), posse (registro e publicação de eventos), substituições
/// simplificadas (troca de jogador entre titular e reserva), faltas e
/// cartões (FoulDetector + CardSystem).
/// </summary>
internal sealed class RulesEngine
{
    // ---------------------------------------------------------------
    // Sub-sistemas
    // ---------------------------------------------------------------

    private readonly FoulDetector _foulDetector;
    private readonly CardSystem _cardSystem;
    private readonly OffsideDetector _offsideDetector;
    private readonly SetPieceResolver _setPieceResolver;
    private readonly PenaltyResolver _penaltyResolver;

    /// <summary>
    /// Quando <c>true</c>, os eventos gerados carregam metadados operacionais
    /// e de debug (T5.12). Quando <c>false</c>, <see cref="EventoDePartida.Metadata"/>
    /// é sempre <c>null</c> (zero overhead de alocação — AC-4).
    /// </summary>
    private readonly bool _modoDebug;

    // ---------------------------------------------------------------
    // Estado interno de rastreamento
    // ---------------------------------------------------------------

    /// <summary>Último valor de posse registrado — usado para detectar mudanças.</summary>
    private Possession _ultimaPosse = Possession.Nenhum;

    /// <summary>
    /// <c>true</c> após processar a transição para o segundo tempo
    /// (InicioSegundoTempo + inversão de lados).
    /// </summary>
    private bool _inicioSegundoTempoProcessado;

    public RulesEngine()
        : this(false)
    {
    }

    public RulesEngine(bool modoDebug)
        : this(new FoulDetector(), new CardSystem(), new OffsideDetector(),
               new SetPieceResolver(), new PenaltyResolver(), modoDebug)
    {
    }

    public RulesEngine(FoulDetector foulDetector, CardSystem cardSystem, bool modoDebug = false)
        : this(foulDetector, cardSystem, new OffsideDetector(),
               new SetPieceResolver(), new PenaltyResolver(), modoDebug)
    {
    }

    public RulesEngine(FoulDetector foulDetector, CardSystem cardSystem, OffsideDetector offsideDetector, bool modoDebug = false)
        : this(foulDetector, cardSystem, offsideDetector,
               new SetPieceResolver(), new PenaltyResolver(), modoDebug)
    {
    }

    public RulesEngine(
        FoulDetector foulDetector,
        CardSystem cardSystem,
        OffsideDetector offsideDetector,
        SetPieceResolver setPieceResolver,
        bool modoDebug = false)
        : this(foulDetector, cardSystem, offsideDetector,
               setPieceResolver, new PenaltyResolver(), modoDebug)
    {
    }

    public RulesEngine(
        FoulDetector foulDetector,
        CardSystem cardSystem,
        OffsideDetector offsideDetector,
        SetPieceResolver setPieceResolver,
        PenaltyResolver penaltyResolver,
        bool modoDebug = false)
    {
        _foulDetector = foulDetector ?? throw new ArgumentNullException(nameof(foulDetector));
        _cardSystem = cardSystem ?? throw new ArgumentNullException(nameof(cardSystem));
        _offsideDetector = offsideDetector ?? throw new ArgumentNullException(nameof(offsideDetector));
        _setPieceResolver = setPieceResolver ?? throw new ArgumentNullException(nameof(setPieceResolver));
        _penaltyResolver = penaltyResolver ?? throw new ArgumentNullException(nameof(penaltyResolver));
        _modoDebug = modoDebug;
    }

    /// <summary>
    /// Prepara a máquina de regras para a prorrogação: reseta o rastreamento
    /// de transição de tempo (para que a troca de lados entre os 2 períodos
    /// da prorrogação seja processada novamente) e o rastreador de posse.
    /// Os cartões amarelos do tempo normal são mantidos; expulsos não voltam.
    /// </summary>
    internal void PrepararProrrogacao()
    {
        _inicioSegundoTempoProcessado = false;
        _ultimaPosse = Possession.Nenhum;
    }

    // ---------------------------------------------------------------
    // ProcessarTick — executado a cada tick
    // ---------------------------------------------------------------

    /// <summary>
    /// Processa as regras ao final de cada tick.
    /// </summary>
    /// <param name="state">Estado mutável da partida.</param>
    /// <param name="eventosTick">Eventos gerados por outros sistemas neste tick.</param>
    internal void ProcessarTick(MatchState state, IList<EventoDePartida> eventosTick)
    {
        // Ordem importa: posse primeiro, depois set pieces, depois tempo
        ProcessarPosse(state);
        ProcessarSetPieces(state);
        ProcessarTempo(state);
    }

    /// <summary>
    /// Processa uma falta a partir de um desarme mal-sucedido.
    /// Avalia se há falta (FoulDetector), aplica cartão se couber (CardSystem),
    /// atualiza <see cref="BallState"/> e <see cref="PlayerState"/>,
    /// e gera os eventos <see cref="TipoEvento.Falta"/>, <see cref="TipoEvento.CartaoAmarelo"/>
    /// ou <see cref="TipoEvento.CartaoVermelho"/>.
    /// </summary>
    /// <returns><c>true</c> se falta foi marcada.</returns>
    internal bool ProcessarFalta(
        MatchState state,
        int indiceDefensor,
        int indiceAtacante,
        AtributosTecnicos tecnicosDefensor,
        AtributosFisicos fisicosDefensor,
        AtributosMentais mentaisDefensor,
        AtributosTecnicos tecnicosAtacante,
        AtributosMentais mentaisAtacante,
        int pressaoIdentity,
        int adversariosProximos,
        IRandomEngine random,
        AtributosFisicos? fisicosGoleiro = null,
        AtributosMentais? mentaisGoleiro = null)
    {
        var defensor = state.Jogadores[indiceDefensor];
        bool isMandante = indiceDefensor < 11;

        // Lado que o time do defensor defende no tempo atual da partida.
        // Mandante ataca direita no 1º tempo (ver VerificarImpedimento/SetPieceResolver),
        // logo defende esquerda no 1º tempo e direita no 2º tempo (e vice-versa
        // para o visitante).
        bool defensorDefendeDireita = isMandante
            ? !state.Relogio.PrimeiroTempo
            : state.Relogio.PrimeiroTempo;

        bool foul = _foulDetector.DetectarFalta(
            fisicosDefensor.Forca,
            mentaisDefensor.Agressividade,
            tecnicosAtacante.Drible,
            defensor.X, defensor.Y,
            defensorDefendeDireita,
            pressaoIdentity,
            adversariosProximos,
            random);

        if (!foul)
            return false;

        long timestamp = state.Relogio.TempoDecorridoSegundos * 1000L;

        // Check if foul is inside penalty area
        bool naArea = FoulDetector.EstaNaArea(defensor.X, defensor.Y, defensorDefendeDireita);

        if (naArea && fisicosGoleiro is not null && mentaisGoleiro is not null)
        {
            // Elevate to penalty — find cobrador e goleiro
            bool atacanteMandante = indiceAtacante < 11;
            var escalacao = atacanteMandante ? state.EscMandante : state.EscVisitante;
            int indiceGoleiro = isMandante ? 0 : 11;

            // Find the penalty taker
            int indiceCobrador = EncontrarCobradorPenalti(state, escalacao, atacanteMandante)
                                 ?? indiceAtacante; // fallback to fouled player

            var resultadoPenalti = _penaltyResolver.ExecutarCobranca(
                indiceCobrador,
                indiceGoleiro,
                tecnicosAtacante,
                mentaisAtacante,
                fisicosGoleiro,
                mentaisGoleiro,
                random);

            // Parar a bola
            state.Bola = state.Bola with
            {
                VelocidadeX = 0,
                VelocidadeY = 0,
                ComBola = false,
                UltimoToque = null
            };
            state.Posse = Possession.Nenhum;

            double posX = atacanteMandante == state.Relogio.PrimeiroTempo ? 89.0 : 11.0;
            double posY = 34.0;

            state.Bola = state.Bola with { X = posX, Y = posY };
            state.EventosTickCorrente.Add(new EventoDePartida(
                timestamp,
                TipoEvento.Penalti,
                autorId: state.Jogadores[indiceCobrador].Id,
                alvoId: state.Jogadores[indiceGoleiro].Id,
                clubeId: atacanteMandante ? state.MandanteId : state.VisitanteId,
                matchId: state.MatchId,
                posX: posX,
                posY: posY,
                descricao: resultadoPenalti.Descricao,
                metadata: _modoDebug ? new Dictionary<string, object>
                {
                    ["tipo"] = resultadoPenalti.Gol ? "gol" : "perdido",
                    ["resultado"] = resultadoPenalti.Resultado.Tipo.ToString(),
                    ["cobrador"] = state.Jogadores[indiceCobrador].Id.ToString(),
                    ["goleiro"] = state.Jogadores[indiceGoleiro].Id.ToString(),
                    ["motivo_falta"] = "falta_na_area"
                } : null));

            if (resultadoPenalti.Gol)
            {
                var placar = state.Placar;
                state.Placar = atacanteMandante
                    ? new Score(placar.Mandante + 1, placar.Visitante)
                    : new Score(placar.Mandante, placar.Visitante + 1);

                state.EventosTickCorrente.Add(new EventoDePartida(
                    timestamp,
                    TipoEvento.Gol,
                    autorId: state.Jogadores[indiceCobrador].Id,
                    alvoId: null,
                    clubeId: atacanteMandante ? state.MandanteId : state.VisitanteId,
                    matchId: state.MatchId,
                    posX: posX,
                    posY: posY,
                    descricao: $"Gol de pênalti! {state.Jogadores[indiceCobrador].Id} marca!",
                    metadata: _modoDebug ? new Dictionary<string, object>
                    {
                        ["tipo"] = "penalti",
                        ["cobrador"] = state.Jogadores[indiceCobrador].Id.ToString()
                    } : null));
            }

            return true;
        }

        // Normal foul flow (not in area)
        // Parar a bola e anular posse
        state.Bola = state.Bola with
        {
            VelocidadeX = 0,
            VelocidadeY = 0,
            ComBola = false,
            UltimoToque = null
        };
        state.Posse = Possession.Nenhum;

        // Classifica o motivo da falta a partir do contexto (T5.12 — debug)
        string motivoFalta = mentaisDefensor.Agressividade >= 80
            ? "carga_brusca"
            : adversariosProximos >= 3
                ? "falta_para_impedir_contra_ataque"
                : "desarme_irregular";

        // Gerar evento de falta
        state.EventosTickCorrente.Add(new EventoDePartida(
            timestamp,
            TipoEvento.Falta,
            autorId: defensor.Id,
            alvoId: state.Jogadores[indiceAtacante].Id,
            clubeId: isMandante ? state.MandanteId : state.VisitanteId,
            matchId: state.MatchId,
            posX: defensor.X,
            posY: defensor.Y,
            descricao: $"Falta de {defensor.Id} sobre {state.Jogadores[indiceAtacante].Id}.",
            metadata: _modoDebug ? new Dictionary<string, object>
            {
                ["pos_x"] = defensor.X,
                ["pos_y"] = defensor.Y,
                ["indice_defensor"] = indiceDefensor,
                ["motivo_falta"] = motivoFalta
            } : null));

        // Avaliar cartão
        bool jaTemAmarelo = defensor.CartaoAmarelo;
        var card = _cardSystem.AplicarCartao(
            mentaisDefensor.Agressividade,
            jaTemAmarelo,
            defensor.X, defensor.Y,
            defensorDefendeDireita,
            random);

        if (card.HasValue)
        {
            var (tipo, motivo, descricao) = card.Value;

            if (tipo == TipoEvento.CartaoVermelho)
            {
                state.Jogadores[indiceDefensor] = defensor with
                {
                    Suspenso = true,
                    EmCampo = false
                };
            }
            else
            {
                state.Jogadores[indiceDefensor] = defensor with
                {
                    CartaoAmarelo = true
                };
            }

            string gravidade = tipo == TipoEvento.CartaoVermelho ? "vermelho" : "amarelo";

            state.EventosTickCorrente.Add(new EventoDePartida(
                timestamp,
                tipo,
                autorId: defensor.Id,
                alvoId: null,
                clubeId: isMandante ? state.MandanteId : state.VisitanteId,
                matchId: state.MatchId,
                posX: defensor.X,
                posY: defensor.Y,
                descricao: descricao,
                metadata: _modoDebug ? new Dictionary<string, object>
                {
                    ["motivo"] = motivo,
                    ["agressividade"] = mentaisDefensor.Agressividade,
                    ["ja_tinha_amarelo"] = jaTemAmarelo,
                    ["gravidade_cartao"] = gravidade,
                    ["motivo_falta"] = motivoFalta
                } : null));
        }

        return true;
    }

    private static int? EncontrarCobradorPenalti(
        MatchState state, Escalacao escalacao, bool atacanteMandante)
    {
        var cobradorId = escalacao.CobradorPenalti;
        if (!cobradorId.HasValue)
            return null;

        int inicio = atacanteMandante ? 0 : 11;
        int fim = atacanteMandante ? 10 : 21;

        for (int i = inicio; i <= fim; i++)
        {
            if (state.Jogadores[i].EmCampo && state.Jogadores[i].Id == cobradorId.Value)
                return i;
        }

        return null;
    }

    /// <summary>
    /// Verifica se a bola está fora de campo e, se sim, determina o tipo de
    /// reinício (escanteio, lateral, tiro de meta) via <see cref="SetPieceResolver"/>.
    /// Atualiza <see cref="MatchState.Bola"/>, <see cref="MatchState.Posse"/>
    /// e publica o evento correspondente.
    /// </summary>
    /// <returns>O tipo de set piece resovido, ou <c>null</c> se a bola está em jogo.</returns>
    internal SetPieceTipo? ProcessarSetPieces(MatchState state)
    {
        if (state.Bola.X > 0 && state.Bola.X < 100
            && state.Bola.Y > 0 && state.Bola.Y < 68)
            return null;

        long timestamp = state.Relogio.TempoDecorridoSegundos * 1000L;

        var (tipo, novaBola, novaPosse, eventos) = _setPieceResolver.Resolver(
            state.Jogadores, state.Bola, state.Relogio, timestamp, _modoDebug, state.MatchId,
            state.MandanteId, state.VisitanteId);

        if (tipo == SetPieceTipo.Nenhum)
            return null;

        state.Bola = novaBola;
        state.Posse = novaPosse;
        state.EventosTickCorrente.AddRange(eventos);

        return tipo;
    }

    // ---------------------------------------------------------------
    // IniciarPartida / FinalizarPartida
    // ---------------------------------------------------------------

    /// <summary>
    /// Inicializa a partida: publica <see cref="TipoEvento.ApitoInicial"/>,
    /// posiciona a bola no centro do campo e reseta o relógio.
    /// </summary>
    internal void IniciarPartida(MatchState state)
    {
        // Bola no centro, parada, sem dono
        state.Bola = state.Bola with
        {
            X = 50,
            Y = 34,
            VelocidadeX = 0,
            VelocidadeY = 0,
            ComBola = false,
            UltimoToque = null
        };

        // Relógio zerado
        state.Relogio = new Clock(5400, 0, 0, primeiroTempo: true);

        // Posse inicial: ninguém
        state.Posse = Possession.Nenhum;

        // Publica ApitoInicial
        var apito = new EventoDePartida(
            timestampTick: 0L,
            tipo: TipoEvento.ApitoInicial,
            autorId: null,
            alvoId: null,
            clubeId: null,
            matchId: state.MatchId,
            posX: 50,
            posY: 34,
            descricao: "Apito inicial! A partida começa.",
            metadata: null);

        state.EventosTickCorrente.Add(apito);

        // Reseta rastreadores internos
        _ultimaPosse = Possession.Nenhum;
        _inicioSegundoTempoProcessado = false;
    }

    /// <summary>
    /// Finaliza a partida: publica <see cref="TipoEvento.ApitoFinal"/>.
    /// O <see cref="MatchResult"/> (com <see cref="MotivoEncerramento.TempoNormal"/>)
    /// é montado pelo MatchController.
    /// </summary>
    internal void FinalizarPartida(MatchState state)
    {
        long timestamp = state.Relogio.TempoDecorridoSegundos * 1000L;

        var apito = new EventoDePartida(
            timestampTick: timestamp,
            tipo: TipoEvento.ApitoFinal,
            autorId: null,
            alvoId: null,
            clubeId: null,
            matchId: state.MatchId,
            posX: state.Bola.X,
            posY: state.Bola.Y,
            descricao: "Apito final! Partida encerrada.",
            metadata: null);

        state.EventosTickCorrente.Add(apito);
    }

    /// <summary>
    /// Verifica se o receptor de um passe está em posição de impedimento.
    /// Se estiver, gera <see cref="TipoEvento.Impedimento"/> e reposiciona
    /// a bola para o tiro livre indireto do time defensor.
    /// </summary>
    /// <returns><c>true</c> se impedimento foi detectado.</returns>
    internal bool VerificarImpedimento(
        MatchState state,
        int indiceReceptor,
        bool isExcecao)
    {
        bool primeiroTempo = state.Relogio.PrimeiroTempo;
        bool receptorEMandante = indiceReceptor < 11;

        // Mandante ataca direita no 1º tempo, esquerda no 2º
        bool atacaDireita = receptorEMandante == primeiroTempo;

        bool impedido = _offsideDetector.VerificarImpedimentoComDistancia(
            state.Jogadores,
            indiceReceptor,
            state.Bola.X,
            atacaDireita,
            isExcecao,
            out double distanciaImpedimento);

        if (!impedido)
            return false;

        long timestamp = state.Relogio.TempoDecorridoSegundos * 1000L;

        // Parar a bola e entregar posse ao defensor
        state.Bola = state.Bola with
        {
            VelocidadeX = 0,
            VelocidadeY = 0,
            ComBola = false,
            UltimoToque = null
        };
        state.Posse = Possession.Nenhum;

        var receptor = state.Jogadores[indiceReceptor];

        state.EventosTickCorrente.Add(new EventoDePartida(
            timestamp,
            TipoEvento.Impedimento,
            autorId: receptor.Id,
            alvoId: null,
            clubeId: receptorEMandante ? state.MandanteId : state.VisitanteId,
            matchId: state.MatchId,
            posX: receptor.X,
            posY: receptor.Y,
            descricao: $"Impedimento! {receptor.Id} estava em posição irregular.",
            metadata: _modoDebug ? new Dictionary<string, object>
            {
                ["pos_x"] = receptor.X,
                ["pos_y"] = receptor.Y,
                ["indice_receptor"] = indiceReceptor,
                ["distancia_impedimento"] = Math.Round(distanciaImpedimento, 2)
            } : null));

        return true;
    }

    // ---------------------------------------------------------------
    // Substituições
    // ---------------------------------------------------------------

    /// <summary>
    /// Aplica uma substituição simplificada. Suporta ambos os times.
    /// </summary>
    /// <param name="state">Estado mutável da partida.</param>
    /// <param name="timeMandante">
    /// <c>true</c> para substituição no mandante, <c>false</c> para visitante.
    /// </param>
    /// <param name="indiceTime">
    /// Índice do jogador que sai dentro do time (0-10).
    /// </param>
    /// <param name="indiceReserva">
    /// Índice do reserva dentro do banco (0-8).
    /// </param>
    internal void AplicarSubstituicao(
        MatchState state, bool timeMandante, int indiceTime, int indiceReserva)
    {
        if (indiceTime is < 0 or > 10)
            throw new ArgumentOutOfRangeException(nameof(indiceTime),
                "indiceTime deve estar entre 0 e 10.");

        if (indiceReserva is < 0 or > 8)
            throw new ArgumentOutOfRangeException(nameof(indiceReserva),
                "indiceReserva deve estar entre 0 e 8.");

        int indiceSaida = timeMandante ? indiceTime : 11 + indiceTime;
        var reservas = timeMandante ? state.SubstitutosMandante : state.SubstitutosVisitante;
        var jogadorSaida = state.Jogadores[indiceSaida];
        var idEntrada = reservas[indiceReserva];

        // Jogador que sai: sai de campo
        state.Jogadores[indiceSaida] = new PlayerState(
            jogadorSaida.Id,
            jogadorSaida.X, jogadorSaida.Y,
            jogadorSaida.Velocidade, jogadorSaida.Direcao,
            jogadorSaida.Fadiga,
            emCampo: false,
            jogadorSaida.Suspenso);

        // Procura um slot vazio (EmCampo == false) no lado do time para colocar o reserva
        int inicio = timeMandante ? 0 : 11;
        int fim = timeMandante ? 10 : 21;
        int? slotVazio = null;
        for (int i = inicio; i <= fim; i++)
        {
            if (!state.Jogadores[i].EmCampo)
            {
                slotVazio = i;
                break;
            }
        }

        if (!slotVazio.HasValue)
            return; // sem slot disponível

        // Jogador que entra: assume a mesma posição X,Y do que saiu
        state.Jogadores[slotVazio.Value] = new PlayerState(
            idEntrada,
            jogadorSaida.X, jogadorSaida.Y,
            velocidade: 0,
            direcao: 0,
            fadiga: 0,
            emCampo: true,
            suspenso: false);

        // Publica evento de substituição
        long timestamp = state.Relogio.TempoDecorridoSegundos * 1000L;

        state.EventosTickCorrente.Add(new EventoDePartida(
            timestampTick: timestamp,
            tipo: TipoEvento.Substituicao,
            autorId: null,
            alvoId: jogadorSaida.Id,
            clubeId: timeMandante ? state.MandanteId : state.VisitanteId,
            matchId: state.MatchId,
            posX: jogadorSaida.X,
            posY: jogadorSaida.Y,
            descricao: $"Substituição: {jogadorSaida.Id} sai, {idEntrada} entra.",
            metadata: _modoDebug ? new Dictionary<string, object>
            {
                { "jogador_entrada", idEntrada.ToString() },
                { "jogador_saida", jogadorSaida.Id.ToString() }
            } : null));
    }

    // ---------------------------------------------------------------
    // Acréscimos
    // ---------------------------------------------------------------

    /// <summary>
    /// Gera acréscimos aleatórios para o tempo corrente e atualiza
    /// <see cref="Clock.AcrescimosSegundos"/>.
    /// </summary>
    /// <param name="state">Estado mutável da partida.</param>
    /// <param name="random">Gerador de aleatoriedade (ADR-006).</param>
    internal void SimularAcrescimos(MatchState state, IRandomEngine random)
    {
        int acrescimos;
        string descricao;

        if (state.Relogio.PrimeiroTempo)
        {
            // 1º tempo: 0-300 segundos (0-5min)
            acrescimos = random.NextInt(0, 301);
            descricao = $"Acréscimos do primeiro tempo: {acrescimos}s.";
        }
        else
        {
            // 2º tempo: 0-420 segundos (0-7min)
            acrescimos = random.NextInt(0, 421);
            descricao = $"Acréscimos do segundo tempo: {acrescimos}s.";
        }

        // Atualiza relógio — acrescimos NÃO somam ao tempo real (já contado por AvancarTick)
        int novoTempoReal = state.Relogio.TempoRealSegundos;
        state.Relogio = new Clock(
            state.Relogio.TempoTotalSegundos,
            state.Relogio.TempoDecorridoSegundos,
            novoTempoReal,
            acrescimos,
            state.Relogio.PrimeiroTempo,
            partidaEncerrada: false);


        // Publica evento de acréscimo
        long timestamp = state.Relogio.TempoDecorridoSegundos * 1000L;

        state.EventosTickCorrente.Add(new EventoDePartida(
            timestampTick: timestamp,
            tipo: TipoEvento.Acrescimo,
            autorId: null,
            alvoId: null,
            clubeId: null,
            matchId: state.MatchId,
            posX: state.Bola.X,
            posY: state.Bola.Y,
            descricao: descricao,
            metadata: _modoDebug ? new Dictionary<string, object>
            {
                { "acrescimos_segundos", acrescimos }
            } : null));
    }

    // ---------------------------------------------------------------
    // Métodos privados
    // ---------------------------------------------------------------

    /// <summary>
    /// Aplica a regra de posse: se a bola está associada a um jogador,
    /// garante que <see cref="MatchState.Posse"/> reflita o clube correto
    /// e publica evento <see cref="TipoEvento.Posse"/> quando há mudança.
    /// </summary>
    private void ProcessarPosse(MatchState state)
    {
        if (!state.Bola.ComBola || !state.Bola.UltimoToque.HasValue)
        {
            // Bola solta — sem posse definida
            state.Posse = Possession.Nenhum;
            return;
        }

        // Encontra o índice do jogador que está com a bola
        var ultimoToque = state.Bola.UltimoToque.Value;
        int? indice = EncontrarIndiceJogador(state, ultimoToque);

        if (!indice.HasValue)
        {
            // Jogador não encontrado em campo — bola solta
            state.Posse = Possession.Nenhum;
            return;
        }

        // Determina o clube correto baseado no índice
        Possession posseCorreta = indice.Value < 11
            ? Possession.Mandante
            : Possession.Visitante;

        // Atualiza a posse no estado
        state.Posse = posseCorreta;

        // Publica evento apenas se a posse mudou (evita spam a cada tick)
        if (posseCorreta != _ultimaPosse)
        {
            long timestamp = state.Relogio.TempoDecorridoSegundos * 1000L;
            string clubeNome = posseCorreta == Possession.Mandante ? "Mandante" : "Visitante";

            state.EventosTickCorrente.Add(new EventoDePartida(
                timestampTick: timestamp,
                tipo: TipoEvento.Posse,
                autorId: ultimoToque,
                alvoId: null,
                clubeId: posseCorreta == Possession.Mandante ? state.MandanteId : state.VisitanteId,
                matchId: state.MatchId,
                posX: state.Bola.X,
                posY: state.Bola.Y,
                descricao: $"Posse: {clubeNome}.",
                metadata: null));

            _ultimaPosse = posseCorreta;
        }
    }

    /// <summary>
    /// Aplica a regra de tempo: detecta transição para o segundo tempo
    /// (publica <see cref="TipoEvento.InicioSegundoTempo"/> e inverte lados).
    /// </summary>
    private void ProcessarTempo(MatchState state)
    {
        // --- Transição para o segundo tempo ---
        if (!state.Relogio.PrimeiroTempo && !_inicioSegundoTempoProcessado)
        {
            _inicioSegundoTempoProcessado = true;

            // Inverte lados: todos os jogadores têm X espelhado
            InverterLados(state);

            // Publica evento
            long timestamp = state.Relogio.TempoDecorridoSegundos * 1000L;

            state.EventosTickCorrente.Add(new EventoDePartida(
                timestampTick: timestamp,
                tipo: TipoEvento.InicioSegundoTempo,
                autorId: null,
                alvoId: null,
                clubeId: null,
                matchId: state.MatchId,
                posX: 50,
                posY: 34,
                descricao: "Início do segundo tempo! Os times trocam de lado.",
                metadata: null));
        }
    }

    /// <summary>
    /// Inverte as coordenadas X de todos os jogadores em campo
    /// (novoX = 100 - antigoX), simulando a troca de lados.
    /// </summary>
    private static void InverterLados(MatchState state)
    {
        for (int i = 0; i < 22; i++)
        {
            var jog = state.Jogadores[i];

            if (!jog.EmCampo)
                continue;

            double novoX = 100.0 - jog.X;

            state.Jogadores[i] = new PlayerState(
                jog.Id, novoX, jog.Y,
                jog.Velocidade, jog.Direcao,
                jog.Fadiga, jog.EmCampo, jog.Suspenso);
        }
    }

    /// <summary>
    /// Busca o índice de um jogador no array <see cref="MatchState.Jogadores"/>
    /// pelo seu <see cref="JogadorId"/>.
    /// </summary>
    private static int? EncontrarIndiceJogador(MatchState state, JogadorId jogadorId)
    {
        for (int i = 0; i < 22; i++)
        {
            if (state.Jogadores[i].EmCampo && state.Jogadores[i].Id == jogadorId)
                return i;
        }

        return null;
    }
}
