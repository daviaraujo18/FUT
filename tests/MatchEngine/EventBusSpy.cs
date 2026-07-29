using System.Collections.Generic;
using FutSimulator.Core;

namespace FutSimulator.Tests.MatchEngine;

/// <summary>
/// Spy que implementa <see cref="IEventBus"/> e coleta todos os eventos
/// publicados para verificação em testes.
/// </summary>
internal sealed class EventBusSpy : IEventBus
{
    public List<object> PublishedEvents { get; } = new();

    public void Publish<T>(T evento)
    {
        PublishedEvents.Add(evento!);
    }

    public void Subscribe<T>(Action<T> handler)
    {
        // Não usado nos testes — apenas coleta os eventos publicados.
    }

    public void Unsubscribe<T>(Action<T> handler)
    {
        // Não usado nos testes.
    }
}
