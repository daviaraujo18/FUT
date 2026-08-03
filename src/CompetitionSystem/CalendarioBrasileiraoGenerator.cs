using FutSimulator.Core;
using FutSimulator.Season;
using FutSimulator.World;

namespace FutSimulator.CompetitionSystem;

/// <summary>
/// Gera deterministicamente o calendário do Brasileirão: 2*(N-1) rodadas
/// (turno e returno) para os N clubes participantes definidos em
/// <see cref="CompetitionConfig.NumeroParticipantes"/> (padrão 20, 38
/// rodadas — nunca hardcoded, RN-20), todos se enfrentando mandante e
/// visitante exatamente uma vez em cada mando (RF-06, RN-30).
/// </summary>
/// <remarks>
/// O algoritmo é o método do círculo ("circle method") clássico de
/// round-robin: fixa-se um clube e roda-se os demais a cada rodada,
/// produzindo N-1 rodadas com N/2 confrontos cada para o turno; o returno
/// repete os mesmos pares com o mando invertido. A ordem inicial dos clubes
/// é embaralhada via <see cref="IRandomEngine"/> (nunca <c>System.Random</c>
/// direto — ADR-006/L6), garantindo que o mesmo seed mestre produza sempre o
/// mesmo calendário (RN-30) e que seeds diferentes produzam calendários
/// diferentes.
///
/// A restrição de clubes estrangeiros (RN-21) é validada estruturalmente via
/// <see cref="RestricaoNacionalidadeValidator"/> (Tarefa 7.5), reaproveitado
/// também pela Copa do Brasil — nenhuma heurística própria de nacionalidade
/// neste gerador.
/// </remarks>
public static class CalendarioBrasileiraoGenerator
{
    /// <summary>
    /// Gera a <see cref="Fase"/> única do Brasileirão (turno único de pontos
    /// corridos) a partir do pool de clubes participantes.
    /// </summary>
    /// <param name="config">
    /// <see cref="CompetitionConfig"/> do Brasileirão — fonte exclusiva do
    /// número de participantes (RN-20), referenciada pela <see cref="Fase"/>
    /// gerada.
    /// </param>
    /// <param name="clubes">Pool de clubes participantes (deve conter exatamente <see cref="CompetitionConfig.NumeroParticipantes"/>).</param>
    /// <param name="randomEngine">
    /// Sub-stream de <see cref="IRandomEngine"/> já derivado do seed mestre da
    /// Temporada para este contexto (ADR-006) — usado apenas para embaralhar a
    /// ordem inicial dos clubes antes de aplicar o método do círculo.
    /// </param>
    public static Fase Gerar(CompetitionConfig config, IReadOnlyList<ClubeParticipante> clubes, IRandomEngine randomEngine)
    {
        ArgumentNullException.ThrowIfNull(config);
        ArgumentNullException.ThrowIfNull(clubes);
        ArgumentNullException.ThrowIfNull(randomEngine);

        int numeroParticipantes = config.NumeroParticipantes;

        if (clubes.Count != numeroParticipantes)
        {
            throw new ArgumentException(
                $"O Brasileirão exige exatamente {numeroParticipantes} clubes participantes (conforme CompetitionConfig), recebido {clubes.Count}.",
                nameof(clubes));
        }

        RestricaoNacionalidadeValidator.ValidarSomenteClubesNacionais(clubes, config.Nome);

        int numeroRodadasPorTurno = numeroParticipantes - 1;

        var ordem = clubes.Select(c => c.Id).ToList();
        randomEngine.Shuffle(ordem);

        var fase = new Fase(FaseId.New(), "Turno Único", config, indice: 0);

        var paresTurno = GerarParesRoundRobin(ordem);

        for (int rodadaIndice = 0; rodadaIndice < numeroRodadasPorTurno; rodadaIndice++)
        {
            var confrontosTurno = paresTurno[rodadaIndice]
                .Select(par => new Confronto(ConfrontoId.New(), par.Mandante, par.Visitante, config.Nome, fase.Id, rodadaIndice))
                .ToList();

            fase.AdicionarRodada(new Rodada(RodadaId.New(), rodadaIndice, confrontosTurno));
        }

        for (int rodadaTurno = 0; rodadaTurno < numeroRodadasPorTurno; rodadaTurno++)
        {
            int rodadaIndice = numeroRodadasPorTurno + rodadaTurno;

            var confrontosReturno = paresTurno[rodadaTurno]
                // Returno: mesmo par, mando invertido em relação ao turno.
                .Select(par => new Confronto(ConfrontoId.New(), par.Visitante, par.Mandante, config.Nome, fase.Id, rodadaIndice))
                .ToList();

            fase.AdicionarRodada(new Rodada(RodadaId.New(), rodadaIndice, confrontosReturno));
        }

        return fase;
    }

    /// <summary>
    /// Aplica o método do círculo: retorna, para cada uma das N-1 rodadas do
    /// turno, a lista de N/2 pares (mandante, visitante) daquela rodada.
    /// </summary>
    private static List<List<(ClubeParticipanteId Mandante, ClubeParticipanteId Visitante)>> GerarParesRoundRobin(
        IReadOnlyList<ClubeParticipanteId> ordem)
    {
        int n = ordem.Count;
        int metade = n / 2;

        // arr[0] fica fixo; os demais rodam a cada rodada.
        var arr = ordem.ToList();
        var resultado = new List<List<(ClubeParticipanteId, ClubeParticipanteId)>>(n - 1);

        for (int rodada = 0; rodada < n - 1; rodada++)
        {
            var pares = new List<(ClubeParticipanteId, ClubeParticipanteId)>(metade);

            for (int i = 0; i < metade; i++)
            {
                var esquerda = arr[i];
                var direita = arr[n - 1 - i];

                // Alterna mando por rodada/posição para não concentrar sempre
                // o mesmo lado como mandante na posição fixa.
                bool inverteMando = (rodada + i) % 2 == 0;
                var (mandante, visitante) = inverteMando ? (esquerda, direita) : (direita, esquerda);

                pares.Add((mandante, visitante));
            }

            resultado.Add(pares);

            // Rotaciona todos exceto o primeiro elemento (mantido fixo).
            var ultimo = arr[n - 1];
            for (int i = n - 1; i > 1; i--)
            {
                arr[i] = arr[i - 1];
            }
            arr[1] = ultimo;
        }

        return resultado;
    }
}
