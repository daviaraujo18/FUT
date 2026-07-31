using FutSimulator.Core;
using FutSimulator.Season;
using FutSimulator.World;

namespace FutSimulator.MatchEngine;

/// <summary>
/// Implementação pública da fachada <see cref="IMatchEngine"/>.
/// Toda a complexidade interna (MatchState, Perception, Movement, Ball,
/// Rules, Utility AI) fica invisível para quem chama.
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
        IEventBus eventBus,
        KnockoutRules? knockoutRules = null,
        bool modoDebug = false)
    {
        var controller = new MatchController();
        return controller.Executar(
            request,
            formacaoMandante,
            formacaoVisitante,
            matchEngine,
            eventBus,
            knockoutRules,
            atributosProvider: null,
            modoDebug);
    }
}
