namespace FutSimulator.World;

public sealed record AtributosMentais
{
    public int Decisao { get; }
    public int Posicionamento { get; }
    public int Lideranca { get; }
    public int Agressividade { get; }

    public AtributosMentais(int decisao, int posicionamento, int lideranca, int agressividade)
    {
        if (decisao < 1 || decisao > 99) throw new ArgumentOutOfRangeException(nameof(decisao), decisao, "Deve estar entre 1 e 99");
        if (posicionamento < 1 || posicionamento > 99) throw new ArgumentOutOfRangeException(nameof(posicionamento), posicionamento, "Deve estar entre 1 e 99");
        if (lideranca < 1 || lideranca > 99) throw new ArgumentOutOfRangeException(nameof(lideranca), lideranca, "Deve estar entre 1 e 99");
        if (agressividade < 1 || agressividade > 99) throw new ArgumentOutOfRangeException(nameof(agressividade), agressividade, "Deve estar entre 1 e 99");

        (Decisao, Posicionamento, Lideranca, Agressividade) = (decisao, posicionamento, lideranca, agressividade);
    }
}
