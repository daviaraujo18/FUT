using FutSimulator.Core;
using FutSimulator.World;

namespace FutSimulator.Season;

/// <summary>
/// Wrapper imutável para um elenco de exatamente 20 jogadores.
/// A validação de tamanho ocorre no método <see cref="Criar"/>.
/// </summary>
public sealed class Elenco
{
    public IReadOnlyList<Jogador> Jogadores { get; }

    private Elenco(IReadOnlyList<Jogador> jogadores)
    {
        Jogadores = jogadores;
    }

    /// <summary>
    /// Cria um <see cref="Elenco"/> a partir de uma lista de jogadores.
    /// Retorna Failure se a lista for nula ou não tiver exatamente 20 jogadores.
    /// </summary>
    public static Result<Elenco> Criar(IReadOnlyList<Jogador> jogadores)
    {
        if (jogadores is null)
            return Error.From("NULL_JOGADORES", "A lista de jogadores não pode ser nula.");

        if (jogadores.Count != 20)
            return Error.From(
                "INVALID_ELENCO_SIZE",
                $"O elenco deve ter exatamente 20 jogadores, mas recebeu {jogadores.Count}.");

        if (jogadores.Select(j => j.Id).Distinct().Count() != jogadores.Count)
            return Error.From(
                "ELENCO_DUPLICATE_JOGADOR",
                "O elenco contém jogadores duplicados.");

        return new Elenco(jogadores);
    }
}
