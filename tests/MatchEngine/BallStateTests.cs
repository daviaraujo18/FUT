using FutSimulator.Core;
using FutSimulator.MatchEngine;
using Xunit;

namespace FutSimulator.Tests.MatchEngine;

public class BallStateTests
{
    [Fact]
    public void Criar_DeveInicializarComValoresCorretos()
    {
        var ultimoToque = JogadorId.From("jogador1");
        var ball = new BallState(
            X: 50, Y: 34,
            VelocidadeX: 2.5, VelocidadeY: 1.0,
            ComBola: true,
            UltimoToque: ultimoToque);

        Assert.Equal(50, ball.X);
        Assert.Equal(34, ball.Y);
        Assert.Equal(2.5, ball.VelocidadeX);
        Assert.Equal(1.0, ball.VelocidadeY);
        Assert.True(ball.ComBola);
        Assert.Equal(ultimoToque, ball.UltimoToque);
    }

    [Fact]
    public void Criar_Padrao_CentroCampoParada()
    {
        var ball = new BallState(50, 34, 0, 0, false, null);

        Assert.Equal(50, ball.X);
        Assert.Equal(34, ball.Y);
        Assert.Equal(0, ball.VelocidadeX);
        Assert.Equal(0, ball.VelocidadeY);
        Assert.False(ball.ComBola);
        Assert.Null(ball.UltimoToque);
    }

    [Fact]
    public void DeveSerReadonlyRecordStruct()
    {
        var ball1 = new BallState(10, 20, 1, 2, false, null);
        var ball2 = new BallState(10, 20, 1, 2, false, null);

        // Readonly record struct → comparação por valor
        Assert.Equal(ball1, ball2);
    }

    [Fact]
    public void With_DeveRetornarNovaInstancia()
    {
        var ball = new BallState(50, 34, 0, 0, false, null);
        var ballMovida = ball with { X = 55, Y = 30 };

        Assert.Equal(50, ball.X);  // original não muda
        Assert.Equal(55, ballMovida.X);
        Assert.Equal(30, ballMovida.Y);
    }
}
