using FutSimulator.Core;
using FutSimulator.Season;
using FutSimulator.World;

namespace FutSimulator.Draft;

/// <summary>
/// Implementação do sorteio de 5 candidatos por slot posicional.
/// Usa sub-stream derivation da RandomEngine para garantir determinismo (RN-30, ADR-006).
/// </summary>
public sealed class DraftSorter : IDraftSorter
{
    public Result<IReadOnlyList<SlotSorteio>> SortearSlots(
        ClubeParticipante clube,
        IReadOnlyList<Posicao> slotsPosicionais,
        DraftPool pool,
        IRandomEngine randomEngine)
    {
        if (clube is null)
            return Error.From("NULL_CLUBE", "O clube participante não pode ser nulo.");
        if (slotsPosicionais is null || slotsPosicionais.Count == 0)
            return Error.From("SLOTS_VAZIOS", "A lista de slots posicionais não pode ser vazia.");
        if (pool is null)
            return Error.From("NULL_POOL", "O DraftPool não pode ser nulo.");
        if (randomEngine is null)
            return Error.From("NULL_ENGINE", "A RandomEngine não pode ser nula.");

        // Conjunto de IDs dos jogadores já sorteados para slots anteriores
        // Garante que um mesmo jogador não seja candidato a dois slots do mesmo clube.
        var sorteados = new HashSet<JogadorId>();
        var resultados = new List<SlotSorteio>(slotsPosicionais.Count);

        for (int i = 0; i < slotsPosicionais.Count; i++)
        {
            var posicao = slotsPosicionais[i];

            // RN-29 / ADR-006: sub-stream derivado da seed mestre + contexto específico
            var subEngine = randomEngine.Derive($"draft_sort_{clube.Clube.Id}_{i}");

            // Obter candidatos disponíveis da posição, excluindo já sorteados
            var candidatosDisponiveis = pool
                .ObterPorPosicao(posicao)
                .Where(j => !sorteados.Contains(j.Id))
                .ToList();

            if (candidatosDisponiveis.Count < 5)
                return Error.From(
                    "INSUFFICIENT_POOL",
                    $"Pool insuficiente para posição {posicao} no slot {i} do clube {clube.Clube.Nome}. " +
                    $"Necessário: 5, disponível: {candidatosDisponiveis.Count}."
                );

            // Sortear 5 candidatos distintos via shuffle
            subEngine.Shuffle(candidatosDisponiveis);
            var selecionados = candidatosDisponiveis.Take(5).ToList().AsReadOnly();

            // Atualizar controle de disponibilidade
            foreach (var jogador in selecionados)
                sorteados.Add(jogador.Id);

            resultados.Add(new SlotSorteio(i, posicao, selecionados));
        }

        return resultados.AsReadOnly();
    }
}
