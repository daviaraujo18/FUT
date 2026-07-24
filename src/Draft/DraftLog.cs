using FutSimulator.Core;

namespace FutSimulator.Draft;

/// <summary>
/// Coleta imutável de entradas de log do Draft.
/// Armazena a seed mestre da temporada para replay e debug (RF-28, RN-30).
/// Depois de finalizado (Complete()), não aceita mais entradas.
/// </summary>
public sealed class DraftLog
{
    private readonly List<DraftLogEntry> _entries = new();
    private bool _completed;

    public ulong Seed { get; }
    public IReadOnlyList<DraftLogEntry> Entries => _entries.AsReadOnly();

    public bool IsCompleted => _completed;

    public DraftLog(ulong seed)
    {
        Seed = seed;
    }

    /// <summary>
    /// Adiciona uma entrada ao log. Retorna Failure se o log já foi finalizado.
    /// </summary>
    public Result<DraftLog> AddEntry(DraftLogEntry entry)
    {
        if (_completed)
            return Error.From(
                "DRAFT_LOG_COMPLETED",
                "O log do Draft já foi finalizado. Novas entradas não são permitidas.");

        _entries.Add(entry);
        return this;
    }

    /// <summary>
    /// Finaliza o log. Após chamar Complete(), nenhuma nova entrada pode ser adicionada.
    /// </summary>
    public Result<DraftLog> Complete()
    {
        if (_completed)
            return Error.From(
                "ALREADY_COMPLETED",
                "O log do Draft já foi finalizado.");

        _completed = true;
        return this;
    }
}
