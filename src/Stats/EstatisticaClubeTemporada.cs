using FutSimulator.MatchEngine;
using FutSimulator.Season;

namespace FutSimulator.Stats;

/// <summary>
/// Estatísticas coletivas de um clube participante ao longo de uma temporada
/// inteira, imutável (Tarefa 9.3, RF-08): gols pró/contra totais, saldo de
/// gols, finalizações, escanteios, faltas e posse média — derivadas
/// exclusivamente do log agregado de <c>EventoDePartida</c> de toda a
/// temporada via <see cref="EstatisticaAggregator.DerivarEstatisticasClubes"/>
/// (RN-09, RN-30) — além do aproveitamento (percentual de pontos conquistados
/// sobre pontos possíveis) derivado da <see cref="Classificacao"/> do
/// Brasileirão já existente (Sprint 7). Nunca lê <c>MatchState</c> (RN-06).
/// </summary>
/// <remarks>
/// <para>
/// <see cref="Derivar"/> é uma função pura e idempotente: dado o mesmo log
/// completo de eventos, produz sempre o mesmo resultado (RN-09, RN-30). A
/// segmentação por <c>MatchId</c> (ADR-009/L15 — gols contra e posse são
/// calculados por partida) e a soma entre partidas são 100% delegadas a
/// <see cref="EstatisticaAggregator.DerivarEstatisticasClubes"/> — nenhuma
/// lógica de agregação é reimplementada aqui.
/// </para>
/// <para>
/// O aproveitamento é derivado da <see cref="Classificacao"/> fornecida
/// (normalmente a classificação final do Brasileirão, exposta por
/// <c>ClassificacaoFase.Classificacoes</c>): o cálculo de pontos nunca é
/// duplicado — <see cref="Pontos"/> e <see cref="JogosDisputados"/> são lidos
/// diretamente da classificação e apenas o percentual é derivado aqui
/// (<c>Pontos / (JogosDisputados × 3)</c>). Clube sem entrada na
/// classificação fornecida, ou com zero jogos disputados, tem
/// <see cref="AproveitamentoPercentual"/> igual a 0 — nunca divisão por zero.
/// </para>
/// </remarks>
public readonly record struct EstatisticaClubeTemporada
{
    public ClubeParticipanteId ClubeId { get; }

    public int GolsPro { get; }

    public int GolsContra { get; }

    /// <summary>Saldo de gols da temporada (gols pró - gols contra).</summary>
    public int SaldoGols => GolsPro - GolsContra;

    public int Finalizacoes { get; }

    public int Escanteios { get; }

    public int Faltas { get; }

    /// <summary>
    /// Posse média aproximada da temporada em percentual (0-100), derivada da
    /// posse aproximada agregada de <see cref="EstatisticaClube.PosseAproximadaPercentual"/>
    /// sobre o log completo da temporada.
    /// </summary>
    public double PosseMediaPercentual { get; }

    /// <summary>
    /// Pontos conquistados no Brasileirão, lidos diretamente da
    /// <see cref="Classificacao"/> fornecida — nunca recalculados aqui.
    /// </summary>
    public int Pontos { get; }

    /// <summary>
    /// Jogos disputados no Brasileirão, lidos diretamente da
    /// <see cref="Classificacao"/> fornecida.
    /// </summary>
    public int JogosDisputados { get; }

    /// <summary>
    /// Aproveitamento em percentual (0-100): pontos conquistados sobre pontos
    /// possíveis (jogos disputados × 3). Zero quando o clube não tem entrada
    /// na classificação fornecida ou disputou zero jogos.
    /// </summary>
    public double AproveitamentoPercentual { get; }

    public EstatisticaClubeTemporada(
        ClubeParticipanteId clubeId,
        int golsPro = 0,
        int golsContra = 0,
        int finalizacoes = 0,
        int escanteios = 0,
        int faltas = 0,
        double posseMediaPercentual = 0,
        int pontos = 0,
        int jogosDisputados = 0,
        double aproveitamentoPercentual = 0)
    {
        if (golsPro < 0)
            throw new ArgumentOutOfRangeException(nameof(golsPro), "GolsPro não pode ser negativo.");
        if (golsContra < 0)
            throw new ArgumentOutOfRangeException(nameof(golsContra), "GolsContra não pode ser negativo.");
        if (finalizacoes < 0)
            throw new ArgumentOutOfRangeException(nameof(finalizacoes), "Finalizacoes não pode ser negativo.");
        if (escanteios < 0)
            throw new ArgumentOutOfRangeException(nameof(escanteios), "Escanteios não pode ser negativo.");
        if (faltas < 0)
            throw new ArgumentOutOfRangeException(nameof(faltas), "Faltas não pode ser negativo.");
        if (posseMediaPercentual is < 0 or > 100)
            throw new ArgumentOutOfRangeException(nameof(posseMediaPercentual), "PosseMediaPercentual deve estar entre 0 e 100.");
        if (pontos < 0)
            throw new ArgumentOutOfRangeException(nameof(pontos), "Pontos não pode ser negativo.");
        if (jogosDisputados < 0)
            throw new ArgumentOutOfRangeException(nameof(jogosDisputados), "JogosDisputados não pode ser negativo.");
        if (aproveitamentoPercentual is < 0 or > 100)
            throw new ArgumentOutOfRangeException(nameof(aproveitamentoPercentual), "AproveitamentoPercentual deve estar entre 0 e 100.");

        ClubeId = clubeId;
        GolsPro = golsPro;
        GolsContra = golsContra;
        Finalizacoes = finalizacoes;
        Escanteios = escanteios;
        Faltas = faltas;
        PosseMediaPercentual = posseMediaPercentual;
        Pontos = pontos;
        JogosDisputados = jogosDisputados;
        AproveitamentoPercentual = aproveitamentoPercentual;
    }

    /// <summary>
    /// Deriva as estatísticas coletivas de temporada de todos os clubes que
    /// aparecem (via <c>EventoDePartida.ClubeId</c>) em ao menos um evento do
    /// log completo da temporada — clube sem participação não aparece (sem
    /// estatísticas fantasmas, mesmo padrão de <see cref="EstatisticaClube"/>).
    /// Reaproveita 100% de
    /// <see cref="EstatisticaAggregator.DerivarEstatisticasClubes"/>, que
    /// internamente segmenta o log por <c>MatchId</c> (ADR-009/L15) e soma
    /// entre partidas — nenhuma agregação é reimplementada aqui (RN-09).
    /// </summary>
    /// <param name="eventos">Log completo de <c>EventoDePartida</c> da temporada inteira.</param>
    /// <param name="classificacaoBrasileirao">
    /// Classificação do Brasileirão (tipicamente
    /// <c>ClassificacaoFase.Classificacoes</c>, Sprint 7) usada apenas para
    /// enriquecer o resultado com <see cref="Pontos"/>,
    /// <see cref="JogosDisputados"/> e <see cref="AproveitamentoPercentual"/>
    /// dos clubes presentes no log. Quando nula, o aproveitamento fica zerado.
    /// </param>
    /// <exception cref="ArgumentNullException">Quando <paramref name="eventos"/> é nulo.</exception>
    public static IReadOnlyDictionary<ClubeParticipanteId, EstatisticaClubeTemporada> Derivar(
        IReadOnlyList<EventoDePartida> eventos,
        IReadOnlyDictionary<ClubeParticipanteId, Classificacao>? classificacaoBrasileirao = null)
    {
        ArgumentNullException.ThrowIfNull(eventos);

        var porClube = EstatisticaAggregator.DerivarEstatisticasClubes(eventos);
        var resultado = new Dictionary<ClubeParticipanteId, EstatisticaClubeTemporada>();

        foreach (var (clubeId, estatistica) in porClube)
        {
            resultado[clubeId] = new EstatisticaClubeTemporada(
                clubeId,
                golsPro: estatistica.GolsPro,
                golsContra: estatistica.GolsContra,
                finalizacoes: estatistica.Finalizacoes,
                escanteios: estatistica.Escanteios,
                faltas: estatistica.Faltas,
                posseMediaPercentual: estatistica.PosseAproximadaPercentual);
        }

        if (classificacaoBrasileirao is not null)
        {
            foreach (var (clubeId, classificacao) in classificacaoBrasileirao)
            {
                if (resultado.TryGetValue(clubeId, out var existente))
                {
                    resultado[clubeId] = existente.ComAproveitamento(classificacao);
                }
            }
        }

        return resultado;
    }

    /// <summary>
    /// Retorna uma nova instância com <see cref="Pontos"/>,
    /// <see cref="JogosDisputados"/> e <see cref="AproveitamentoPercentual"/>
    /// derivados da <see cref="Classificacao"/> fornecida (normalmente a do
    /// Brasileirão — Sprint 7). O cálculo de pontos não é duplicado:
    /// pontos/jogos são lidos diretamente da classificação; apenas o
    /// percentual é derivado aqui (<c>Pontos / (JogosDisputados × 3)</c>).
    /// </summary>
    /// <param name="classificacao">Classificação do mesmo clube desta estatística.</param>
    /// <exception cref="ArgumentException">
    /// Quando <paramref name="classificacao"/> pertence a outro clube.
    /// </exception>
    public EstatisticaClubeTemporada ComAproveitamento(Classificacao classificacao)
    {
        if (classificacao.ClubeId != ClubeId)
        {
            throw new ArgumentException(
                $"Classificação pertence ao clube {classificacao.ClubeId.Value}, não a este ({ClubeId.Value}).",
                nameof(classificacao));
        }

        double aproveitamento = 0;
        if (classificacao.JogosDisputados > 0)
        {
            aproveitamento = classificacao.Pontos * 100.0 / (classificacao.JogosDisputados * 3);
        }

        return new EstatisticaClubeTemporada(
            ClubeId,
            GolsPro,
            GolsContra,
            Finalizacoes,
            Escanteios,
            Faltas,
            PosseMediaPercentual,
            classificacao.Pontos,
            classificacao.JogosDisputados,
            aproveitamento);
    }
}
