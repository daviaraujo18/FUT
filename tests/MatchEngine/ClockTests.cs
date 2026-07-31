using FutSimulator.MatchEngine;
using Xunit;

namespace FutSimulator.Tests.MatchEngine;

public class ClockTests
{
    [Fact]
    public void ClockInicial_DeveEstarNoPrimeiroTempo()
    {
        var clock = new Clock(5400, 0, 0, primeiroTempo: true);

        Assert.Equal(5400, clock.TempoTotalSegundos);
        Assert.Equal(0, clock.TempoDecorridoSegundos);
        Assert.Equal(0, clock.AcrescimosSegundos);
        Assert.True(clock.PrimeiroTempo);
        Assert.False(clock.PartidaEncerrada);
    }

    [Fact]
    public void AvancarTick_DeveIncrementarTempo()
    {
        var clock = new Clock(5400, 0, 0, primeiroTempo: true);
        var novoClock = clock.AvancarTick(15);

        Assert.Equal(15, novoClock.TempoDecorridoSegundos);
        Assert.True(novoClock.PrimeiroTempo);
        Assert.False(novoClock.PartidaEncerrada);
    }

    [Fact]
    public void AvancarTick_NaoDeveMutarInstanciaOriginal()
    {
        var clock = new Clock(5400, 0, 0, primeiroTempo: true);
        var _ = clock.AvancarTick(15);

        Assert.Equal(0, clock.TempoDecorridoSegundos);
    }

    [Fact]
    public void AvancarTick_TransicaoParaSegundoTempo_DeveTrocarPrimeiroTempo()
    {
        // 15 segundos antes do fim do 1º tempo (sem acréscimos → max = 2700)
        var clock = new Clock(5400, 2685, 0, primeiroTempo: true);
        var novoClock = clock.AvancarTick(30); // 2685+30 = 2715 ≥ 2700

        Assert.Equal(2700, novoClock.TempoDecorridoSegundos); // início do 2º tempo
        Assert.False(novoClock.PrimeiroTempo);
        Assert.False(novoClock.PartidaEncerrada);
    }

    [Fact]
    public void AvancarTick_EncerramentoPartida_DeveMarcarPartidaEncerrada()
    {
        // 15 segundos antes do fim do 2º tempo (sem acréscimos → max = 5400)
        var clock = new Clock(5400, 5385, 0, primeiroTempo: false);
        var novoClock = clock.AvancarTick(30); // 5385+30 = 5415 ≥ 5400

        Assert.Equal(5400, novoClock.TempoDecorridoSegundos);
        Assert.False(novoClock.PrimeiroTempo);
        Assert.True(novoClock.PartidaEncerrada);
    }

    [Fact]
    public void AvancarTick_ComAcrescimos_DeveRespeitarLimite()
    {
        // 1º tempo com 120s de acréscimos (max = 2700+120 = 2820)
        var clock = new Clock(5400, 2690, 120, primeiroTempo: true);
        var novoClock = clock.AvancarTick(20); // 2690+20 = 2710 ≤ 2820 → ainda 1º tempo

        Assert.Equal(2710, novoClock.TempoDecorridoSegundos);
        Assert.True(novoClock.PrimeiroTempo);
    }

    [Fact]
    public void AvancarTick_AcrescimosExcedidos_DeveEncerrarPrimeiroTempo()
    {
        // 1º tempo com 120s de acréscimos: max = 2820, estamos em 2810
        var clock = new Clock(5400, 2810, 120, primeiroTempo: true);
        var novoClock = clock.AvancarTick(20); // 2830 > 2820 → fim do 1º tempo

        Assert.Equal(2700, novoClock.TempoDecorridoSegundos); // início do 2º
        Assert.False(novoClock.PrimeiroTempo);
    }

    [Fact]
    public void AvancarTick_PartidaEncerrada_NaoDeveAlterar()
    {
        // Avança até o fim da partida para obter um clock encerrado
        var clock = new Clock(5400, 0, 0, primeiroTempo: true);
        clock = clock.AvancarTick(2700); // fim do 1º tempo → início do 2º
        clock = clock.AvancarTick(2700); // fim do 2º tempo → partida encerrada

        Assert.True(clock.PartidaEncerrada);
        Assert.Equal(5400, clock.TempoDecorridoSegundos);

        // Novo tick não deve alterar um clock já encerrado
        var aindaEncerrado = clock.AvancarTick(15);
        Assert.True(aindaEncerrado.PartidaEncerrada);
        Assert.Equal(5400, aindaEncerrado.TempoDecorridoSegundos);
    }

    [Fact]
    public void DeveSerReadonlyRecordStruct()
    {
        var c1 = new Clock(5400, 100, 0, true);
        var c2 = new Clock(5400, 100, 0, true);

        Assert.Equal(c1, c2);
    }

    // ---------------------------------------------------------------
    // N-04: TempoRealSegundos acumula sem reset no intervalo
    // ---------------------------------------------------------------

    [Fact]
    public void AvancarTick_TempoRealSegundos_NuncaResetaNoIntervalo()
    {
        // Avança até o fim do 1º tempo + acréscimos
        var clock = new Clock(5400, 0, 0, primeiroTempo: true);
        clock = clock.AvancarTick(2700); // vai para 2700 (fim do 1º tempo, início do 2º)

        // TempoDecorridoSegundos resetou para 2700 no intervalo
        Assert.Equal(2700, clock.TempoDecorridoSegundos);

        // TempoRealSegundos NÃO deve ter resetado — acumulou todos os ticks
        Assert.Equal(2700, clock.TempoRealSegundos);
    }

    [Fact]
    public void AvancarTick_TempoRealSegundos_IncluiAcrescimos()
    {
        var clock = new Clock(5400, 0, 120, primeiroTempo: true); // 120s de acréscimos
        clock = clock.AvancarTick(2820); // 0+2820 = 2820 >= 2700+120 → transição

        // TempoDecorridoSegundos resetou para 2700
        Assert.Equal(2700, clock.TempoDecorridoSegundos);

        // TempoRealSegundos NÃO resetou: 2820
        Assert.Equal(2820, clock.TempoRealSegundos);
    }

    [Fact]
    public void AvancarTick_TempoRealSegundos_PartidaCompleta()
    {
        var clock = new Clock(5400, 0, 0, primeiroTempo: true);
        clock = clock.AvancarTick(2700); // fim 1º tempo, início 2º
        clock = clock.AvancarTick(2700); // fim 2º tempo (encerrada)

        // TempoRealSegundos: 2700 + 2700 = 5400
        Assert.Equal(5400, clock.TempoRealSegundos);
        Assert.Equal(5400, clock.TempoDecorridoSegundos);
        Assert.True(clock.PartidaEncerrada);
    }

    [Fact]
    public void AvancarTick_TempoRealSegundos_NaoResetaQuandoAcrescimosUsados()
    {
        // 1º tempo com 120s de acréscimos → max = 2700+120 = 2820
        var clock = new Clock(5400, 0, 120, primeiroTempo: true);
        // Avança 2820 ticks de uma vez, cruzando a transição
        clock = clock.AvancarTick(2820);
        // TempoDecorridoSegundos resetou para 2700, mas TempoRealSegundos NÃO
        Assert.Equal(2700, clock.TempoDecorridoSegundos);
        Assert.Equal(2820, clock.TempoRealSegundos);
    }
}
