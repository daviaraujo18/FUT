namespace FutSimulator.Season;

public readonly record struct Formacao
{
    public string Nome { get; }
    public IReadOnlyList<SlotPosicional> Slots { get; }

    public Formacao(string nome)
    {
        Nome = nome;
        Slots = !string.IsNullOrWhiteSpace(nome)
            ? FormacaoHelper.ObterSlots(nome).Match(s => s, _ => Array.Empty<SlotPosicional>())
            : Array.Empty<SlotPosicional>();
    }
}
