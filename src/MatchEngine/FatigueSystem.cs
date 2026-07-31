using System;
using System.Collections.Generic;
using FutSimulator.Core;

namespace FutSimulator.MatchEngine;

/// <summary>
/// Sistema de fadiga intra-partida (RN-13).
/// Acumula fadiga a cada tick com base na ação executada, na intensidade do
/// esforço e na distância percorrida no tick. A fadiga <b>nunca</b> diminui
/// durante a partida (nem no intervalo, nem entre tempos, nem na prorrogação —
/// zero recuperação intra-partida) e é limitada a [0, 100].
/// </summary>
internal sealed class FatigueSystem
{
    private const int FadigaMaxima = 100;

    private readonly IRandomEngine _random;

    // Posição anterior por jogador (índice = índice no MatchState), usada para
    // medir a distância percorrida entre ticks consecutivos.
    private readonly double[] _ultimaPosX = new double[22];
    private readonly double[] _ultimaPosY = new double[22];
    private readonly bool[] _posicaoRegistrada = new bool[22];

    // Detecta a troca de lados (intervalo / fim do 1º período da prorrogação):
    // as posições são espelhadas (X = 100 - X) e não representam corrida real.
    private bool _clockInicializado;
    private bool _primeiroTempo;

    public FatigueSystem(IRandomEngine random)
    {
        _random = random ?? throw new ArgumentNullException(nameof(random));
    }

    /// <summary>
    /// Acumula fadiga de todos os jogadores em campo no tick corrente.
    /// </summary>
    /// <param name="state">Estado mutável da partida.</param>
    /// <param name="decisoesTick">
    /// Decisões do tick, <b>index-alinhadas</b> com <c>state.Jogadores</c>
    /// (um item por índice; jogadores fora de campo/suspensos podem usar um
    /// placeholder e são ignorados).
    /// </param>
    public void AtualizarFadiga(MatchState state, IList<DecisaoJogador> decisoesTick)
    {
        if (state is null)
            throw new ArgumentNullException(nameof(state));
        if (decisoesTick is null)
            throw new ArgumentNullException(nameof(decisoesTick));

        // Troca de lados: descarta as posições anteriores (espelhamento X).
        if (_clockInicializado && _primeiroTempo != state.Relogio.PrimeiroTempo)
            Array.Clear(_posicaoRegistrada);

        _primeiroTempo = state.Relogio.PrimeiroTempo;
        _clockInicializado = true;

        for (int i = 0; i < state.Jogadores.Length; i++)
        {
            var jogador = state.Jogadores[i];

            if (!jogador.EmCampo || jogador.Suspenso)
            {
                _posicaoRegistrada[i] = false;
                continue;
            }

            double distancia = CalcularDistanciaPercorrida(i, jogador.X, jogador.Y);

            var decisao = i < decisoesTick.Count ? decisoesTick[i] : default;
            int incremento = CalcularIncremento(decisao.Acao, decisao.Intensidade, distancia);

            if (incremento <= 0)
                continue;

            state.Jogadores[i] = jogador with
            {
                Fadiga = Math.Min(FadigaMaxima, jogador.Fadiga + incremento)
            };
        }
    }

    /// <summary>
    /// Mede a distância euclidiana percorrida no tick e atualiza a posição
    /// registrada para o próximo tick.
    /// </summary>
    private double CalcularDistanciaPercorrida(int indice, double x, double y)
    {
        double distancia = _posicaoRegistrada[indice]
            ? Math.Sqrt(
                (x - _ultimaPosX[indice]) * (x - _ultimaPosX[indice]) +
                (y - _ultimaPosY[indice]) * (y - _ultimaPosY[indice]))
            : 0.0;

        _ultimaPosX[indice] = x;
        _ultimaPosY[indice] = y;
        _posicaoRegistrada[indice] = true;

        return distancia;
    }

    /// <summary>
    /// Calcula o incremento de fadiga do tick:
    /// <c>incrementoFadiga = f(acao, distanciaPercorrida, intensidade)</c>.
    /// Sempre &gt;= 0 — a fadiga nunca diminui (RN-13).
    /// </summary>
    private int CalcularIncremento(TipoAcao acao, double intensidade, double distancia)
    {
        // Ações de alta intensidade (Conduzir, Desarmar, Finalizar): +3 a +5
        // Média intensidade (Passe, Cruzar, Marcar): +1 a +2
        // Baixa intensidade (OcuparEspaco, CobrirLinhaPasse, Virar): 0 a +1
        int incrementoAcao = ClassificarAcao(acao) switch
        {
            IntensidadeAcao.Alta => _random.NextInt(3, 6),
            IntensidadeAcao.Media => _random.NextInt(1, 3),
            _ => _random.NextInt(0, 2)
        };

        // Intensidade do esforço (0.0-1.0) modula o incremento da ação.
        incrementoAcao = (int)Math.Round(incrementoAcao * intensidade);

        // Distância percorrida no tick: +1 ponto a cada 10 unidades.
        int incrementoDistancia = (int)(distancia / 10.0);

        return incrementoAcao + incrementoDistancia;
    }

    private static IntensidadeAcao ClassificarAcao(TipoAcao acao) => acao switch
    {
        TipoAcao.Conduzir or TipoAcao.Desarmar or TipoAcao.Finalizar => IntensidadeAcao.Alta,
        TipoAcao.Passe or TipoAcao.Cruzar or TipoAcao.Marcar
            or TipoAcao.MoverBola or TipoAcao.Recuar or TipoAcao.Cortar
            or TipoAcao.BaterEscanteio or TipoAcao.BaterFalta
            or TipoAcao.SairGol or TipoAcao.ReporBola => IntensidadeAcao.Media,
        _ => IntensidadeAcao.Baixa
    };

    private enum IntensidadeAcao { Baixa, Media, Alta }
}
