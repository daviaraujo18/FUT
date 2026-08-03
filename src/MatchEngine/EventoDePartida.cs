using System.Collections.Generic;
using FutSimulator.Core;
using FutSimulator.Season;

namespace FutSimulator.MatchEngine;

/// <summary>
/// Evento atômico gerado durante um tick da partida.
/// Imutável — todos os campos são <c>init</c> ou <c>get</c> apenas.
/// Valida contra <c>default</c> no construtor (L5).
/// </summary>
public readonly record struct EventoDePartida
{
    /// <summary>Tempo de jogo em ms desde o início da partida.</summary>
    public long TimestampTick { get; }

    /// <summary>Categoria do evento (passe, gol, falta, etc.).</summary>
    public TipoEvento Tipo { get; }

    /// <summary>Jogador que gerou o evento (pode ser nulo para eventos de jogo, ex.: apito).</summary>
    public JogadorId? AutorId { get; }

    /// <summary>Jogador alvo do evento (ex.: destinatário do passe, pode ser nulo).</summary>
    public JogadorId? AlvoId { get; }

    /// <summary>Clube participante associado ao evento (autor ou clube da bola).</summary>
    public ClubeParticipanteId? ClubeId { get; }

    /// <summary>
    /// Identificador da partida à qual este evento pertence (derivado do
    /// <c>MatchSeed</c> da partida — estável e independente da ordem de
    /// execução, L2). Permite a assinantes de vida longa (Stats/Debug, que
    /// acumulam eventos de múltiplas partidas ao longo de uma temporada)
    /// agrupar corretamente os eventos por partida em vez de assumir
    /// implicitamente "um único log = uma única partida".
    /// </summary>
    public ulong MatchId { get; }

    /// <summary>Posição X no campo (0-100) onde o evento ocorreu.</summary>
    public double PosX { get; }

    /// <summary>Posição Y no campo (0-68) onde o evento ocorreu.</summary>
    public double PosY { get; }

    /// <summary>Descrição narrativa legível do evento (ex.: "Gol de Fred (Mandante)!").</summary>
    public string Descricao { get; }

    /// <summary>Metadados extras para consumo por assinantes (Debug, Stats, etc.).</summary>
    public Dictionary<string, object>? Metadata { get; }

    /// <summary>
    /// Construtor com validação contra <c>default</c> (L5).
    /// </summary>
    /// <param name="timestampTick">Tempo de jogo em ms. Deve ser >= 0.</param>
    /// <param name="tipo">Tipo do evento.</param>
    /// <param name="autorId">Jogador autor (opcional).</param>
    /// <param name="alvoId">Jogador alvo (opcional).</param>
    /// <param name="clubeId">Clube participante (opcional).</param>
    /// <param name="posX">Posição X no campo.</param>
    /// <param name="posY">Posição Y no campo.</param>
    /// <param name="descricao">Descrição narrativa. Não pode ser nula ou vazia.</param>
    /// <param name="metadata">Metadados opcionais.</param>
    /// <param name="matchId">Identificador da partida à qual o evento pertence.</param>
    public EventoDePartida(
        long timestampTick,
        TipoEvento tipo,
        JogadorId? autorId,
        JogadorId? alvoId,
        ClubeParticipanteId? clubeId,
        double posX,
        double posY,
        string descricao,
        Dictionary<string, object>? metadata,
        ulong matchId = 0)
    {
        if (string.IsNullOrWhiteSpace(descricao))
            throw new ArgumentException("Descricao não pode ser nula ou vazia.", nameof(descricao));

        if (timestampTick < 0)
            throw new ArgumentOutOfRangeException(nameof(timestampTick), "TimestampTick não pode ser negativo.");

        TimestampTick = timestampTick;
        Tipo = tipo;
        AutorId = autorId;
        AlvoId = alvoId;
        ClubeId = clubeId;
        MatchId = matchId;
        PosX = posX;
        PosY = posY;
        Descricao = descricao;
        Metadata = metadata is not null ? new Dictionary<string, object>(metadata) : null;
    }
}
