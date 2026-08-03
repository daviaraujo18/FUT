namespace FutSimulator.Season;

public readonly record struct TeamIdentity : IEquatable<TeamIdentity>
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

    // L9 (docs/governance/lessons.md): o Equals gerado pelo compilador para
    // record/record struct delega a igualdade de campos de coleção (aqui,
    // IReadOnlyDictionary<int, FuncaoIndividual>) para Dictionary.Equals, que
    // é por REFERÊNCIA, não por valor. Duas instâncias com o mesmo conteúdo
    // lógico (mesmas chaves/valores) mas dicionários alocados separadamente
    // seriam incorretamente reportadas como diferentes. Por isso, Equals e
    // GetHashCode são sobrescritos explicitamente aqui, comparando o
    // conteúdo do dicionário chave a chave, em vez de depender da igualdade
    // estrutural default do compilador para esse campo.
    public bool Equals(TeamIdentity other)
    {
        return VisaoTatica == other.VisaoTatica
            && Pressao == other.Pressao
            && LinhaDefensiva == other.LinhaDefensiva
            && Amplitude == other.Amplitude
            && Ritmo == other.Ritmo
            && Construcao == other.Construcao
            && Transicao == other.Transicao
            && FuncoesIndividuaisIguais(FuncoesIndividuais, other.FuncoesIndividuais);
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(VisaoTatica);
        hash.Add(Pressao);
        hash.Add(LinhaDefensiva);
        hash.Add(Amplitude);
        hash.Add(Ritmo);
        hash.Add(Construcao);
        hash.Add(Transicao);

        // Combinação comutativa (XOR) para que a ordem de iteração do
        // dicionário não afete o hash — coerente com a comparação de
        // conteúdo (não-ordenada) usada em FuncoesIndividuaisIguais.
        var funcoesHash = 0;
        foreach (var kvp in FuncoesIndividuais)
        {
            funcoesHash ^= HashCode.Combine(kvp.Key, kvp.Value);
        }
        hash.Add(funcoesHash);

        return hash.ToHashCode();
    }

    private static bool FuncoesIndividuaisIguais(
        IReadOnlyDictionary<int, FuncaoIndividual> a,
        IReadOnlyDictionary<int, FuncaoIndividual> b)
    {
        if (ReferenceEquals(a, b))
        {
            return true;
        }

        if (a.Count != b.Count)
        {
            return false;
        }

        foreach (var kvp in a)
        {
            if (!b.TryGetValue(kvp.Key, out var valorB) || !Equals(kvp.Value, valorB))
            {
                return false;
            }
        }

        return true;
    }
}
