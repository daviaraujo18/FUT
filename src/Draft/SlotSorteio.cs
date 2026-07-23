using FutSimulator.World;

namespace FutSimulator.Draft;

/// <summary>
/// Resultado do sorteio de 5 candidatos para um slot posicional.
/// </summary>
public readonly record struct SlotSorteio(
    int IndiceSlot,
    Posicao Posicao,
    IReadOnlyList<Jogador> Candidatos
);
