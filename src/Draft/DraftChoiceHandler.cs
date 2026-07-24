using FutSimulator.Core;
using FutSimulator.Season;
using FutSimulator.World;

namespace FutSimulator.Draft;

/// <summary>
/// Implementação do handler de escolha do Draft.
/// Processa tanto escolhas do usuário (índice explícito) quanto da IA (aleatória, RN-16).
/// </summary>
public sealed class DraftChoiceHandler : IDraftChoiceHandler
{
    public Result<DraftLogEntry> EscolherParaUsuario(
        ClubeParticipante clube,
        SlotSorteio slot,
        int indiceEscolhido,
        DraftPoolTracker poolTracker)
    {
        if (clube is null)
            return Error.From("NULL_CLUBE", "O clube participante não pode ser nulo.");
        if (poolTracker is null)
            return Error.From("NULL_TRACKER", "O DraftPoolTracker não pode ser nulo.");

        if (indiceEscolhido < 0 || indiceEscolhido >= slot.Candidatos.Count)
            return Error.From(
                "INDICE_INVALIDO",
                $"Índice {indiceEscolhido} inválido. Deve estar entre 0 e {slot.Candidatos.Count - 1}.");

        var escolhido = slot.Candidatos[indiceEscolhido];

        var selecaoResult = poolTracker.Selecionar(escolhido.Id);
        if (selecaoResult.IsFailure)
            return selecaoResult.Error;

        return CriarEntry(clube, slot, escolhido);
    }

    public Result<DraftLogEntry> EscolherParaIA(
        ClubeParticipante clube,
        SlotSorteio slot,
        IRandomEngine randomEngine,
        DraftPoolTracker poolTracker)
    {
        if (clube is null)
            return Error.From("NULL_CLUBE", "O clube participante não pode ser nulo.");
        if (randomEngine is null)
            return Error.From("NULL_ENGINE", "A RandomEngine não pode ser nula.");
        if (poolTracker is null)
            return Error.From("NULL_TRACKER", "O DraftPoolTracker não pode ser nulo.");

        // RN-16: escolha puramente aleatória — não consulta atributos, posição, overall
        var subEngine = randomEngine.Derive($"draft_ia_choice_{clube.Clube.Id}_{slot.IndiceSlot}");
        var indiceEscolhido = subEngine.NextInt(0, slot.Candidatos.Count);

        var escolhido = slot.Candidatos[indiceEscolhido];

        var selecaoResult = poolTracker.Selecionar(escolhido.Id);
        if (selecaoResult.IsFailure)
            return selecaoResult.Error;

        return CriarEntry(clube, slot, escolhido);
    }

    private static DraftLogEntry CriarEntry(ClubeParticipante clube, SlotSorteio slot, Jogador escolhido)
    {
        var rejeitados = slot.Candidatos
            .Where(j => j.Id != escolhido.Id)
            .ToList()
            .AsReadOnly();

        return new DraftLogEntry(
            clube.Id,
            slot.IndiceSlot,
            slot.Posicao,
            slot.Candidatos,
            escolhido,
            rejeitados
        );
    }
}
