using FutSimulator.Core;

namespace FutSimulator.Draft;

/// <summary>
/// Servico de verificacao de replay do Draft.
/// Dado um log e seed, verifica que as escolhas sao deterministicas (RN-30)
/// e permite reconstruir a sequencia completa do Draft.
/// </summary>
public sealed class DraftLogReplayService
{
    /// <summary>
    /// Verifica a integridade estrutural do log do Draft.
    /// Esta é uma verificação de consistência interna — não um replay completo
    /// (o replay completo é feito via DraftOrchestrator com a mesma seed).
    ///
    /// A verificação inclui:
    /// - Nenhuma entrada duplicada (mesmo ClubeId + SlotIndex)
    /// - Contagem total de entradas compatível (distinct clubes × 20 slots)
    /// - Para cada clube, slots contíguos 0..19 sem gaps nem duplicatas
    /// - Em cada entrada: Escolhido está presente em Candidatos
    /// - Em cada entrada: Rejeitados = Candidatos - {Escolhido}
    /// </summary>
    /// <param name="log">O log do Draft a ser verificado.</param>
    /// <returns>Success(true) se íntegro, Failure com descrição caso contrário.</returns>
    public Result<bool> VerificarDeterminismo(DraftLog log)
    {
        if (log is null)
            return Error.From("NULL_LOG", "O log não pode ser nulo.");

        if (!log.IsCompleted)
            return Error.From("LOG_NOT_COMPLETED", "O log precisa estar finalizado para verificação.");

        if (log.Entries.Count == 0)
            return Error.From("LOG_EMPTY", "O log está vazio.");

        // ── Verifica duplicatas de (ClubeId, SlotIndex) ──
        var allPairs = log.Entries
            .Select(e => (e.ClubeId, e.SlotIndex))
            .ToList();

        if (allPairs.Count != allPairs.Distinct().Count())
            return Error.From(
                "DUPLICATE_ENTRY",
                "Existem entradas duplicadas (mesmo ClubeId e SlotIndex).");

        // ── Agrupa por clube ──
        var porClube = log.Entries
            .GroupBy(e => e.ClubeId)
            .ToList();

        // ── Verifica contagem total: distinct clubes × 20 slots ──
        var expectedTotal = porClube.Count * 20;
        if (log.Entries.Count != expectedTotal)
            return Error.From(
                "INVALID_ENTRY_COUNT",
                $"Contagem de entradas inválida. Esperado {expectedTotal}, encontrado {log.Entries.Count}.");

        foreach (var clubeGroup in porClube)
        {
            var entries = clubeGroup
                .OrderBy(e => e.SlotIndex)
                .ToList();

            // ── Verifica slots contíguos 0..19 ──
            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i].SlotIndex != i)
                    return Error.From(
                        "SLOT_GAP",
                        $"Clube {clubeGroup.Key.Value}: esperado slot {i}, encontrado slot {entries[i].SlotIndex}.");
            }

            // ── Verifica consistência interna de cada entrada ──
            foreach (var entry in entries)
            {
                // Escolhido deve estar em Candidatos
                if (!entry.Candidatos.Any(c => c.Id == entry.Escolhido.Id))
                    return Error.From(
                        "ESCOLHIDO_NOT_IN_CANDIDATOS",
                        $"Clube {clubeGroup.Key.Value}, slot {entry.SlotIndex}: " +
                        $"jogador escolhido ({entry.Escolhido.Nome}) não está entre os candidatos.");

                // Rejeitados = Candidatos - {Escolhido}
                if (entry.Rejeitados.Count != entry.Candidatos.Count - 1)
                    return Error.From(
                        "REJEITADOS_COUNT_MISMATCH",
                        $"Clube {clubeGroup.Key.Value}, slot {entry.SlotIndex}: " +
                        $"quantidade de rejeitados ({entry.Rejeitados.Count}) " +
                        $"não é candidatos - 1 ({entry.Candidatos.Count - 1}).");

                if (entry.Rejeitados.Any(r => r.Id == entry.Escolhido.Id))
                    return Error.From(
                        "ESCOLHIDO_IN_REJEITADOS",
                        $"Clube {clubeGroup.Key.Value}, slot {entry.SlotIndex}: " +
                        $"jogador escolhido aparece na lista de rejeitados.");

                if (!entry.Rejeitados.All(r => entry.Candidatos.Any(c => c.Id == r.Id)))
                    return Error.From(
                        "REJEITADO_NOT_IN_CANDIDATOS",
                        $"Clube {clubeGroup.Key.Value}, slot {entry.SlotIndex}: " +
                        $"um dos rejeitados não está entre os candidatos.");
            }
        }

        return true;
    }

    /// <summary>
    /// Reconstroi um resumo textual do log: para cada clube, lista os jogadores
    /// escolhidos em ordem de slot.
    /// </summary>
    /// <param name="log">O log do Draft.</param>
    /// <returns>String formatada com a sequencia de escolhas por clube.</returns>
    public string ReconstruirSequencia(DraftLog log)
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine($"Reconstrucao do Draft (Seed: {log.Seed})");
        sb.AppendLine(new string('-', 50));

        var porClube = log.Entries
            .GroupBy(e => e.ClubeId)
            .OrderBy(g => g.Key.Value);

        foreach (var clubeGroup in porClube)
        {
            sb.AppendLine($"\nClube: {clubeGroup.Key}");
            foreach (var entry in clubeGroup.OrderBy(e => e.SlotIndex))
            {
                sb.AppendLine($"  Slot {entry.SlotIndex,2} ({entry.Posicao,-15}): {entry.Escolhido.Nome}");
            }
        }

        return sb.ToString();
    }
}
