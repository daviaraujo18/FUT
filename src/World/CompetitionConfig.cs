namespace FutSimulator.World;

public record CompetitionConfig(
    string Nome,
    FormatoCompeticao Formato,
    int NumeroRodadas,
    int NumeroParticipantes,
    IReadOnlyList<string> CriteriosDesempate,
    KnockoutRules KnockoutRules,
    int ClassificadosPorFase
);
