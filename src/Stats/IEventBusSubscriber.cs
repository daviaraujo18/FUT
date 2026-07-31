using FutSimulator.Core;

namespace FutSimulator.Stats;

/// <summary>
/// Contrato para qualquer componente do módulo <c>Stats</c> que assine o
/// <see cref="IEventBus"/> de forma estritamente read-only (RN-09, RN-06).
/// Implementações NUNCA devem publicar eventos no barramento — apenas
/// observar o log de <c>EventoDePartida</c> já emitido pela Match Engine.
/// </summary>
public interface IEventBusSubscriber
{
    /// <summary>
    /// Registra os handlers de leitura deste componente no <paramref name="eventBus"/>.
    /// </summary>
    void Subscribe(IEventBus eventBus);

    /// <summary>
    /// Remove os handlers de leitura deste componente do <paramref name="eventBus"/>.
    /// </summary>
    void Unsubscribe(IEventBus eventBus);
}
