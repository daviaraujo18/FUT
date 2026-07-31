using System.Collections.Immutable;

namespace FutSimulator.MatchEngine;

internal sealed class UtilityAIScorer
{
    private static readonly TipoAcao[] TodasAcoes = Enum.GetValues<TipoAcao>();

    private readonly IUtilityFactor _attributeScorer;
    private readonly IUtilityFactor _contextScorer;
    private readonly IUtilityFactor _roleScorer;
    private readonly IUtilityFactor _fatiguePenalty;

    public UtilityAIScorer()
        : this(new AttributeScorer(), new ContextScorer(), new RoleScorer(), new FatiguePenalty())
    {
    }

    public UtilityAIScorer(
        IUtilityFactor attributeScorer,
        IUtilityFactor contextScorer,
        IUtilityFactor roleScorer,
        IUtilityFactor fatiguePenalty)
    {
        _attributeScorer = attributeScorer ?? throw new ArgumentNullException(nameof(attributeScorer));
        _contextScorer = contextScorer ?? throw new ArgumentNullException(nameof(contextScorer));
        _roleScorer = roleScorer ?? throw new ArgumentNullException(nameof(roleScorer));
        _fatiguePenalty = fatiguePenalty ?? throw new ArgumentNullException(nameof(fatiguePenalty));
    }

    public IReadOnlyList<AcaoCandidata> CalcularCandidatos(ScoringContext contexto)
    {
        var candidatos = new List<AcaoCandidata>(TodasAcoes.Length);

        foreach (var acao in TodasAcoes)
        {
            double attrScore = _attributeScorer.Calcular(contexto, acao);
            double ctxScore = _contextScorer.Calcular(contexto, acao);
            double roleWeight = _roleScorer.Calcular(contexto, acao);
            double fatigueMul = _fatiguePenalty.Calcular(contexto, acao);

            double score = attrScore * ctxScore * roleWeight * fatigueMul;

            if (score > 0.0)
                candidatos.Add(new AcaoCandidata(acao, Math.Min(score, 1.0)));
        }

        candidatos.Sort((a, b) => b.Score.CompareTo(a.Score));
        return candidatos.ToImmutableList();
    }

    /// <summary>
    /// Fatores individuais de scoring para uma ação específica. Usado em modo debug
    /// para identificar o fator que dominou a decisão (RN-05).
    /// </summary>
    public (double Atributo, double Contexto, double Funcao, double Fadiga) CalcularFatores(
        ScoringContext contexto, TipoAcao acao)
    {
        return (
            _attributeScorer.Calcular(contexto, acao),
            _contextScorer.Calcular(contexto, acao),
            _roleScorer.Calcular(contexto, acao),
            _fatiguePenalty.Calcular(contexto, acao));
    }
}
