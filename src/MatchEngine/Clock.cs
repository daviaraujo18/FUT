namespace FutSimulator.MatchEngine;

/// <summary>
/// Relógio imutável da partida. Controla tempo decorrido, acréscimos e
/// transição entre primeiro e segundo tempo.
/// </summary>
public readonly record struct Clock
{
    /// <summary>Tempo total de jogo sem acréscimos (5400s = 2 × 45min).</summary>
    public int TempoTotalSegundos { get; }

    /// <summary>Tempo decorrido no tempo corrente (reseta no intervalo).</summary>
    public int TempoDecorridoSegundos { get; }

    /// <summary>Tempo real acumulado incluindo acréscimos de ambos os tempos (nunca reseta).</summary>
    public int TempoRealSegundos { get; }

    /// <summary>Acréscimos concedidos pela arbitragem no tempo corrente.</summary>
    public int AcrescimosSegundos { get; }

    /// <summary><c>true</c> enquanto estivermos no primeiro tempo.</summary>
    public bool PrimeiroTempo { get; }

    /// <summary><c>true</c> quando a partida é oficialmente encerrada.</summary>
    public bool PartidaEncerrada { get; }

    /// <summary>Construtor público — partida sempre começa não encerrada.</summary>
    public Clock(int tempoTotalSegundos, int tempoDecorridoSegundos, int acrescimosSegundos, bool primeiroTempo)
    {
        TempoTotalSegundos = tempoTotalSegundos;
        TempoDecorridoSegundos = tempoDecorridoSegundos;
        TempoRealSegundos = tempoDecorridoSegundos;
        AcrescimosSegundos = acrescimosSegundos;
        PrimeiroTempo = primeiroTempo;
        PartidaEncerrada = false;
    }

    /// <summary>Construtor interno usado por <see cref="AvancarTick"/>.</summary>
    internal Clock(
        int tempoTotalSegundos,
        int tempoDecorridoSegundos,
        int tempoRealSegundos,
        int acrescimosSegundos,
        bool primeiroTempo,
        bool partidaEncerrada)
    {
        TempoTotalSegundos = tempoTotalSegundos;
        TempoDecorridoSegundos = tempoDecorridoSegundos;
        TempoRealSegundos = tempoRealSegundos;
        AcrescimosSegundos = acrescimosSegundos;
        PrimeiroTempo = primeiroTempo;
        PartidaEncerrada = partidaEncerrada;
    }

    /// <summary>
    /// Avança o relógio em <paramref name="segundos"/>.
    /// Se o tempo ultrapassa os limites do tempo corrente (incluindo acréscimos),
    /// faz a transição: 1º tempo → 2º tempo, ou 2º tempo → partida encerrada.
    /// </summary>
    public Clock AvancarTick(int segundos)
    {
        if (PartidaEncerrada)
            return this;

        if (segundos < 0)
            throw new ArgumentOutOfRangeException(nameof(segundos), "Segundos não pode ser negativo.");

        int novoTempoDecorrido = TempoDecorridoSegundos + segundos;
        int novoTempoReal = TempoRealSegundos + segundos;
        bool novoPrimeiroTempo = PrimeiroTempo;
        bool encerrada = false;

        int metade = TempoTotalSegundos / 2; // 2700

        if (PrimeiroTempo)
        {
            int primeiroTempoMax = metade + AcrescimosSegundos;
            if (novoTempoDecorrido >= primeiroTempoMax)
            {
                // Fim do primeiro tempo: inicia o segundo às 2700
                novoTempoDecorrido = metade;
                novoPrimeiroTempo = false;
            }
        }
        else
        {
            int segundoTempoMax = TempoTotalSegundos + AcrescimosSegundos;
            if (novoTempoDecorrido >= segundoTempoMax)
            {
                novoTempoDecorrido = segundoTempoMax;
                encerrada = true;
            }
        }

        return new Clock(TempoTotalSegundos, novoTempoDecorrido, novoTempoReal, AcrescimosSegundos, novoPrimeiroTempo, encerrada);
    }
}
