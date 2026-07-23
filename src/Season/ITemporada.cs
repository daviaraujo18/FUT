using FutSimulator.Core;

namespace FutSimulator.Season;

public interface ITemporada
{
    TemporadaId Id { get; }
    ulong Seed { get; }
    SeasonState Estado { get; }
    DateTime DataDeCriacao { get; }
    Result<Temporada> AvancarParaEmAndamento();
    Result<Temporada> Encerrar();
}
