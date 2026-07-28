using FutSimulator.Core;

namespace FutSimulator.Season;

public readonly record struct Formacao
{
    public string Nome { get; }
    public IReadOnlyList<SlotPosicional> Slots { get; }

    /// <summary>
    /// Construtor explícito sem parâmetros (C# 10+ para structs).
    /// Usado para default(Formacao) e new Formacao() — cria uma formação inválida com slots vazios.
    /// </summary>
    public Formacao()
    {
        Nome = null!;
        Slots = Array.Empty<SlotPosicional>();
    }

    /// <summary>
    /// Construtor privado — usado exclusivamente pela factory <see cref="Criar"/>.
    /// </summary>
    private Formacao(string nome, IReadOnlyList<SlotPosicional> slots)
    {
        Nome = nome;
        Slots = slots;
    }

    /// <summary>
    /// Cria uma <see cref="Formacao"/> validando o nome contra as formações suportadas.
    /// Retorna <c>Failure</c> se o nome não for reconhecido.
    /// </summary>
    public static Result<Formacao> Criar(string nome)
    {
        var slotsResult = FormacaoHelper.ObterSlots(nome);
        if (slotsResult.IsFailure)
            return slotsResult.Error;

        return new Formacao(nome, slotsResult.Value);
    }
}
