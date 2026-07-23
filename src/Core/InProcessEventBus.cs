using System.Collections.Concurrent;

namespace FutSimulator.Core;

public sealed class InProcessEventBus : IEventBus
{
    private readonly ConcurrentDictionary<Type, object> _handlers = new();

    public void Publish<T>(T evento)
    {
        if (_handlers.TryGetValue(typeof(T), out var holder))
        {
            var handlers = (List<Action<T>>)holder;
            List<Action<T>> snapshot;
            lock (handlers)
            {
                snapshot = handlers.ToList();
            }
            // Bug 9: Handler com excecao nao quebra cadeia de handlers
            foreach (var handler in snapshot)
            {
                try
                {
                    handler(evento);
                }
                catch (Exception ex)
                {
                    // Nao relanca para que handlers subsequentes ainda recebam o evento.
                    // Handlers nao devem lancar excecoes como regra de design.
                    Console.Error.WriteLine($"[EventBus] Handler exception: {ex.Message}");
                }
            }
        }
    }

    public void Subscribe<T>(Action<T> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        var handlers = (List<Action<T>>)_handlers.GetOrAdd(typeof(T), _ => new List<Action<T>>());
        lock (handlers)
        {
            handlers.Add(handler);
        }
    }

    public void Unsubscribe<T>(Action<T> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        if (_handlers.TryGetValue(typeof(T), out var holder))
        {
            var handlers = (List<Action<T>>)holder;
            lock (handlers)
            {
                handlers.Remove(handler);
            }
        }
    }
}
