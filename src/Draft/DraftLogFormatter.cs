using FutSimulator.Season;

namespace FutSimulator.Draft;

/// <summary>
/// Utilitário estático para formatação do log do Draft em string legível para debug.
/// RF-28: Log acessível para debug e inspeção.
/// </summary>
public static class DraftLogFormatter
{
    /// <summary>
    /// Formata o log completo como string legível para debug.
    /// </summary>
    /// <param name="log">O log do Draft a ser formatado.</param>
    /// <param name="clubes">Lista opcional de clubes participantes para exibir nomes dos clubes.</param>
    public static string Format(DraftLog log, IReadOnlyList<ClubeParticipante>? clubes = null)
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine($"=== Draft Log (Seed: {log.Seed}) ===");
        sb.AppendLine($"Total de escolhas: {log.Entries.Count}");
        sb.AppendLine($"Finalizado: {log.IsCompleted}");
        sb.AppendLine();

        int grupoAtual = 0;
        foreach (var entry in log.Entries)
        {
            string clubeNome = clubes?.FirstOrDefault(c => c.Id == entry.ClubeId)?.Clube?.Nome ?? entry.ClubeId.ToString();
            sb.AppendLine($"[{grupoAtual}] Clube: {clubeNome} | Slot: {entry.SlotIndex} | Posicao: {entry.Posicao}");
            sb.AppendLine($"    Escolhido: {entry.Escolhido.Nome} ({entry.Escolhido.Id})");
            sb.AppendLine($"    Candidatos: {string.Join(", ", entry.Candidatos.Select(j => j.Nome))}");
            grupoAtual++;
        }

        return sb.ToString();
    }

    /// <summary>
    /// Formata uma única entrada de log como string.
    /// </summary>
    public static string FormatEntry(DraftLogEntry entry)
    {
        return $"[Slot {entry.SlotIndex}] {entry.Posicao} -> {entry.Escolhido.Nome} " +
               $"(candidatos: {string.Join(", ", entry.Candidatos.Select(j => j.Nome))})";
    }
}
