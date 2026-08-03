using FutSimulator.World;

namespace FutSimulator.CompetitionSystem;

/// <summary>
/// Etapa de uma competição (ex.: "Turno Único", "Fase de Grupos", "Oitavas de
/// Final"). Referencia o <see cref="World.CompetitionConfig"/> que a define —
/// o nome/formato da fase nunca é hardcoded no código de domínio, sempre lido
/// do dado externo carregado em <see cref="World.CompetitionConfig"/> (RN-20/RN-23).
/// </summary>
public sealed class Fase
{
    /// <summary>Identidade estável da fase.</summary>
    public FaseId Id { get; }

    /// <summary>Nome da etapa (ex.: "Fase de Grupos", "Oitavas de Final", "Turno Único").</summary>
    public string Nome { get; }

    /// <summary><see cref="World.CompetitionConfig"/> de origem que define esta fase.</summary>
    public CompetitionConfig CompetitionConfig { get; }

    /// <summary>Índice sequencial da fase dentro da competição (0-based).</summary>
    public int Indice { get; }

    private readonly List<Rodada> _rodadas = new();

    /// <summary>Rodadas já associadas a esta fase.</summary>
    public IReadOnlyList<Rodada> Rodadas => _rodadas;

    public Fase(FaseId id, string nome, CompetitionConfig competitionConfig, int indice)
    {
        if (string.IsNullOrWhiteSpace(nome))
        {
            throw new ArgumentException("Nome da fase não pode ser vazio.", nameof(nome));
        }

        ArgumentNullException.ThrowIfNull(competitionConfig);

        if (indice < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(indice), "Índice de fase não pode ser negativo.");
        }

        Id = id;
        Nome = nome;
        CompetitionConfig = competitionConfig;
        Indice = indice;
    }

    /// <summary>Associa uma rodada já construída a esta fase.</summary>
    public void AdicionarRodada(Rodada rodada)
    {
        ArgumentNullException.ThrowIfNull(rodada);
        _rodadas.Add(rodada);
    }
}
