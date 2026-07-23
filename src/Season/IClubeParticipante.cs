using FutSimulator.Core;
using FutSimulator.World;

namespace FutSimulator.Season;

public interface IClubeParticipante
{
    ClubeParticipanteId Id { get; }
    Clube Clube { get; }
    IReadOnlyList<Jogador> Elenco { get; }
    Formacao Formacao { get; }
    object? TeamIdentity { get; }
    object? Escalacao { get; }

    /// <summary>
    /// Preenche o elenco com a lista de jogadores fornecida.
    /// Só pode ser chamado uma vez — retorna Failure se o elenco já estiver preenchido.
    /// </summary>
    Result<ClubeParticipante> PreencherElenco(IReadOnlyList<Jogador> jogadores);
}
