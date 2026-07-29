using FutSimulator.Core;
using FutSimulator.Season;

namespace FutSimulator.MatchEngine;

/// <summary>
/// Implementação pública da fachada <see cref="IMatchEngine"/>.
/// Toda a complexidade interna (MatchState, Perception, Movement, Ball,
/// Rules, PlaceholderDecision) fica invisível para quem chama.
/// </summary>
public sealed class MatchEngineService : IMatchEngine
{
    /// <summary>
    /// Executa uma partida completa delegando ao <see cref="MatchController"/>
    /// interno. O chamador nunca tem acesso a tipos internos do módulo.
    /// </summary>
    /// <inheritdoc/>
    public MatchResult ExecutarPartida(
        MatchSetupRequest request,
        Formacao formacaoMandante,
        Formacao formacaoVisitante,
        IRandomEngine matchEngine,
        IEventBus eventBus)
    {
        var controller = new MatchController();
        return controller.Executar(
            request,
            formacaoMandante,
            formacaoVisitante,
            matchEngine,
            eventBus);
    }
}
