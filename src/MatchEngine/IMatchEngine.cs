using FutSimulator.Core;
using FutSimulator.Season;
using FutSimulator.World;

namespace FutSimulator.MatchEngine;

/// <summary>
/// Interface pública da Match Engine.
/// Permite que a App (composition root) ou o CompetitionSystem iniciem
/// uma partida sem conhecer nenhum tipo interno do módulo MatchEngine
/// (MatchState, MatchController, sistemas de percepção, movimento, etc.).
/// </summary>
public interface IMatchEngine
{
    /// <summary>
    /// Executa uma partida completa do início ao fim.
    /// </summary>
    /// <param name="request">Configuração da partida (clubes, escalações, seed).</param>
    /// <param name="formacaoMandante">Formação tática do clube mandante.</param>
    /// <param name="formacaoVisitante">Formação tática do clube visitante.</param>
    /// <param name="matchEngine">Gerador de aleatoriedade para a partida.</param>
    /// <param name="eventBus">Barramento de eventos para publicação.</param>
    /// <param name="knockoutRules">
    /// Regras de mata-mata. Se não-nulo e a partida terminar empatada, a Match
    /// Engine executa prorrogação e/ou disputa de pênaltis (RF-19).
    /// </param>
    /// <param name="modoDebug">
    /// Quando <c>true</c>, anexa metadados de decisão da Utility AI e de
    /// resolução da Probability Engine aos eventos de ação (RF-28). Padrão: <c>false</c>.
    /// </param>
    /// <returns>Resultado imutável da partida.</returns>
    MatchResult ExecutarPartida(
        MatchSetupRequest request,
        Formacao formacaoMandante,
        Formacao formacaoVisitante,
        IRandomEngine matchEngine,
        IEventBus eventBus,
        KnockoutRules? knockoutRules = null,
        bool modoDebug = false);
}
