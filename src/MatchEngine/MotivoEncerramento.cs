namespace FutSimulator.MatchEngine;

/// <summary>
/// Motivo pelo qual a partida foi encerrada.
/// </summary>
public enum MotivoEncerramento
{
    /// <summary>Partida chegou ao fim do tempo regulamentar (90min + acréscimos).</summary>
    TempoNormal,

    /// <summary>Partida foi para prorrogação (não implementado na Sprint 4).</summary>
    Prorrogacao,

    /// <summary>Partida foi decidida nos pênaltis (não implementado na Sprint 4).</summary>
    Penaltis,

    /// <summary>Walkover — um dos times não tinha número mínimo de jogadores.</summary>
    WOFaltoso
}
