using FutSimulator.Season;
using FutSimulator.World;

namespace FutSimulator.Draft;

/// <summary>
/// Registro imutável de uma escolha do Draft: qual clube escolheu, em qual slot,
/// quais eram os 5 candidatos, qual foi escolhido e quais foram rejeitados.
/// </summary>
public readonly record struct DraftLogEntry(
    ClubeParticipanteId ClubeId,
    int SlotIndex,
    Posicao Posicao,
    IReadOnlyList<Jogador> Candidatos,
    Jogador Escolhido,
    IReadOnlyList<Jogador> Rejeitados
);
