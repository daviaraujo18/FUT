using FutSimulator.Stats;
using FutSimulator.World;

namespace FutSimulator.CompetitionSystem;

/// <summary>
/// Ordena uma <see cref="Classificacao"/> aplicando os critérios de
/// desempate declarados em <see cref="CompetitionConfig.CriteriosDesempate"/>,
/// na ordem em que aparecem — zero hardcode de "pontos, depois vitórias,
/// depois saldo" fixo no código (RN-20, NFR-10). Diferentes competições podem
/// declarar ordens distintas de critérios e produzir classificações distintas
/// para o mesmo conjunto de resultados, sem qualquer alteração de código.
/// </summary>
/// <remarks>
/// Pontos é sempre o critério primário — não é um "critério de desempate"
/// (é a própria definição de classificação de pontos corridos), portanto não
/// precisa constar em <see cref="CompetitionConfig.CriteriosDesempate"/>. Os
/// critérios declarados só são aplicados, em ordem, entre clubes empatados no
/// critério anterior (sequencial: só avança ao próximo se houver empate).
/// </remarks>
public static class CriterioDesempateResolver
{
    /// <summary>
    /// Ordena as classificações informadas (decrescente: melhor colocado
    /// primeiro) por Pontos e, em caso de empate, pelos critérios declarados
    /// em <paramref name="criteriosDesempate"/>, aplicados sequencialmente na
    /// ordem em que aparecem na lista.
    /// </summary>
    /// <param name="classificacoes">Classificações a ordenar.</param>
    /// <param name="criteriosDesempate">
    /// Lista ordenada de critérios de desempate, lida de
    /// <see cref="CompetitionConfig.CriteriosDesempate"/>. Critérios
    /// reconhecidos (não sensível a maiúsculas/minúsculas, espaços, `_`/`-`):
    /// <c>vitorias</c>, <c>empates</c>, <c>derrotas</c>, <c>saldoDeGols</c>,
    /// <c>golsPro</c>, <c>golsContra</c>, <c>pontos</c>.
    /// </param>
    /// <exception cref="ArgumentException">
    /// Um critério declarado em <paramref name="criteriosDesempate"/> não é
    /// reconhecido — falha explícita (nunca silenciosa) para evitar que um
    /// erro de digitação em `CompetitionConfig` seja ignorado.
    /// </exception>
    public static IReadOnlyList<Classificacao> Ordenar(
        IEnumerable<Classificacao> classificacoes,
        IReadOnlyList<string> criteriosDesempate)
    {
        ArgumentNullException.ThrowIfNull(classificacoes);
        ArgumentNullException.ThrowIfNull(criteriosDesempate);

        var comparer = ConstruirComparer(criteriosDesempate);
        return classificacoes.OrderBy(c => c, comparer).ToList();
    }

    private static IComparer<Classificacao> ConstruirComparer(IReadOnlyList<string> criteriosDesempate)
    {
        var seletores = new List<(Func<Classificacao, int> Chave, bool MaiorEMelhor)>
        {
            (c => c.Pontos, true),
        };

        foreach (var criterio in criteriosDesempate)
        {
            seletores.Add(ResolverCriterio(criterio));
        }

        return Comparer<Classificacao>.Create((x, y) =>
        {
            foreach (var (chave, maiorEMelhor) in seletores)
            {
                var comparacao = chave(x).CompareTo(chave(y));
                if (comparacao != 0)
                {
                    return maiorEMelhor ? -comparacao : comparacao;
                }
            }

            return 0;
        });
    }

    private static (Func<Classificacao, int> Chave, bool MaiorEMelhor) ResolverCriterio(string criterio)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(criterio);

        var normalizado = new string(criterio
            .Where(char.IsLetter)
            .ToArray())
            .ToLowerInvariant();

        return normalizado switch
        {
            "pontos" => (c => c.Pontos, true),
            "vitorias" => (c => c.Vitorias, true),
            "empates" => (c => c.Empates, true),
            "derrotas" => (c => c.Derrotas, false),
            "saldodegols" or "saldogols" => (c => c.SaldoGols, true),
            "golspro" => (c => c.GolsPro, true),
            "golscontra" => (c => c.GolsContra, false),
            _ => throw new ArgumentException(
                $"Critério de desempate '{criterio}' não é reconhecido. " +
                "Critérios válidos: pontos, vitorias, empates, derrotas, saldoDeGols, golsPro, golsContra.",
                nameof(criterio)),
        };
    }
}
