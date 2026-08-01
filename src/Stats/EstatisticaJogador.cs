using FutSimulator.Core;

namespace FutSimulator.Stats;

/// <summary>
/// Estatísticas individuais de um jogador em uma partida, imutável.
/// Derivada exclusivamente do log de <c>EventoDePartida</c> publicado pela
/// Match Engine (RF-20, RN-09) — nunca lê <c>MatchState</c>/<c>PlayerState</c>
/// internos.
/// </summary>
/// <remarks>
/// <c>Assistencias</c> permanece sempre zerada nesta sprint: o log de eventos
/// ainda não carrega um vínculo explícito entre o <c>Passe</c> que originou a
/// jogada e o <c>Gol</c> resultante (o campo <c>AlvoId</c> do evento de passe
/// não é preenchido pela Match Engine até a Sprint 5/6). Quando esse vínculo
/// existir no log, esta agregação poderá ser estendida sem quebrar
/// compatibilidade (RF-20, NFR-05).
/// </remarks>
public readonly record struct EstatisticaJogador
{
    public JogadorId JogadorId { get; }
    public int Gols { get; }
    public int Assistencias { get; }
    public int CartoesAmarelos { get; }
    public int CartoesVermelhos { get; }
    public int FaltasCometidas { get; }
    public int FaltasSofridas { get; }

    /// <summary>
    /// Minutos jogados na partida. Na ausência de eventos de substituição
    /// completos (funcionalidade plena a partir da Sprint 10), assume-se a
    /// duração total da partida para qualquer jogador que tenha participado
    /// (bom senso explícito da Tarefa 6.2).
    /// </summary>
    public int MinutosJogados { get; }

    public EstatisticaJogador(
        JogadorId jogadorId,
        int gols = 0,
        int assistencias = 0,
        int cartoesAmarelos = 0,
        int cartoesVermelhos = 0,
        int faltasCometidas = 0,
        int faltasSofridas = 0,
        int minutosJogados = 0)
    {
        if (gols < 0)
            throw new ArgumentOutOfRangeException(nameof(gols), "Gols não pode ser negativo.");
        if (assistencias < 0)
            throw new ArgumentOutOfRangeException(nameof(assistencias), "Assistencias não pode ser negativo.");
        if (cartoesAmarelos < 0)
            throw new ArgumentOutOfRangeException(nameof(cartoesAmarelos), "CartoesAmarelos não pode ser negativo.");
        if (cartoesVermelhos < 0)
            throw new ArgumentOutOfRangeException(nameof(cartoesVermelhos), "CartoesVermelhos não pode ser negativo.");
        if (faltasCometidas < 0)
            throw new ArgumentOutOfRangeException(nameof(faltasCometidas), "FaltasCometidas não pode ser negativo.");
        if (faltasSofridas < 0)
            throw new ArgumentOutOfRangeException(nameof(faltasSofridas), "FaltasSofridas não pode ser negativo.");
        if (minutosJogados < 0)
            throw new ArgumentOutOfRangeException(nameof(minutosJogados), "MinutosJogados não pode ser negativo.");

        JogadorId = jogadorId;
        Gols = gols;
        Assistencias = assistencias;
        CartoesAmarelos = cartoesAmarelos;
        CartoesVermelhos = cartoesVermelhos;
        FaltasCometidas = faltasCometidas;
        FaltasSofridas = faltasSofridas;
        MinutosJogados = minutosJogados;
    }

    /// <summary>Cria uma <see cref="EstatisticaJogador"/> zerada para o jogador informado.</summary>
    public static EstatisticaJogador Inicial(JogadorId jogadorId) => new(jogadorId);

    public EstatisticaJogador RegistrarGol() =>
        new(JogadorId, Gols + 1, Assistencias, CartoesAmarelos, CartoesVermelhos, FaltasCometidas, FaltasSofridas, MinutosJogados);

    public EstatisticaJogador RegistrarAssistencia() =>
        new(JogadorId, Gols, Assistencias + 1, CartoesAmarelos, CartoesVermelhos, FaltasCometidas, FaltasSofridas, MinutosJogados);

    public EstatisticaJogador RegistrarCartaoAmarelo() =>
        new(JogadorId, Gols, Assistencias, CartoesAmarelos + 1, CartoesVermelhos, FaltasCometidas, FaltasSofridas, MinutosJogados);

    public EstatisticaJogador RegistrarCartaoVermelho() =>
        new(JogadorId, Gols, Assistencias, CartoesAmarelos, CartoesVermelhos + 1, FaltasCometidas, FaltasSofridas, MinutosJogados);

    public EstatisticaJogador RegistrarFaltaCometida() =>
        new(JogadorId, Gols, Assistencias, CartoesAmarelos, CartoesVermelhos, FaltasCometidas + 1, FaltasSofridas, MinutosJogados);

    public EstatisticaJogador RegistrarFaltaSofrida() =>
        new(JogadorId, Gols, Assistencias, CartoesAmarelos, CartoesVermelhos, FaltasCometidas, FaltasSofridas + 1, MinutosJogados);

    /// <summary>Retorna uma cópia com os minutos jogados definidos explicitamente.</summary>
    public EstatisticaJogador ComMinutosJogados(int minutos)
    {
        if (minutos < 0)
            throw new ArgumentOutOfRangeException(nameof(minutos), "Minutos não pode ser negativo.");

        return new(JogadorId, Gols, Assistencias, CartoesAmarelos, CartoesVermelhos, FaltasCometidas, FaltasSofridas, minutos);
    }
}
