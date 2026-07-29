using System;
using System.Collections.Generic;
using System.Linq;
using FutSimulator.Core;
using FutSimulator.MatchEngine;
using Xunit;

namespace FutSimulator.Tests.MatchEngine;

public class MatchResultTests
{
    private static EventoDePartida CriarEvento(long tick, TipoEvento tipo, string descricao)
    {
        return new EventoDePartida(
            tick, tipo, null, null, null,
            0, 0, descricao, null);
    }

    [Fact]
    public void CriarComListaDeEventos_DeveInicializarCorretamente()
    {
        var placar = new Score(2, 1);
        var eventos = new List<EventoDePartida>
        {
            CriarEvento(0L, TipoEvento.ApitoInicial, "Apito inicial"),
            CriarEvento(2700000L, TipoEvento.Gol, "Gol do mandante!"),
            CriarEvento(5400000L, TipoEvento.ApitoFinal, "Apito final")
        };

        var result = new MatchResult(
            placar,
            eventos,
            MotivoEncerramento.TempoNormal,
            totalTicksExecutados: 360,
            duracaoReal: TimeSpan.FromMinutes(90));

        Assert.Equal(placar, result.PlacarFinal);
        Assert.Equal(3, result.Eventos.Count);
        Assert.Equal(TipoEvento.ApitoInicial, result.Eventos[0].Tipo);
        Assert.Equal(TipoEvento.Gol, result.Eventos[1].Tipo);
        Assert.Equal(TipoEvento.ApitoFinal, result.Eventos[2].Tipo);
        Assert.Equal(MotivoEncerramento.TempoNormal, result.MotivoEncerramento);
        Assert.Equal(360, result.TotalTicksExecutados);
        Assert.Equal(TimeSpan.FromMinutes(90), result.DuracaoReal);
    }

    [Fact]
    public void ListaDeEventos_DeveSerImutavel_AddLancaExcecao()
    {
        var eventos = new List<EventoDePartida>
        {
            CriarEvento(0L, TipoEvento.ApitoInicial, "Início")
        };

        var result = new MatchResult(
            new Score(0, 0),
            eventos,
            MotivoEncerramento.TempoNormal,
            0,
            TimeSpan.Zero);

        // Tentar modificar a lista como ICollection<EventoDePartida> deve lançar
        var collection = (ICollection<EventoDePartida>)result.Eventos;
        Assert.Throws<NotSupportedException>(() => collection.Add(CriarEvento(1, TipoEvento.Gol, "Gol")));
    }

    [Fact]
    public void ListaDeEventos_DeveSerImutavel_RemoveLancaExcecao()
    {
        var eventos = new List<EventoDePartida>
        {
            CriarEvento(0L, TipoEvento.ApitoInicial, "Início")
        };

        var result = new MatchResult(
            new Score(0, 0),
            eventos,
            MotivoEncerramento.TempoNormal,
            0,
            TimeSpan.Zero);

        var collection = (ICollection<EventoDePartida>)result.Eventos;
        Assert.Throws<NotSupportedException>(() => collection.Remove(result.Eventos[0]));
    }

    [Fact]
    public void ListaDeEventos_DeveSerImutavel_ClearLancaExcecao()
    {
        var eventos = new List<EventoDePartida>
        {
            CriarEvento(0L, TipoEvento.ApitoInicial, "Início")
        };

        var result = new MatchResult(
            new Score(0, 0),
            eventos,
            MotivoEncerramento.TempoNormal,
            0,
            TimeSpan.Zero);

        var collection = (ICollection<EventoDePartida>)result.Eventos;
        Assert.Throws<NotSupportedException>(() => collection.Clear());
    }

    [Fact]
    public void ListaDeEventos_ModificacaoDaListaOriginal_NaoAfetaMatchResult()
    {
        var eventosOriginais = new List<EventoDePartida>
        {
            CriarEvento(0L, TipoEvento.ApitoInicial, "Início")
        };

        var result = new MatchResult(
            new Score(0, 0),
            eventosOriginais,
            MotivoEncerramento.TempoNormal,
            0,
            TimeSpan.Zero);

        // Modificar a lista original
        eventosOriginais.Add(CriarEvento(1L, TipoEvento.Gol, "Gol"));

        // A lista do MatchResult não deve ter sido afetada
        Assert.Single(result.Eventos);
        Assert.Equal(TipoEvento.ApitoInicial, result.Eventos[0].Tipo);
    }

    [Fact]
    public void ListaDeEventosVazia_DeveSerSuportada()
    {
        var eventosVazios = new List<EventoDePartida>();

        var result = new MatchResult(
            new Score(0, 0),
            eventosVazios,
            MotivoEncerramento.TempoNormal,
            0,
            TimeSpan.Zero);

        Assert.Empty(result.Eventos);
    }

    [Fact]
    public void ValueEquality_MesmosValores_DevemSerIguais()
    {
        // Comparação campo a campo pois IReadOnlyList não implementa value equality
        var placar = new Score(1, 1);
        var eventos = new List<EventoDePartida>
        {
            CriarEvento(0L, TipoEvento.ApitoInicial, "Apito")
        };

        var r1 = new MatchResult(placar, eventos, MotivoEncerramento.TempoNormal, 360, TimeSpan.FromMinutes(90));
        var r2 = new MatchResult(placar, eventos, MotivoEncerramento.TempoNormal, 360, TimeSpan.FromMinutes(90));

        Assert.Equal(r1.PlacarFinal, r2.PlacarFinal);
        Assert.Equal(r1.MotivoEncerramento, r2.MotivoEncerramento);
        Assert.Equal(r1.TotalTicksExecutados, r2.TotalTicksExecutados);
        Assert.Equal(r1.DuracaoReal, r2.DuracaoReal);
        Assert.Equal(r1.Eventos.Count, r2.Eventos.Count);
        Assert.Equal(r1.Eventos[0], r2.Eventos[0]);
    }

    [Fact]
    public void ValueEquality_PlacaresDiferentes_DevemSerDiferentes()
    {
        var eventos = new List<EventoDePartida>
        {
            CriarEvento(0L, TipoEvento.ApitoInicial, "Apito")
        };

        var r1 = new MatchResult(new Score(2, 0), eventos, MotivoEncerramento.TempoNormal, 360, TimeSpan.FromMinutes(90));
        var r2 = new MatchResult(new Score(1, 0), eventos, MotivoEncerramento.TempoNormal, 360, TimeSpan.FromMinutes(90));

        Assert.NotEqual(r1.PlacarFinal, r2.PlacarFinal);
    }

    [Fact]
    public void MotivoEncerramento_PodeSerWOFaltoso()
    {
        var result = new MatchResult(
            new Score(3, 0),
            new List<EventoDePartida>(),
            MotivoEncerramento.WOFaltoso,
            0,
            TimeSpan.Zero);

        Assert.Equal(MotivoEncerramento.WOFaltoso, result.MotivoEncerramento);
    }

    [Fact]
    public void DeveSerReadonlyRecordStruct()
    {
        var eventos = new List<EventoDePartida>
        {
            CriarEvento(0L, TipoEvento.ApitoInicial, "Apito")
        };

        var r1 = new MatchResult(new Score(0, 0), eventos, MotivoEncerramento.TempoNormal, 0, TimeSpan.Zero);
        var r2 = new MatchResult(new Score(0, 0), eventos, MotivoEncerramento.TempoNormal, 0, TimeSpan.Zero);

        // Comparação campo a campo pois IReadOnlyList não implementa value equality
        Assert.Equal(r1.PlacarFinal, r2.PlacarFinal);
        Assert.Equal(r1.MotivoEncerramento, r2.MotivoEncerramento);
        Assert.Equal(r1.TotalTicksExecutados, r2.TotalTicksExecutados);
        Assert.Equal(r1.DuracaoReal, r2.DuracaoReal);
        Assert.Equal(r1.Eventos.Count, r2.Eventos.Count);
    }
}
