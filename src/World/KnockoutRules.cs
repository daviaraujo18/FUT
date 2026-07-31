namespace FutSimulator.World;

public record KnockoutRules(
    bool TemProrrogacao,
    bool TemPenaltis,
    bool GolForaDesempata,
    int MinutosProrrogacao = 30
);
