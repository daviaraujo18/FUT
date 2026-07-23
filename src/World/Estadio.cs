using FutSimulator.Core;

namespace FutSimulator.World;

public record Estadio(
    EstadioId Id,
    string Nome,
    string Cidade,
    int Capacidade,
    DimensoesLogicas Dimensoes
);
