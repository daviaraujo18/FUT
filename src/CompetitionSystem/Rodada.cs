using FutSimulator.Season;

namespace FutSimulator.CompetitionSystem;

/// <summary>
/// Conjunto de <see cref="Confronto"/>s simultâneos dentro de uma mesma
/// <see cref="Fase"/> (mesmo índice de rodada). Garante, por construção, que
/// nenhum clube apareça em mais de um confronto da mesma rodada.
/// </summary>
public sealed class Rodada
{
    /// <summary>Identidade estável da rodada.</summary>
    public RodadaId Id { get; }

    /// <summary>Índice da rodada dentro da fase (0-based).</summary>
    public int Indice { get; }

    private readonly List<Confronto> _confrontos;

    /// <summary>Confrontos simultâneos desta rodada.</summary>
    public IReadOnlyList<Confronto> Confrontos => _confrontos;

    public Rodada(RodadaId id, int indice, IEnumerable<Confronto> confrontos)
    {
        if (indice < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(indice), "Índice de rodada não pode ser negativo.");
        }

        ArgumentNullException.ThrowIfNull(confrontos);

        var lista = confrontos.ToList();
        ValidarSemClubeDuplicado(lista);

        Id = id;
        Indice = indice;
        _confrontos = lista;
    }

    private static void ValidarSemClubeDuplicado(IReadOnlyList<Confronto> confrontos)
    {
        var clubesJaAlocados = new HashSet<ClubeParticipanteId>();

        foreach (var confronto in confrontos)
        {
            if (!clubesJaAlocados.Add(confronto.MandanteId))
            {
                throw new InvalidOperationException(
                    $"Clube {confronto.MandanteId.Value} já possui confronto agendado nesta rodada.");
            }

            if (!clubesJaAlocados.Add(confronto.VisitanteId))
            {
                throw new InvalidOperationException(
                    $"Clube {confronto.VisitanteId.Value} já possui confronto agendado nesta rodada.");
            }
        }
    }
}
