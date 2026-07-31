using FutSimulator.Season;

namespace FutSimulator.Stats;

/// <summary>
/// Estatísticas coletivas de um clube participante em uma partida, imutável.
/// Derivada exclusivamente do log de <c>EventoDePartida</c> (RF-20, RN-09) —
/// nunca lê <c>MatchState</c> interno da Match Engine.
/// </summary>
/// <remarks>
/// A posse aproximada é derivada do intervalo de tempo entre eventos
/// <c>TipoEvento.Posse</c> consecutivos (nunca do estado bruto da bola),
/// conforme critério de aceite da Tarefa 6.2.
/// </remarks>
public readonly record struct EstatisticaClube
{
    public ClubeParticipanteId ClubeId { get; }
    public int GolsPro { get; }
    public int GolsContra { get; }
    public int Finalizacoes { get; }
    public int Escanteios { get; }
    public int Faltas { get; }

    /// <summary>Ticks acumulados (ms) em que este clube esteve com a posse, entre eventos <c>Posse</c>.</summary>
    public long PosseTicksAcumulados { get; }

    /// <summary>Posse aproximada em percentual (0-100), calculada em relação ao total de ticks de posse do jogo.</summary>
    public double PosseAproximadaPercentual { get; }

    public EstatisticaClube(
        ClubeParticipanteId clubeId,
        int golsPro = 0,
        int golsContra = 0,
        int finalizacoes = 0,
        int escanteios = 0,
        int faltas = 0,
        long posseTicksAcumulados = 0,
        double posseAproximadaPercentual = 0)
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
        if (posseTicksAcumulados < 0)
            throw new ArgumentOutOfRangeException(nameof(posseTicksAcumulados), "PosseTicksAcumulados não pode ser negativo.");
        if (posseAproximadaPercentual is < 0 or > 100)
            throw new ArgumentOutOfRangeException(nameof(posseAproximadaPercentual), "PosseAproximadaPercentual deve estar entre 0 e 100.");

        ClubeId = clubeId;
        GolsPro = golsPro;
        GolsContra = golsContra;
        Finalizacoes = finalizacoes;
        Escanteios = escanteios;
        Faltas = faltas;
        PosseTicksAcumulados = posseTicksAcumulados;
        PosseAproximadaPercentual = posseAproximadaPercentual;
    }

    /// <summary>Cria uma <see cref="EstatisticaClube"/> zerada para o clube informado.</summary>
    public static EstatisticaClube Inicial(ClubeParticipanteId clubeId) => new(clubeId);

    public EstatisticaClube RegistrarGolPro() =>
        new(ClubeId, GolsPro + 1, GolsContra, Finalizacoes, Escanteios, Faltas, PosseTicksAcumulados, PosseAproximadaPercentual);

    public EstatisticaClube RegistrarGolContra() =>
        new(ClubeId, GolsPro, GolsContra + 1, Finalizacoes, Escanteios, Faltas, PosseTicksAcumulados, PosseAproximadaPercentual);

    public EstatisticaClube RegistrarFinalizacao() =>
        new(ClubeId, GolsPro, GolsContra, Finalizacoes + 1, Escanteios, Faltas, PosseTicksAcumulados, PosseAproximadaPercentual);

    public EstatisticaClube RegistrarEscanteio() =>
        new(ClubeId, GolsPro, GolsContra, Finalizacoes, Escanteios + 1, Faltas, PosseTicksAcumulados, PosseAproximadaPercentual);

    public EstatisticaClube RegistrarFalta() =>
        new(ClubeId, GolsPro, GolsContra, Finalizacoes, Escanteios, Faltas + 1, PosseTicksAcumulados, PosseAproximadaPercentual);

    /// <summary>Retorna uma cópia com o total de gols sofridos definido explicitamente.</summary>
    public EstatisticaClube ComGolsContra(int golsContra)
    {
        if (golsContra < 0)
            throw new ArgumentOutOfRangeException(nameof(golsContra), "GolsContra não pode ser negativo.");

        return new(ClubeId, GolsPro, golsContra, Finalizacoes, Escanteios, Faltas, PosseTicksAcumulados, PosseAproximadaPercentual);
    }

    public EstatisticaClube AcumularPosse(long ticks)
    {
        if (ticks < 0)
            throw new ArgumentOutOfRangeException(nameof(ticks), "Ticks não pode ser negativo.");

        return new(ClubeId, GolsPro, GolsContra, Finalizacoes, Escanteios, Faltas, PosseTicksAcumulados + ticks, PosseAproximadaPercentual);
    }

    /// <summary>Retorna uma cópia com o percentual de posse aproximada já calculado.</summary>
    public EstatisticaClube ComPosseAproximadaPercentual(double percentual)
    {
        if (percentual is < 0 or > 100)
            throw new ArgumentOutOfRangeException(nameof(percentual), "Percentual deve estar entre 0 e 100.");

        return new(ClubeId, GolsPro, GolsContra, Finalizacoes, Escanteios, Faltas, PosseTicksAcumulados, percentual);
    }
}
