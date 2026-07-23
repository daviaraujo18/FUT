namespace FutSimulator.World;

public sealed record AtributosTecnicos
{
    public int Passe { get; }
    public int Finalizacao { get; }
    public int Drible { get; }
    public int Cruzamento { get; }
    public int ChuteDeLonge { get; }
    public int Cabeceio { get; }

    public AtributosTecnicos(
        int passe, int finalizacao, int drible,
        int cruzamento, int chuteDeLonge, int cabeceio)
    {
        if (passe < 1 || passe > 99) throw new ArgumentOutOfRangeException(nameof(passe), passe, "Deve estar entre 1 e 99");
        if (finalizacao < 1 || finalizacao > 99) throw new ArgumentOutOfRangeException(nameof(finalizacao), finalizacao, "Deve estar entre 1 e 99");
        if (drible < 1 || drible > 99) throw new ArgumentOutOfRangeException(nameof(drible), drible, "Deve estar entre 1 e 99");
        if (cruzamento < 1 || cruzamento > 99) throw new ArgumentOutOfRangeException(nameof(cruzamento), cruzamento, "Deve estar entre 1 e 99");
        if (chuteDeLonge < 1 || chuteDeLonge > 99) throw new ArgumentOutOfRangeException(nameof(chuteDeLonge), chuteDeLonge, "Deve estar entre 1 e 99");
        if (cabeceio < 1 || cabeceio > 99) throw new ArgumentOutOfRangeException(nameof(cabeceio), cabeceio, "Deve estar entre 1 e 99");

        (Passe, Finalizacao, Drible, Cruzamento, ChuteDeLonge, Cabeceio) =
            (passe, finalizacao, drible, cruzamento, chuteDeLonge, cabeceio);
    }
}
