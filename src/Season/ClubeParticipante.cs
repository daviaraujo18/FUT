using FutSimulator.Core;
using FutSimulator.World;

namespace FutSimulator.Season;

public sealed class ClubeParticipante : IClubeParticipante
{
    private Elenco? _elenco;

    public ClubeParticipanteId Id { get; }
    public Clube Clube { get; }
    public IReadOnlyList<Jogador> Elenco => _elenco?.Jogadores ?? Array.Empty<Jogador>();
    public Formacao Formacao { get; }
    public TeamIdentity? TeamIdentity { get; set; }
    public Escalacao? Escalacao { get; set; }

    public ClubeParticipante(Clube clube, Formacao formacao)
    {
        Id = ClubeParticipanteId.New();
        Clube = clube;
        Formacao = formacao;
    }

    public Result<ClubeParticipante> PreencherElenco(IReadOnlyList<Jogador> jogadores)
    {
        if (_elenco is not null)
            return Error.From(
                "ELENCO_ALREADY_FILLED",
                $"O elenco do clube {Clube.Nome} já foi preenchido.");

        var criarResult = Season.Elenco.Criar(jogadores);
        if (criarResult.IsFailure)
            return criarResult.Error;

        _elenco = criarResult.Value;
        return this;
    }
}
