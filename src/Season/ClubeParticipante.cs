using FutSimulator.Core;
using FutSimulator.World;

namespace FutSimulator.Season;

public sealed class ClubeParticipante : IClubeParticipante
{
    private readonly List<Jogador> _elenco = new();

    public ClubeParticipanteId Id { get; }
    public Clube Clube { get; }
    public IReadOnlyList<Jogador> Elenco => _elenco.AsReadOnly();
    public Formacao Formacao { get; }
    public object? TeamIdentity { get; private set; }
    public object? Escalacao { get; private set; }

    public ClubeParticipante(Clube clube, Formacao formacao)
    {
        Id = ClubeParticipanteId.New();
        Clube = clube;
        Formacao = formacao;
    }

    public Result<ClubeParticipante> PreencherElenco(IReadOnlyList<Jogador> jogadores)
    {
        if (_elenco.Count > 0)
            return Error.From(
                "ELENCO_ALREADY_FILLED",
                $"O elenco do clube {Clube.Nome} já foi preenchido."
            );

        _elenco.AddRange(jogadores);
        return this;
    }
}
