using FutSimulator.Core;

namespace FutSimulator.Debug;

/// <summary>
/// Contrato para qualquer componente do módulo <c>Debug</c> que assine o
/// <see cref="IEventBus"/> de forma estritamente read-only (RF-28, RN-05).
/// Implementações NUNCA devem publicar eventos no barramento nem acessar
/// <c>MatchState</c> diretamente — apenas observar o log de
/// <c>EventoDePartida</c> já emitido pela Match Engine.
/// </summary>
/// <remarks>
/// Reuso intencional do mesmo padrão adotado em <c>Stats/IEventBusSubscriber.cs</c>
/// (Tarefa 6.1), mantendo consistência estrutural entre os módulos assinantes
/// do EventBus.
/// </remarks>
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
