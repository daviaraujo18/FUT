using FutSimulator.Core;
using FutSimulator.MatchEngine;
using Xunit;

namespace FutSimulator.Tests.MatchEngine;

public class PlayerStateTests
{
    [Fact]
    public void CriarComIdValido_DeveInicializarCorretamente()
    {
        var id = JogadorId.From("jogador1");
        var player = new PlayerState(
            id,
            x: 50, y: 34,
            velocidade: 5.0,
            direcao: 1.2,
            fadiga: 30,
            emCampo: true,
            suspenso: false);

        Assert.Equal(id, player.Id);
        Assert.Equal(50, player.X);
        Assert.Equal(34, player.Y);
        Assert.Equal(5.0, player.Velocidade);
        Assert.Equal(1.2, player.Direcao);
        Assert.Equal(30, player.Fadiga);
        Assert.True(player.EmCampo);
        Assert.False(player.Suspenso);
    }

    [Fact]
    public void CriarComIdDefault_DeveLancarArgumentException()
    {
        var ex = Assert.Throws<ArgumentException>(() =>
            new PlayerState(default, 50, 34, 5, 0, 0, true, false));

        Assert.Contains("JogadorId", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Fadiga_DeveSerLimitadaEntre0E100()
    {
        var id = JogadorId.From("jogador1");

        var abaixo = new PlayerState(id, 50, 34, 0, 0, -10, true, false);
        var acima = new PlayerState(id, 50, 34, 0, 0, 150, true, false);
        var normal = new PlayerState(id, 50, 34, 0, 0, 50, true, false);

        Assert.Equal(0, abaixo.Fadiga);
        Assert.Equal(100, acima.Fadiga);
        Assert.Equal(50, normal.Fadiga);
    }

    [Fact]
    public void Default_PlayerState_TemIdDefault()
    {
        // L5: validamos que default(PlayerState) tem Id inválido.
        // O construtor validador não é chamado no default — isso é intencional.
        // O consumo deve sempre usar o construtor explícito.
        var padrao = default(PlayerState);
        Assert.Equal(default(JogadorId), padrao.Id);
    }

    [Fact]
    public void DeveSerReadonlyRecordStruct()
    {
        var id = JogadorId.From("j1");
        var p1 = new PlayerState(id, 10, 20, 5, 0, 0, true, false);
        var p2 = new PlayerState(id, 10, 20, 5, 0, 0, true, false);

        Assert.Equal(p1, p2);
    }
}
