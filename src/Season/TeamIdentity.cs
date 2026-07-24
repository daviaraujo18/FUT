namespace FutSimulator.Season;

public readonly record struct TeamIdentity
{
    public VisaoTatica VisaoTatica { get; }
    public IReadOnlyDictionary<int, FuncaoIndividual> FuncoesIndividuais { get; }
    public int Pressao { get; }
    public int LinhaDefensiva { get; }
    public int Amplitude { get; }
    public int Ritmo { get; }
    public Construcao Construcao { get; }
    public Transicao Transicao { get; }

    private TeamIdentity(
        VisaoTatica visaoTatica,
        IReadOnlyDictionary<int, FuncaoIndividual>? funcoesIndividuais,
        int pressao,
        int linhaDefensiva,
        int amplitude,
        int ritmo,
        Construcao construcao,
        Transicao transicao)
    {
        VisaoTatica = visaoTatica;
        FuncoesIndividuais = funcoesIndividuais ?? new Dictionary<int, FuncaoIndividual>();
        Pressao = Clamp(pressao);
        LinhaDefensiva = Clamp(linhaDefensiva);
        Amplitude = Clamp(amplitude);
        Ritmo = Clamp(ritmo);
        Construcao = construcao;
        Transicao = transicao;
    }

    public static TeamIdentity Default => new(
        VisaoTatica.Equilibrada,
        null,
        50, 50, 50, 50,
        Construcao.Mista,
        Transicao.Equilibrada);

    public static TeamIdentity Criar(
        VisaoTatica visaoTatica,
        int pressao = 50,
        int linhaDefensiva = 50,
        int amplitude = 50,
        int ritmo = 50,
        Construcao construcao = Construcao.Mista,
        Transicao transicao = Transicao.Equilibrada,
        IReadOnlyDictionary<int, FuncaoIndividual>? funcoesIndividuais = null)
    {
        return new TeamIdentity(visaoTatica, funcoesIndividuais,
            pressao, linhaDefensiva, amplitude, ritmo,
            construcao, transicao);
    }

    private static int Clamp(int value) => Math.Clamp(value, 0, 100);
}
