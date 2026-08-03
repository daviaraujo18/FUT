using FutSimulator.World;

namespace FutSimulator.CompetitionSystem;

/// <summary>
/// Helper compartilhado para a geração estrutural de fases de mata-mata
/// (nome, índice sequencial e referência ao <see cref="CompetitionConfig"/> de
/// origem), reaproveitado pelos geradores de calendário da Copa do Brasil
/// (Tarefa 7.3) e da Libertadores (Tarefa 7.4) para não duplicar a lógica de
/// nomeação/estrutura de fases de mata-mata entre os dois torneios (RN-20).
/// </summary>
/// <remarks>
/// Gera apenas a estrutura das fases (sem <see cref="Rodada"/>s) — os
/// confrontos de cada fase dependem de quem está classificado para entrar
/// nela, o que cada gerador resolve de forma própria: a Copa do Brasil sorteia
/// a 1ª fase diretamente do pool de clubes recebido (não há fase anterior); a
/// Libertadores nunca sorteia confrontos de mata-mata no momento da geração do
/// calendário inicial, pois os classificados só existem após a fase de grupos
/// ser resolvida (Tarefa 7.14, pós-rodada).
/// </remarks>
internal static class EstruturaFasesMataMataGenerator
{
    public static bool EhPotenciaDeDois(int valor) => valor > 0 && (valor & (valor - 1)) == 0;

    /// <summary>
    /// Cria a lista de <see cref="Fase"/>s estruturais de um mata-mata de
    /// eliminação simples com <paramref name="numeroParticipantes"/> clubes,
    /// sem gerar rodadas/confrontos.
    /// </summary>
    /// <param name="config"><see cref="CompetitionConfig"/> de origem, referenciada por todas as fases (RN-20).</param>
    /// <param name="numeroParticipantes">Número de clubes que entram no mata-mata — deve ser potência de 2 &gt;= 2.</param>
    /// <param name="indiceInicial">Índice da primeira fase gerada (permite encadear após uma fase de grupos, ex. Libertadores).</param>
    public static IReadOnlyList<Fase> GerarFasesEstruturais(
        CompetitionConfig config,
        int numeroParticipantes,
        int indiceInicial = 0)
    {
        ArgumentNullException.ThrowIfNull(config);

        if (numeroParticipantes < 2 || !EhPotenciaDeDois(numeroParticipantes))
        {
            throw new ArgumentException(
                $"O número de participantes do mata-mata deve ser uma potência de 2 maior ou igual a 2, recebido {numeroParticipantes}.",
                nameof(numeroParticipantes));
        }

        int numeroFases = (int)Math.Log2(numeroParticipantes);
        var fases = new List<Fase>(numeroFases);

        for (int i = 0; i < numeroFases; i++)
        {
            string nome = NomeDaFase(i, numeroFases);
            fases.Add(new Fase(FaseId.New(), nome, config, indiceInicial + i));
        }

        return fases;
    }

    /// <summary>
    /// Deriva o nome da fase a partir da distância até a final — nunca uma
    /// lista fixa hardcoded, sempre calculado a partir do próprio
    /// <paramref name="numeroFases"/>.
    /// </summary>
    public static string NomeDaFase(int indiceFase, int numeroFases)
    {
        int fasesRestantesAposEsta = numeroFases - indiceFase - 1;

        return fasesRestantesAposEsta switch
        {
            0 => "Final",
            1 => "Semifinal",
            2 => "Quartas de Final",
            _ => $"{indiceFase + 1}ª Fase"
        };
    }
}
