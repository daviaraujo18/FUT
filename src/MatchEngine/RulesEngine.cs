using System;
using System.Collections.Generic;
using FutSimulator.Core;

namespace FutSimulator.MatchEngine;

/// <summary>
/// Aplicação das regras básicas de jogo: tempo (transição entre tempos,
/// acréscimos), posse (registro e publicação de eventos) e substituições
/// simplificadas (troca de jogador entre titular e reserva).
/// </summary>
internal sealed class RulesEngine
{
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
        // Ordem importa: posse primeiro, depois tempo (para que eventos
        // de posse fiquem antes dos de transição no log)
        ProcessarPosse(state);
        ProcessarTempo(state);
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
            posX: state.Bola.X,
            posY: state.Bola.Y,
            descricao: "Apito final! Partida encerrada.",
            metadata: null);

        state.EventosTickCorrente.Add(apito);
    }

    // ---------------------------------------------------------------
    // Substituições
    // ---------------------------------------------------------------

    /// <summary>
    /// Aplica uma substituição simplificada.
    /// </summary>
    /// <param name="state">Estado mutável da partida.</param>
    /// <param name="indiceSaida">Índice do jogador que sai (0-10 mandante titular).</param>
    /// <param name="indiceEntrada">Índice do jogador que entra (11-19 reservas).</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Lançada se <paramref name="indiceSaida"/> ou <paramref name="indiceEntrada"/>
    /// estiverem fora das faixas permitidas.
    /// </exception>
    internal void AplicarSubstituicao(MatchState state, int indiceSaida, int indiceEntrada)
    {
        // Valida faixas
        if (indiceSaida is < 0 or > 10)
            throw new ArgumentOutOfRangeException(nameof(indiceSaida),
                "indiceSaida deve estar entre 0 e 10 (titular mandante).");

        if (indiceEntrada is < 11 or > 19)
            throw new ArgumentOutOfRangeException(nameof(indiceEntrada),
                "indiceEntrada deve estar entre 11 e 19 (reserva).");

        var jogadorSaida = state.Jogadores[indiceSaida];
        var jogadorEntrada = state.Jogadores[indiceEntrada];

        // Jogador que sai: sai de campo
        state.Jogadores[indiceSaida] = new PlayerState(
            jogadorSaida.Id,
            jogadorSaida.X, jogadorSaida.Y,
            jogadorSaida.Velocidade, jogadorSaida.Direcao,
            jogadorSaida.Fadiga,
            emCampo: false,
            jogadorSaida.Suspenso);

        // Jogador que entra: assume a mesma posição X,Y do que saiu
        state.Jogadores[indiceEntrada] = new PlayerState(
            jogadorEntrada.Id,
            jogadorSaida.X, jogadorSaida.Y,  // mesma posição
            velocidade: 0,
            direcao: 0,
            fadiga: 0,
            emCampo: true,
            jogadorEntrada.Suspenso);

        // Publica evento de substituição
        long timestamp = state.Relogio.TempoDecorridoSegundos * 1000L;

        state.EventosTickCorrente.Add(new EventoDePartida(
            timestampTick: timestamp,
            tipo: TipoEvento.Substituicao,
            autorId: null,
            alvoId: jogadorSaida.Id,
            clubeId: null,
            posX: jogadorSaida.X,
            posY: jogadorSaida.Y,
            descricao: $"Substituição: {jogadorSaida.Id} sai, {jogadorEntrada.Id} entra.",
            metadata: null));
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

        // Atualiza relógio
        state.Relogio = new Clock(
            state.Relogio.TempoTotalSegundos,
            state.Relogio.TempoDecorridoSegundos,
            acrescimos,
            state.Relogio.PrimeiroTempo);

        // Publica evento de acréscimo
        long timestamp = state.Relogio.TempoDecorridoSegundos * 1000L;

        state.EventosTickCorrente.Add(new EventoDePartida(
            timestampTick: timestamp,
            tipo: TipoEvento.Acrescimo,
            autorId: null,
            alvoId: null,
            clubeId: null,
            posX: state.Bola.X,
            posY: state.Bola.Y,
            descricao: descricao,
            metadata: new Dictionary<string, object>
            {
                { "acrescimos_segundos", acrescimos }
            }));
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
                clubeId: null,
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
