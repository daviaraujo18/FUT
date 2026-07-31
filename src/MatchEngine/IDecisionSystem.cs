using FutSimulator.Core;

namespace FutSimulator.MatchEngine;

/// <summary>
/// Interface para o sistema de decisão de jogadores.
/// Implementada por <see cref="UtilityAIDecisionSystem"/> (Sprint 5).
/// O <see cref="PlaceholderDecisionSystem"/> da Sprint 4 é mantido apenas
/// para testes de regressão — não é usado no fluxo principal.
/// </summary>
internal interface IDecisionSystem
{
    /// <summary>
    /// Decide a ação de um jogador com base no seu contexto perceptual.
    /// </summary>
    /// <param name="contexto">Contexto perceptual do jogador no tick corrente.</param>
    /// <param name="random">Gerador de aleatoriedade (ADR-006).</param>
    /// <returns>Decisão contendo ação, alvo e intensidade.</returns>
    DecisaoJogador Decidir(PerceptionContext contexto, IRandomEngine random);
}
