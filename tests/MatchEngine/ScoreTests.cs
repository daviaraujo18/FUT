using FutSimulator.MatchEngine;
using Xunit;

namespace FutSimulator.Tests.MatchEngine;

public class ScoreTests
{
    [Fact]
    public void ScoreInicial_DeveSerZeroAZero()
    {
        var score = new Score(0, 0);
        Assert.Equal(0, score.Mandante);
        Assert.Equal(0, score.Visitante);
    }

    [Fact]
    public void IncrementarMandante_DeveRetornarNovaInstancia()
    {
        var score = new Score(0, 0);
        var novoScore = score.IncrementarMandante();

        // original não é mutado
        Assert.Equal(0, score.Mandante);

        // nova instância reflete o incremento
        Assert.Equal(1, novoScore.Mandante);
        Assert.Equal(0, novoScore.Visitante);
    }

    [Fact]
    public void IncrementarVisitante_DeveRetornarNovaInstancia()
    {
        var score = new Score(1, 2);
        var novoScore = score.IncrementarVisitante();

        Assert.Equal(2, score.Visitante);
        Assert.Equal(1, novoScore.Mandante);
        Assert.Equal(3, novoScore.Visitante);
    }

    [Fact]
    public void IncrementarMultiplos_DeveAcumularCorretamente()
    {
        var score = new Score(0, 0);

        score = score.IncrementarMandante(); // 1x0
        score = score.IncrementarMandante(); // 2x0
        score = score.IncrementarVisitante(); // 2x1

        Assert.Equal(2, score.Mandante);
        Assert.Equal(1, score.Visitante);
    }

    [Fact]
    public void DeveSerReadonlyRecordStruct()
    {
        var s1 = new Score(1, 2);
        var s2 = new Score(1, 2);

        Assert.Equal(s1, s2);
    }
}
