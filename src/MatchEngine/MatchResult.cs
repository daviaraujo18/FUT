using System;
using System.Collections.Generic;
using System.Linq;

namespace FutSimulator.MatchEngine;

/// <summary>
/// Resultado imutável de uma partida completa.
/// Contém o placar final, o log completo de eventos, motivo de encerramento
/// e estatísticas básicas de execução.
/// </summary>
public readonly record struct MatchResult
{
    /// <summary>Placar final da partida (gols mandante x visitante).</summary>
    public Score PlacarFinal { get; }

    /// <summary>
    /// Log completo da partida em ordem cronológica.
    /// Garantidamente imutável — qualquer tentativa de modificação lança <see cref="NotSupportedException"/>.
    /// </summary>
    public IReadOnlyList<EventoDePartida> Eventos { get; }

    /// <summary>Motivo pelo qual a partida foi encerrada.</summary>
    public MotivoEncerramento MotivoEncerramento { get; }

    /// <summary>Total de ticks executados durante a simulação.</summary>
    public int TotalTicksExecutados { get; }

    /// <summary>Duração real decorrida no relógio da partida (tempo de jogo simulado).</summary>
    public TimeSpan DuracaoReal { get; }

    /// <summary>
    /// Placar da disputa de pênaltis (ex.: <c>"3x2"</c>) para partidas decididas
    /// nos pênaltis. <c>null</c> quando a partida não foi decidida nos pênaltis.
    /// </summary>
    public string? PlacarPenaltis { get; }

    /// <summary>
    /// Mapa tick (timestamp em ms) → lista completa de candidatos avaliados
    /// pela Utility AI para cada jogador naquele tick (T5.12, RF-28).
    /// Apenas preenchido quando <c>modoDebug</c> está ativo; <c>null</c> caso
    /// contrário para não impactar performance (zero overhead fora do debug).
    /// </summary>
    public IReadOnlyDictionary<long, List<AcaoCandidata>>? DecisoesCompletas { get; }

    /// <summary>
    /// Construtor que garante a imutabilidade da lista de eventos.
    /// A lista fornecida é convertida para uma <see cref="System.Collections.ObjectModel.ReadOnlyCollection{T}"/>.
    /// </summary>
    /// <param name="placarFinal">Placar final.</param>
    /// <param name="eventos">Lista de eventos em ordem cronológica. Será copiada para garantir imutabilidade.</param>
    /// <param name="motivoEncerramento">Motivo de encerramento.</param>
    /// <param name="totalTicksExecutados">Total de ticks executados.</param>
    /// <param name="duracaoReal">Duração real simulada.</param>
    /// <param name="placarPenaltis">Placar da disputa de pênaltis (opcional).</param>
    /// <param name="decisoesCompletas">Decisões completas da Utility AI por tick (apenas modo debug).</param>
    public MatchResult(
        Score placarFinal,
        IReadOnlyList<EventoDePartida> eventos,
        MotivoEncerramento motivoEncerramento,
        int totalTicksExecutados,
        TimeSpan duracaoReal,
        string? placarPenaltis = null,
        IReadOnlyDictionary<long, List<AcaoCandidata>>? decisoesCompletas = null)
    {
        PlacarFinal = placarFinal;

        // Garante imutabilidade: converte para lista e depois para ReadOnlyCollection
        Eventos = eventos.ToList().AsReadOnly();

        MotivoEncerramento = motivoEncerramento;
        TotalTicksExecutados = totalTicksExecutados;
        DuracaoReal = duracaoReal;
        PlacarPenaltis = placarPenaltis;
        DecisoesCompletas = decisoesCompletas;
    }
}
