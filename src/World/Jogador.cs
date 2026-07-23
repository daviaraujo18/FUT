using FutSimulator.Core;

namespace FutSimulator.World;

public record Jogador(
    JogadorId Id,
    string Nome,
    int Idade,
    string Nacionalidade,
    Posicao PosicaoPrincipal,
    IReadOnlyList<Posicao> PosicoesSecundarias,
    AtributosTecnicos Tecnicos,
    AtributosFisicos Fisicos,
    AtributosMentais Mentais,
    ClubeId ClubeOrigem
);
