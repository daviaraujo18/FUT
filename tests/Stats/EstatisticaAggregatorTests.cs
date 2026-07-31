using FutSimulator.Core;
using FutSimulator.MatchEngine;
using FutSimulator.Season;
using FutSimulator.Stats;
using Xunit;

namespace FutSimulator.Tests.Stats;

/// <summary>
/// Testes da Tarefa 6.2 — <c>EstatisticaAggregator</c> deriva
/// <c>EstatisticaJogador</c> e <c>EstatisticaClube</c> exclusivamente do log
/// de <c>EventoDePartida</c> (RF-20, RN-09, NFR-05).
/// </summary>
public class EstatisticaAggregatorTests
{
    private static EventoDePartida CriarEvento(
        TipoEvento tipo,
        long timestamp,
        JogadorId? autorId = null,
        JogadorId? alvoId = null,
        ClubeParticipanteId? clubeId = null,
        string descricao = "Evento",
        Dictionary<string, object>? metadata = null)
    {
        return new EventoDePartida(
            timestampTick: timestamp,
            tipo: tipo,
            autorId: autorId,
            alvoId: alvoId,
            clubeId: clubeId,
            posX: 50,
            posY: 34,
            descricao: descricao,
            metadata: metadata);
    }

    // -----------------------------------------------------------------
    // EstatisticaJogador
    // -----------------------------------------------------------------

    [Fact]
    public void DerivarEstatisticasJogadores_LogComGolsCartoesEFaltas_ProduzEstatisticasEsperadas()
    {
        var artilheiro = JogadorId.New();
        var zagueiro = JogadorId.New();
        var atacanteSofreuFalta = JogadorId.New();

        var eventos = new List<EventoDePartida>
        {
            CriarEvento(TipoEvento.Gol, 1000, autorId: artilheiro),
            CriarEvento(TipoEvento.Gol, 5000, autorId: artilheiro),
            CriarEvento(TipoEvento.CartaoAmarelo, 6000, autorId: zagueiro),
            CriarEvento(TipoEvento.Falta, 6000, autorId: zagueiro, alvoId: atacanteSofreuFalta),
            CriarEvento(TipoEvento.CartaoVermelho, 8000, autorId: zagueiro),
        };

        var estatisticas = EstatisticaAggregator.DerivarEstatisticasJogadores(eventos);

        Assert.Equal(2, estatisticas[artilheiro].Gols);
        Assert.Equal(0, estatisticas[artilheiro].CartoesAmarelos);

        Assert.Equal(1, estatisticas[zagueiro].CartoesAmarelos);
        Assert.Equal(1, estatisticas[zagueiro].CartoesVermelhos);
        Assert.Equal(1, estatisticas[zagueiro].FaltasCometidas);

        Assert.Equal(1, estatisticas[atacanteSofreuFalta].FaltasSofridas);
        Assert.Equal(0, estatisticas[atacanteSofreuFalta].Gols);

        // Sem evento de substituição — minutos jogados assume a duração total (bom senso).
        Assert.Equal(90, estatisticas[artilheiro].MinutosJogados);
        Assert.Equal(90, estatisticas[zagueiro].MinutosJogados);
    }

    [Fact]
    public void DerivarEstatisticasJogadores_JogadorSemParticipacao_NaoAparaceNoResultado()
    {
        var participante = JogadorId.New();
        var jogadorForaDaPartida = JogadorId.New();

        var eventos = new List<EventoDePartida>
        {
            CriarEvento(TipoEvento.Gol, 1000, autorId: participante),
        };

        var estatisticas = EstatisticaAggregator.DerivarEstatisticasJogadores(eventos);

        Assert.True(estatisticas.ContainsKey(participante));
        Assert.False(estatisticas.ContainsKey(jogadorForaDaPartida));
    }

    [Fact]
    public void DerivarEstatisticasJogadores_ComSubstituicao_CalculaMinutosDeQuemSaiEQuemEntra()
    {
        var jogadorSaida = JogadorId.New();
        var jogadorEntrada = JogadorId.New();

        // Substituição no minuto 60 (3.600.000 ms), partida de 90 min.
        var eventos = new List<EventoDePartida>
        {
            CriarEvento(TipoEvento.Falta, 100_000, autorId: jogadorSaida),
            CriarEvento(
                TipoEvento.Substituicao,
                3_600_000,
                alvoId: jogadorSaida,
                descricao: "Substituição",
                metadata: new Dictionary<string, object>
                {
                    ["jogador_entrada"] = jogadorEntrada.Value.ToString(),
                    ["jogador_saida"] = jogadorSaida.Value.ToString(),
                }),
        };

        var estatisticas = EstatisticaAggregator.DerivarEstatisticasJogadores(eventos, duracaoTotalMinutos: 90);

        Assert.Equal(60, estatisticas[jogadorSaida].MinutosJogados);
        Assert.Equal(30, estatisticas[jogadorEntrada].MinutosJogados);
    }

    [Fact]
    public void DerivarEstatisticasJogadores_RodarDuasVezesSobreMesmoLog_EIdempotente()
    {
        var jogador = JogadorId.New();
        var eventos = new List<EventoDePartida>
        {
            CriarEvento(TipoEvento.Gol, 1000, autorId: jogador),
            CriarEvento(TipoEvento.Falta, 2000, autorId: jogador, alvoId: jogador),
        };

        var primeiraExecucao = EstatisticaAggregator.DerivarEstatisticasJogadores(eventos);
        var segundaExecucao = EstatisticaAggregator.DerivarEstatisticasJogadores(eventos);

        Assert.Equal(primeiraExecucao[jogador].Gols, segundaExecucao[jogador].Gols);
        Assert.Equal(primeiraExecucao[jogador].FaltasCometidas, segundaExecucao[jogador].FaltasCometidas);
        Assert.Equal(primeiraExecucao[jogador].FaltasSofridas, segundaExecucao[jogador].FaltasSofridas);
        Assert.Equal(primeiraExecucao[jogador].MinutosJogados, segundaExecucao[jogador].MinutosJogados);
    }

    // -----------------------------------------------------------------
    // EstatisticaClube
    // -----------------------------------------------------------------

    [Fact]
    public void DerivarEstatisticasClubes_LogComGolsFinalizacoesEscanteiosEFaltas_ProduzEstatisticasEsperadas()
    {
        var mandante = ClubeParticipanteId.New();
        var visitante = ClubeParticipanteId.New();

        var eventos = new List<EventoDePartida>
        {
            CriarEvento(TipoEvento.Finalizacao, 1000, clubeId: mandante),
            CriarEvento(TipoEvento.Finalizacao, 1500, clubeId: mandante),
            CriarEvento(TipoEvento.Gol, 2000, clubeId: mandante),
            CriarEvento(TipoEvento.Escanteio, 2500, clubeId: visitante),
            CriarEvento(TipoEvento.Falta, 3000, clubeId: visitante),
            CriarEvento(TipoEvento.Gol, 4000, clubeId: visitante),
        };

        var estatisticas = EstatisticaAggregator.DerivarEstatisticasClubes(eventos);

        Assert.Equal(1, estatisticas[mandante].GolsPro);
        Assert.Equal(1, estatisticas[mandante].GolsContra);
        Assert.Equal(2, estatisticas[mandante].Finalizacoes);

        Assert.Equal(1, estatisticas[visitante].GolsPro);
        Assert.Equal(1, estatisticas[visitante].GolsContra);
        Assert.Equal(1, estatisticas[visitante].Escanteios);
        Assert.Equal(1, estatisticas[visitante].Faltas);
    }

    [Fact]
    public void DerivarEstatisticasClubes_EventosDePosse_DerivaPosseAproximadaPercentualDoTempoDePosse()
    {
        var mandante = ClubeParticipanteId.New();
        var visitante = ClubeParticipanteId.New();

        // Mandante com a posse dos 0ms aos 6000ms (6s); visitante dos 6000ms aos 9000ms (3s).
        var eventos = new List<EventoDePartida>
        {
            CriarEvento(TipoEvento.Posse, 0, clubeId: mandante, descricao: "Posse: Mandante."),
            CriarEvento(TipoEvento.Posse, 6000, clubeId: visitante, descricao: "Posse: Visitante."),
            CriarEvento(TipoEvento.ApitoFinal, 9000, descricao: "Fim de jogo."),
        };

        var estatisticas = EstatisticaAggregator.DerivarEstatisticasClubes(eventos);

        Assert.Equal(6000, estatisticas[mandante].PosseTicksAcumulados);
        Assert.Equal(3000, estatisticas[visitante].PosseTicksAcumulados);
        Assert.Equal(200.0 / 3.0, estatisticas[mandante].PosseAproximadaPercentual, precision: 2);
        Assert.Equal(100.0 / 3.0, estatisticas[visitante].PosseAproximadaPercentual, precision: 2);
    }

    [Fact]
    public void DerivarEstatisticasClubes_RodarDuasVezesSobreMesmoLog_EIdempotente()
    {
        var clubeA = ClubeParticipanteId.New();
        var clubeB = ClubeParticipanteId.New();
        var eventos = new List<EventoDePartida>
        {
            CriarEvento(TipoEvento.Gol, 1000, clubeId: clubeA),
            CriarEvento(TipoEvento.Falta, 2000, clubeId: clubeB),
            CriarEvento(TipoEvento.Posse, 3000, clubeId: clubeA, descricao: "Posse: Mandante."),
            CriarEvento(TipoEvento.Posse, 5000, clubeId: clubeB, descricao: "Posse: Visitante."),
        };

        var primeiraExecucao = EstatisticaAggregator.DerivarEstatisticasClubes(eventos);
        var segundaExecucao = EstatisticaAggregator.DerivarEstatisticasClubes(eventos);

        Assert.Equal(primeiraExecucao[clubeA].GolsPro, segundaExecucao[clubeA].GolsPro);
        Assert.Equal(primeiraExecucao[clubeA].GolsContra, segundaExecucao[clubeA].GolsContra);
        Assert.Equal(primeiraExecucao[clubeB].Faltas, segundaExecucao[clubeB].Faltas);
        Assert.Equal(primeiraExecucao[clubeA].PosseAproximadaPercentual, segundaExecucao[clubeA].PosseAproximadaPercentual);
    }

    [Fact]
    public void Subscribe_EventosPublicadosNoEventBus_AcumulaEstatisticasSomenteLeitura()
    {
        var eventBus = new InProcessEventBus();
        var jogador = JogadorId.New();
        var aggregator = new EstatisticaAggregator();

        aggregator.Subscribe(eventBus);

        eventBus.Publish(CriarEvento(TipoEvento.Gol, 1000, autorId: jogador));
        eventBus.Publish(CriarEvento(TipoEvento.Gol, 2000, autorId: jogador));

        Assert.Equal(2, aggregator.EstatisticasJogadores[jogador].Gols);

        aggregator.Unsubscribe(eventBus);
    }
}
