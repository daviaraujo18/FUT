using FutSimulator.Core;
using FutSimulator.Season;
using FutSimulator.World;

namespace FutSimulator.Draft;

/// <summary>
/// Serviço responsável por sortear 5 candidatos por slot posicional
/// a partir do pool global do Draft, usando a RandomEngine central (RN-29, RN-30).
/// </summary>
public interface IDraftSorter
{
    /// <summary>
    /// Para cada slot posicional do clube, sorteia exatamente 5 candidatos
    /// da posição correspondente a partir do pool disponível.
    /// </summary>
    /// <param name="clube">Clube participante com formação definida.</param>
    /// <param name="slotsPosicionais">Lista de posições dos slots a serem preenchidos (titulares + reservas).</param>
    /// <param name="pool">Pool global de jogadores disponíveis para o Draft.</param>
    /// <param name="randomEngine">RandomEngine central (já derivada da seed mestre da temporada).</param>
    /// <returns>
    /// Success com lista de <see cref="SlotSorteio"/> (um por slot),
    /// ou Failure se o pool não tiver 5 jogadores disponíveis para alguma posição.
    /// </returns>
    Result<IReadOnlyList<SlotSorteio>> SortearSlots(
        ClubeParticipante clube,
        IReadOnlyList<SlotPosicional> slotsPosicionais,
        DraftPool pool,
        IRandomEngine randomEngine);
}
