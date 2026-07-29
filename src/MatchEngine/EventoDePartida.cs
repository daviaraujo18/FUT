using FutSimulator.Core;

namespace FutSimulator.MatchEngine;

/// <summary>
/// Evento atômico gerado durante um tick da partida.
/// Stub mínimo para viabilizar a compilação de <c>MatchState</c> (Tarefa 1).
/// Será expandido pela Tarefa 2 com todos os campos e o enum <c>TipoEvento</c>.
/// </summary>
public readonly record struct EventoDePartida(
    long TimestampTick,
    string Descricao);
