namespace FutSimulator.Season;

/// <summary>
/// Representa a formação tática de um clube na temporada.
/// Permanente durante toda a temporada (RN-18).
/// Será expandida na Sprint 3 com slots posicionais e validações.
/// </summary>
public readonly record struct Formacao(string Nome);
