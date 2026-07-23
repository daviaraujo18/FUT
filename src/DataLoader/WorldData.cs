using FutSimulator.World;

namespace FutSimulator.DataLoader;

public record WorldData(
    IReadOnlyList<Clube> Clubes,
    IReadOnlyList<Jogador> Jogadores,
    IReadOnlyList<Estadio> Estadios,
    IReadOnlyList<CompetitionConfig> CompetitionConfigs
);
