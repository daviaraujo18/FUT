using FutSimulator.Core;

namespace FutSimulator.World;

public record Clube(
    ClubeId Id,
    string Nome,
    string Pais,
    string Sigla,
    string Cores,
    EstadioId EstadioId,
    IReadOnlyList<string> Competicoes
);
