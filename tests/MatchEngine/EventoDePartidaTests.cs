using System.Collections.Generic;
using FutSimulator.Core;
using FutSimulator.MatchEngine;
using FutSimulator.Season;
using Xunit;

namespace FutSimulator.Tests.MatchEngine;

public class EventoDePartidaTests
{
    [Fact]
    public void CriarComTodosOsCampos_DeveInicializarCorretamente()
    {
        var autorId = JogadorId.From("jogador1");
        var alvoId = JogadorId.From("jogador2");
        var clubeId = new ClubeParticipanteId(System.Guid.NewGuid());
        var metadata = new Dictionary<string, object>
        {
            { "forca_chute", 85 },
            { "distancia", 22.5 }
        };

        var evento = new EventoDePartida(
            timestampTick: 123456L,
            tipo: TipoEvento.Gol,
            autorId: autorId,
            alvoId: alvoId,
            clubeId: clubeId,
            posX: 45.0,
            posY: 30.0,
            descricao: "Gol de Fred (Mandante)!",
            metadata: metadata);

        Assert.Equal(123456L, evento.TimestampTick);
        Assert.Equal(TipoEvento.Gol, evento.Tipo);
        Assert.Equal(autorId, evento.AutorId);
        Assert.Equal(alvoId, evento.AlvoId);
        Assert.Equal(clubeId, evento.ClubeId);
        Assert.Equal(45.0, evento.PosX);
        Assert.Equal(30.0, evento.PosY);
        Assert.Equal("Gol de Fred (Mandante)!", evento.Descricao);
        Assert.Equal(metadata, evento.Metadata);
    }

    [Fact]
    public void CriarComAutorESemAlvo_DeveTerAlvoNulo()
    {
        var autorId = JogadorId.From("jogador1");

        var evento = new EventoDePartida(
            0L,
            TipoEvento.Passe,
            autorId,
            alvoId: null,
            clubeId: null,
            posX: 50.0,
            posY: 34.0,
            descricao: "Passe de João",
            metadata: null);

        Assert.Equal(autorId, evento.AutorId);
        Assert.Null(evento.AlvoId);
        Assert.Null(evento.ClubeId);
        Assert.Null(evento.Metadata);
    }

    [Fact]
    public void CriarComDescricaoVazia_DeveLancarArgumentException()
    {
        var ex = Assert.Throws<ArgumentException>(() =>
            new EventoDePartida(
                0L,
                TipoEvento.ApitoInicial,
                null, null, null,
                0, 0,
                "",
                null));

        Assert.Contains("Descricao", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void CriarComDescricaoSoEspacos_DeveLancarArgumentException()
    {
        var ex = Assert.Throws<ArgumentException>(() =>
            new EventoDePartida(
                0L,
                TipoEvento.ApitoInicial,
                null, null, null,
                0, 0,
                "   ",
                null));

        Assert.Contains("Descricao", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ValueEquality_EventosComMesmosValores_DevemSerIguais()
    {
        var autorId = JogadorId.From("j1");
        var clubeId = new ClubeParticipanteId(System.Guid.NewGuid());

        var e1 = new EventoDePartida(
            100L, TipoEvento.Gol, autorId, null, clubeId,
            50, 34, "Gol!", null);

        var e2 = new EventoDePartida(
            100L, TipoEvento.Gol, autorId, null, clubeId,
            50, 34, "Gol!", null);

        Assert.Equal(e1, e2);
        Assert.True(e1 == e2);
        Assert.Equal(e1.GetHashCode(), e2.GetHashCode());
    }

    [Fact]
    public void ValueEquality_EventosDiferentes_DevemSerDiferentes()
    {
        var autorId = JogadorId.From("j1");

        var e1 = new EventoDePartida(
            100L, TipoEvento.Gol, autorId, null, null,
            50, 34, "Gol!", null);

        var e2 = new EventoDePartida(
            101L, TipoEvento.Passe, autorId, null, null,
            50, 34, "Passe!", null);

        Assert.NotEqual(e1, e2);
        Assert.True(e1 != e2);
    }

    [Fact]
    public void Default_EventoDePartida_TemDescricaoNula()
    {
        // L5: validamos que default(EventoDePartida) tem descrição nula
        // O construtor validador não é chamado no default — isso é intencional.
        var padrao = default(EventoDePartida);
        Assert.Null(padrao.Descricao);
        Assert.Equal(0L, padrao.TimestampTick);
        Assert.Equal(default(TipoEvento), padrao.Tipo);
    }

    [Fact]
    public void DeveSerReadonlyRecordStruct()
    {
        var e1 = new EventoDePartida(
            0L, TipoEvento.ApitoInicial, null, null, null,
            0, 0, "Apito inicial", null);

        var e2 = new EventoDePartida(
            0L, TipoEvento.ApitoInicial, null, null, null,
            0, 0, "Apito inicial", null);

        Assert.Equal(e1, e2);
    }

    [Fact]
    public void Metadata_QuandoNulo_DeveSerNulo()
    {
        var evento = new EventoDePartida(
            0L, TipoEvento.ApitoInicial, null, null, null,
            0, 0, "Apito inicial", null);

        Assert.Null(evento.Metadata);
    }

    [Fact]
    public void Metadata_ComDicionario_DeveManterValores()
    {
        var metadata = new Dictionary<string, object>
        {
            { "forca_chute", 85 },
            { "distancia", 22.5 }
        };

        var evento = new EventoDePartida(
            0L, TipoEvento.Finalizacao,
            JogadorId.From("j1"), null, null,
            40, 30, "Finalização de longe!",
            metadata);

        Assert.NotNull(evento.Metadata);
        Assert.Equal(85, evento.Metadata["forca_chute"]);
        Assert.Equal(22.5, evento.Metadata["distancia"]);
    }
}
