using FutSimulator.Core;
using FutSimulator.Season;
using FutSimulator.World;

namespace FutSimulator.CompetitionSystem;

/// <summary>
/// Gera deterministicamente a estrutura de fases eliminatórias da Copa do
/// Brasil (RF-06, RN-20, RN-30). O número e a composição das fases (quantos
/// confrontos cada uma tem) são derivados exclusivamente de
/// <see cref="CompetitionConfig.NumeroParticipantes"/> — nunca hardcoded no
/// gerador — através da divisão sucessiva por dois até restar um único
/// classificado final.
/// </summary>
/// <remarks>
/// Apenas a 1ª fase é sorteada com confrontos reais a partir do pool de
/// clubes participantes, via <see cref="IRandomEngine"/> derivado do seed
/// mestre (ADR-006/L6 — nunca <c>System.Random</c> direto). As fases
/// seguintes são geradas apenas estruturalmente (nome/índice/referência a
/// <see cref="World.CompetitionConfig"/>, sem confrontos) — elas dependem dos
/// classificados reais da fase anterior, que só existem após a resolução de
/// resultado (Tarefa 7.14, pós-rodada). Isso evita sortear confrontos "no
/// escuro" antes de a fase anterior estar completamente resolvida.
///
/// A restrição de clubes estrangeiros (RN-21) é validada estruturalmente via
/// <see cref="RestricaoNacionalidadeValidator"/> (Tarefa 7.5), compartilhado
/// com o Brasileirão.
/// </remarks>
public static class CalendarioCopaDoBrasilGenerator
{
    /// <summary>
    /// Gera a lista de <see cref="Fase"/>s eliminatórias da Copa do Brasil.
    /// </summary>
    /// <param name="config">
    /// <see cref="CompetitionConfig"/> da Copa do Brasil — fonte exclusiva do
    /// número de participantes/fases (RN-20).
    /// </param>
    /// <param name="clubes">Pool de clubes participantes (deve conter exatamente <see cref="CompetitionConfig.NumeroParticipantes"/> clubes).</param>
    /// <param name="randomEngine">
    /// Sub-stream de <see cref="IRandomEngine"/> já derivado do seed mestre da
    /// Temporada para este contexto (ADR-006) — usado para sortear os
    /// confrontos da 1ª fase.
    /// </param>
    public static IReadOnlyList<Fase> Gerar(CompetitionConfig config, IReadOnlyList<ClubeParticipante> clubes, IRandomEngine randomEngine)
    {
        ArgumentNullException.ThrowIfNull(config);
        ArgumentNullException.ThrowIfNull(clubes);
        ArgumentNullException.ThrowIfNull(randomEngine);

        int numeroParticipantes = config.NumeroParticipantes;

        if (clubes.Count != numeroParticipantes)
        {
            throw new ArgumentException(
                $"A Copa do Brasil exige exatamente {numeroParticipantes} clubes participantes (conforme CompetitionConfig), recebido {clubes.Count}.",
                nameof(clubes));
        }

        RestricaoNacionalidadeValidator.ValidarSomenteClubesNacionais(clubes, config.Nome);

        var fases = EstruturaFasesMataMataGenerator.GerarFasesEstruturais(config, numeroParticipantes);

        // Apenas a 1ª fase tem confrontos sorteados: as demais dependem dos
        // classificados reais da fase anterior (Tarefa 7.14), ainda
        // desconhecidos neste ponto.
        var primeiraFase = fases[0];
        var ordem = clubes.Select(c => c.Id).ToList();
        randomEngine.Shuffle(ordem);

        var confrontosPrimeiraFase = new List<Confronto>(ordem.Count / 2);
        for (int i = 0; i < ordem.Count; i += 2)
        {
            var mandante = ordem[i];
            var visitante = ordem[i + 1];
            confrontosPrimeiraFase.Add(new Confronto(ConfrontoId.New(), mandante, visitante, config.Nome, primeiraFase.Id, rodadaIndice: 0));
        }

        primeiraFase.AdicionarRodada(new Rodada(RodadaId.New(), indice: 0, confrontosPrimeiraFase));

        return fases;
    }
}
