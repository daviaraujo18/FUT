using FutSimulator.Season;

namespace FutSimulator.Stats;

/// <summary>
/// Linha de classificação de um clube participante, imutável.
/// Derivada exclusivamente do log de <c>EventoDePartida</c> e do
/// <c>MatchResult</c> publicado ao final de cada partida (RF-20, RN-09) —
/// nunca lê o <c>MatchState</c> interno da Match Engine.
/// </summary>
public readonly record struct Classificacao
{
    public ClubeParticipanteId ClubeId { get; }
    public int Pontos { get; }
    public int Vitorias { get; }
    public int Empates { get; }
    public int Derrotas { get; }
    public int GolsPro { get; }
    public int GolsContra { get; }

    /// <summary>Saldo de gols (gols pró - gols contra).</summary>
    public int SaldoGols => GolsPro - GolsContra;

    /// <summary>Total de jogos disputados (V + E + D).</summary>
    public int JogosDisputados => Vitorias + Empates + Derrotas;

    public Classificacao(
        ClubeParticipanteId clubeId,
        int pontos = 0,
        int vitorias = 0,
        int empates = 0,
        int derrotas = 0,
        int golsPro = 0,
        int golsContra = 0)
    {
        if (pontos < 0)
            throw new ArgumentOutOfRangeException(nameof(pontos), "Pontos não pode ser negativo.");
        if (vitorias < 0)
            throw new ArgumentOutOfRangeException(nameof(vitorias), "Vitorias não pode ser negativo.");
        if (empates < 0)
            throw new ArgumentOutOfRangeException(nameof(empates), "Empates não pode ser negativo.");
        if (derrotas < 0)
            throw new ArgumentOutOfRangeException(nameof(derrotas), "Derrotas não pode ser negativo.");
        if (golsPro < 0)
            throw new ArgumentOutOfRangeException(nameof(golsPro), "GolsPro não pode ser negativo.");
        if (golsContra < 0)
            throw new ArgumentOutOfRangeException(nameof(golsContra), "GolsContra não pode ser negativo.");

        ClubeId = clubeId;
        Pontos = pontos;
        Vitorias = vitorias;
        Empates = empates;
        Derrotas = derrotas;
        GolsPro = golsPro;
        GolsContra = golsContra;
    }

    /// <summary>
    /// Cria uma nova <see cref="Classificacao"/> zerada para o clube informado.
    /// </summary>
    public static Classificacao Inicial(ClubeParticipanteId clubeId) => new(clubeId);

    /// <summary>
    /// Retorna uma nova instância desta classificação com o resultado de mais
    /// uma partida aplicado (3 pontos por vitória, 1 por empate, 0 por derrota —
    /// RN padrão de pontos corridos do futebol brasileiro).
    /// </summary>
    /// <param name="golsPro">Gols marcados pelo clube nesta partida.</param>
    /// <param name="golsContra">Gols sofridos pelo clube nesta partida.</param>
    public Classificacao RegistrarPartida(int golsPro, int golsContra)
    {
        if (golsPro < 0)
            throw new ArgumentOutOfRangeException(nameof(golsPro), "GolsPro não pode ser negativo.");
        if (golsContra < 0)
            throw new ArgumentOutOfRangeException(nameof(golsContra), "GolsContra não pode ser negativo.");

        if (golsPro > golsContra)
        {
            return new Classificacao(
                ClubeId,
                Pontos + 3,
                Vitorias + 1,
                Empates,
                Derrotas,
                GolsPro + golsPro,
                GolsContra + golsContra);
        }

        if (golsPro == golsContra)
        {
            return new Classificacao(
                ClubeId,
                Pontos + 1,
                Vitorias,
                Empates + 1,
                Derrotas,
                GolsPro + golsPro,
                GolsContra + golsContra);
        }

        return new Classificacao(
            ClubeId,
            Pontos,
            Vitorias,
            Empates,
            Derrotas + 1,
            GolsPro + golsPro,
            GolsContra + golsContra);
    }
}
