using FutSimulator.MatchEngine;
using FutSimulator.Season;
using FutSimulator.Stats;

namespace FutSimulator.CompetitionSystem;

/// <summary>
/// Classificação de pontos corridos de uma <see cref="Fase"/>, atualizada
/// exclusivamente a partir de <see cref="Confronto"/>s encerrados daquela
/// fase e do <see cref="MatchResult"/> que os encerrou. Reaproveita
/// <see cref="Stats.ClassificacaoCalculator"/> (Sprint 6) para derivar
/// pontos/V/E/D/saldo — nenhuma reimplementação paralela da regra de
/// pontuação já validada em <c>Stats</c> (RF-20, RF-22, RN-09). Nunca lê
/// <c>MatchState</c> diretamente (RN-06) — apenas tipos públicos já
/// expostos pela Match Engine.
/// </summary>
/// <remarks>
/// Primeiro ponto do sistema em que <c>Stats</c> é consumido fora de um
/// teste (Tarefa 7.7), fechando parcialmente o gap registrado ao final da
/// Sprint 6 (<c>docs/progress/_context.md</c>).
/// </remarks>
public sealed class ClassificacaoFase
{
    private readonly ClassificacaoCalculator _calculator = new();

    /// <summary>Fase de pontos corridos a que esta classificação pertence.</summary>
    public FaseId FaseId { get; }

    public ClassificacaoFase(FaseId faseId)
    {
        FaseId = faseId;
    }

    /// <summary>
    /// Classificação atual de todos os clubes já processados nesta fase,
    /// derivada exclusivamente do <see cref="Stats.ClassificacaoCalculator"/>
    /// subjacente — somente leitura.
    /// </summary>
    public IReadOnlyDictionary<ClubeParticipanteId, Classificacao> Classificacoes => _calculator.Classificacoes;

    /// <summary>
    /// Atualiza a classificação a partir de um <see cref="Confronto"/> desta
    /// fase já encerrado e do <see cref="MatchResult"/> que o encerrou.
    /// Delega inteiramente o cálculo de pontos/V/E/D/saldo a
    /// <see cref="Stats.ClassificacaoCalculator.RegistrarResultado"/> — este
    /// método apenas valida a pertinência do confronto à fase e repassa
    /// mandante/visitante/resultado.
    /// </summary>
    /// <param name="confronto">Confronto já encerrado (<see cref="StatusConfronto.Encerrado"/>) pertencente a esta fase.</param>
    /// <param name="resultado">
    /// <see cref="MatchResult"/> publicado pela Match Engine que encerrou o
    /// confronto — a mesma instância usada em <see cref="Confronto.RegistrarResultado"/>.
    /// </param>
    public void RegistrarConfrontoEncerrado(Confronto confronto, MatchResult resultado)
    {
        ArgumentNullException.ThrowIfNull(confronto);
        ArgumentNullException.ThrowIfNull(resultado);

        if (confronto.FaseId != FaseId)
        {
            throw new ArgumentException(
                $"Confronto {confronto.Id.Value} pertence à fase {confronto.FaseId.Value}, não a esta fase ({FaseId.Value}).",
                nameof(confronto));
        }

        if (confronto.Status != StatusConfronto.Encerrado)
        {
            throw new InvalidOperationException(
                $"Confronto {confronto.Id.Value} ainda não está encerrado (status atual: {confronto.Status}) — " +
                "a classificação só pode ser atualizada a partir de confrontos já resolvidos.");
        }

        _calculator.RegistrarResultado(resultado, confronto.MandanteId, confronto.VisitanteId);
    }

    /// <summary>
    /// Função pura (Tarefa 7.8): dado o conjunto de <see cref="Confronto"/>s de
    /// uma fase, recalcula a <see cref="Classificacao"/> completa do zero,
    /// considerando exclusivamente os confrontos já <see cref="StatusConfronto.Encerrado"/>
    /// pertencentes a <paramref name="faseId"/> — confrontos de outras fases ou
    /// ainda não encerrados (agendados/em andamento) são ignorados, sem lançar
    /// exceção, permitindo recalcular a qualquer momento da temporada (inclusive
    /// com apenas parte das rodadas jogadas). Idempotente: chamadas repetidas com
    /// o mesmo conjunto de confrontos produzem sempre o mesmo resultado, pois uma
    /// nova instância de <see cref="Stats.ClassificacaoCalculator"/> é criada a
    /// cada chamada — nenhum estado mutável é compartilhado entre recálculos.
    /// </summary>
    /// <param name="faseId">Fase cuja classificação será recalculada.</param>
    /// <param name="confrontos">
    /// Confrontos a considerar — apenas os pertencentes a <paramref name="faseId"/>
    /// e com <see cref="StatusConfronto.Encerrado"/> participam do cálculo.
    /// </param>
    public static IReadOnlyDictionary<ClubeParticipanteId, Classificacao> RecalcularClassificacao(
        FaseId faseId,
        IEnumerable<Confronto> confrontos)
    {
        ArgumentNullException.ThrowIfNull(confrontos);

        var calculator = new ClassificacaoCalculator();

        foreach (var confronto in confrontos)
        {
            if (confronto.FaseId != faseId || confronto.Status != StatusConfronto.Encerrado)
            {
                continue;
            }

            // Placar já validado como não-nulo pela invariante de Confronto
            // (Encerrado implica Placar preenchido, ver Confronto.RegistrarResultado).
            var placar = confronto.Placar!.Value;
            var resultado = new MatchResult(
                placarFinal: placar,
                eventos: Array.Empty<EventoDePartida>(),
                motivoEncerramento: MotivoEncerramento.TempoNormal,
                totalTicksExecutados: 0,
                duracaoReal: TimeSpan.Zero);

            calculator.RegistrarResultado(resultado, confronto.MandanteId, confronto.VisitanteId);
        }

        return calculator.Classificacoes;
    }
}
