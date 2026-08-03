using FutSimulator.Season;

namespace FutSimulator.CompetitionSystem;

/// <summary>
/// Validação estrutural compartilhada da RN-21: um clube estrangeiro (cujo
/// <see cref="World.Clube.Pais"/> — carregado exclusivamente de dado externo,
/// RN-23 — não é o país-sede das competições nacionais) nunca pode aparecer
/// no pool de participantes de uma competição nacional (Brasileirão, Copa do
/// Brasil). Reaproveitada pelos geradores de calendário do Brasileirão
/// (Tarefa 7.2) e da Copa do Brasil (Tarefa 7.3) para não duplicar a
/// validação entre eles (RN-20).
/// </summary>
/// <remarks>
/// A origem do clube (<see cref="World.Clube.Pais"/>) é lida exclusivamente
/// do arquivo externo de clubes (<c>ClubeLoader</c>), nunca inferida por
/// heurística (nome, sigla, etc.) — a comparação abaixo é uma regra de
/// domínio explícita (RN-21), não uma inferência.
/// </remarks>
internal static class RestricaoNacionalidadeValidator
{
    /// <summary>País-sede das competições nacionais (Brasileirão e Copa do Brasil).</summary>
    public const string PaisNacional = "Brasil";

    /// <summary>
    /// Lança <see cref="ArgumentException"/> explícita se qualquer clube do
    /// pool for estrangeiro (<see cref="World.Clube.Pais"/> diferente de
    /// <see cref="PaisNacional"/>).
    /// </summary>
    /// <param name="clubes">Pool de clubes participantes a validar.</param>
    /// <param name="competicaoNome">Nome da competição, usado apenas na mensagem de erro.</param>
    public static void ValidarSomenteClubesNacionais(IReadOnlyList<ClubeParticipante> clubes, string competicaoNome)
    {
        ArgumentNullException.ThrowIfNull(clubes);

        var estrangeiros = clubes
            .Where(c => c.Clube.Pais != PaisNacional)
            .Select(c => $"{c.Clube.Nome} ({c.Clube.Pais})")
            .ToList();

        if (estrangeiros.Count > 0)
        {
            throw new ArgumentException(
                $"{competicaoNome} não aceita clubes estrangeiros (RN-21). " +
                $"Clube(s) estrangeiro(s) encontrado(s) no pool: {string.Join(", ", estrangeiros)}.",
                nameof(clubes));
        }
    }
}
