namespace FutSimulator.World;

public sealed record AtributosFisicos
{
    public int Velocidade { get; }
    public int Forca { get; }
    public int Resistencia { get; }
    public int Agilidade { get; }

    public AtributosFisicos(int velocidade, int forca, int resistencia, int agilidade)
    {
        if (velocidade < 1 || velocidade > 99) throw new ArgumentOutOfRangeException(nameof(velocidade), velocidade, "Deve estar entre 1 e 99");
        if (forca < 1 || forca > 99) throw new ArgumentOutOfRangeException(nameof(forca), forca, "Deve estar entre 1 e 99");
        if (resistencia < 1 || resistencia > 99) throw new ArgumentOutOfRangeException(nameof(resistencia), resistencia, "Deve estar entre 1 e 99");
        if (agilidade < 1 || agilidade > 99) throw new ArgumentOutOfRangeException(nameof(agilidade), agilidade, "Deve estar entre 1 e 99");

        (Velocidade, Forca, Resistencia, Agilidade) = (velocidade, forca, resistencia, agilidade);
    }
}
