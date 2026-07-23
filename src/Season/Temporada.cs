using FutSimulator.Core;

namespace FutSimulator.Season;

public sealed class Temporada : ITemporada
{
    public TemporadaId Id { get; }
    public ulong Seed { get; }
    public SeasonState Estado { get; private set; }
    public DateTime DataDeCriacao { get; }

    public Temporada(ulong seed)
    {
        Id = TemporadaId.New();
        Seed = seed;
        Estado = SeasonState.DraftPendente;
        DataDeCriacao = DateTime.UtcNow;
    }

    public Result<Temporada> AvancarParaEmAndamento()
    {
        if (Estado != SeasonState.DraftPendente)
            return Error.From(
                "SEASON_INVALID_TRANSITION",
                $"Nao e possivel avancar para {SeasonState.EmAndamento} a partir do estado {Estado}."
            );

        Estado = SeasonState.EmAndamento;
        return this;
    }

    public Result<Temporada> Encerrar()
    {
        if (Estado != SeasonState.EmAndamento)
            return Error.From(
                "SEASON_INVALID_TRANSITION",
                $"Nao e possivel encerrar a temporada a partir do estado {Estado}."
            );

        Estado = SeasonState.Encerrada;
        return this;
    }
}
