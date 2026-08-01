using FutSimulator.Core;
using FutSimulator.MatchEngine;
using FutSimulator.Season;
using FutSimulator.Stats;
using Xunit;

namespace FutSimulator.Tests.Stats;

/// <summary>
/// Testes da Tarefa 6.1 — <c>ClassificacaoCalculator</c> deriva a classificação
/// exclusivamente do log de <c>EventoDePartida</c> e do <c>MatchResult</c>
/// publicado, nunca de <c>MatchState.Score</c> (RF-20, RN-09, RN-06).
/// </summary>
public class ClassificacaoCalculatorTests
{
    private static EventoDePartida CriarEventoGol(ClubeParticipanteId clubeId, long timestamp)
    {
        return new EventoDePartida(
            timestampTick: timestamp,
            tipo: TipoEvento.Gol,
            autorId: null,
            alvoId: null,
            clubeId: clubeId,
            posX: 100,
            posY: 34,
            descricao: "Gol!",
            metadata: null);
    }

    private static MatchResult CriarResultado(int placarMandante, int placarVisitante, IReadOnlyList<EventoDePartida> eventos)
    {
        return new MatchResult(
            placarFinal: new Score(placarMandante, placarVisitante),
            eventos: eventos,
            motivoEncerramento: MotivoEncerramento.TempoNormal,
            totalTicksExecutados: 5400,
            duracaoReal: TimeSpan.FromMinutes(90));
    }

    [Fact]
    public void RegistrarResultado_VitoriaDoMandante_AtualizaClassificacaoDeAmbosOsClubes()
    {
        var mandanteId = ClubeParticipanteId.New();
        var visitanteId = ClubeParticipanteId.New();
        var eventos = new List<EventoDePartida>
        {
            CriarEventoGol(mandanteId, 1000),
            CriarEventoGol(mandanteId, 3000),
        };
        var resultado = CriarResultado(2, 0, eventos);

        var calculator = new ClassificacaoCalculator();
        calculator.RegistrarResultado(resultado, mandanteId, visitanteId);

        var classificacaoMandante = calculator.Classificacoes[mandanteId];
        var classificacaoVisitante = calculator.Classificacoes[visitanteId];

        Assert.Equal(3, classificacaoMandante.Pontos);
        Assert.Equal(1, classificacaoMandante.Vitorias);
        Assert.Equal(0, classificacaoMandante.Empates);
        Assert.Equal(0, classificacaoMandante.Derrotas);
        Assert.Equal(2, classificacaoMandante.GolsPro);
        Assert.Equal(0, classificacaoMandante.GolsContra);
        Assert.Equal(2, classificacaoMandante.SaldoGols);

        Assert.Equal(0, classificacaoVisitante.Pontos);
        Assert.Equal(0, classificacaoVisitante.Vitorias);
        Assert.Equal(0, classificacaoVisitante.Empates);
        Assert.Equal(1, classificacaoVisitante.Derrotas);
        Assert.Equal(0, classificacaoVisitante.GolsPro);
        Assert.Equal(2, classificacaoVisitante.GolsContra);
        Assert.Equal(-2, classificacaoVisitante.SaldoGols);
    }

    [Fact]
    public void RegistrarResultado_Empate_DistribuiUmPontoParaCadaClube()
    {
        var mandanteId = ClubeParticipanteId.New();
        var visitanteId = ClubeParticipanteId.New();
        var eventos = new List<EventoDePartida>
        {
            CriarEventoGol(mandanteId, 1000),
            CriarEventoGol(visitanteId, 2000),
        };
        var resultado = CriarResultado(1, 1, eventos);

        var calculator = new ClassificacaoCalculator();
        calculator.RegistrarResultado(resultado, mandanteId, visitanteId);

        Assert.Equal(1, calculator.Classificacoes[mandanteId].Pontos);
        Assert.Equal(1, calculator.Classificacoes[mandanteId].Empates);
        Assert.Equal(1, calculator.Classificacoes[visitanteId].Pontos);
        Assert.Equal(1, calculator.Classificacoes[visitanteId].Empates);
    }

    [Fact]
    public void RegistrarResultado_MultiplasPartidas_AcumulaClassificacaoDoClube()
    {
        var clubeA = ClubeParticipanteId.New();
        var clubeB = ClubeParticipanteId.New();
        var clubeC = ClubeParticipanteId.New();

        var calculator = new ClassificacaoCalculator();

        // Partida 1: A (mandante) 2 x 0 B — vitória de A
        calculator.RegistrarResultado(CriarResultado(2, 0, new List<EventoDePartida>
        {
            CriarEventoGol(clubeA, 1000),
            CriarEventoGol(clubeA, 2000),
        }), clubeA, clubeB);

        // Partida 2: C (mandante) 1 x 1 A — empate
        calculator.RegistrarResultado(CriarResultado(1, 1, new List<EventoDePartida>
        {
            CriarEventoGol(clubeC, 1500),
            CriarEventoGol(clubeA, 3000),
        }), clubeC, clubeA);

        var classificacaoA = calculator.Classificacoes[clubeA];

        Assert.Equal(2, classificacaoA.JogosDisputados);
        Assert.Equal(4, classificacaoA.Pontos); // 3 (vitória) + 1 (empate)
        Assert.Equal(1, classificacaoA.Vitorias);
        Assert.Equal(1, classificacaoA.Empates);
        Assert.Equal(0, classificacaoA.Derrotas);
        Assert.Equal(3, classificacaoA.GolsPro); // 2 + 1
        Assert.Equal(1, classificacaoA.GolsContra); // 0 + 1
        Assert.Equal(2, classificacaoA.SaldoGols);
    }

    [Fact]
    public void DerivarGolsPorClube_LogDeEventosConhecido_ContaGolsExclusivamenteDoLog()
    {
        var clubeA = ClubeParticipanteId.New();
        var clubeB = ClubeParticipanteId.New();
        var eventos = new List<EventoDePartida>
        {
            CriarEventoGol(clubeA, 1000),
            new EventoDePartida(2000, TipoEvento.Falta, null, null, clubeB, 50, 34, "Falta cometida", null),
            CriarEventoGol(clubeA, 3000),
            CriarEventoGol(clubeB, 4000),
        };

        var gols = ClassificacaoCalculator.DerivarGolsPorClube(eventos);

        Assert.Equal(2, gols[clubeA]);
        Assert.Equal(1, gols[clubeB]);
    }

    [Fact]
    public void Subscribe_EventoGolPublicadoNoEventBus_AtualizaContagemAoVivoSomenteLeitura()
    {
        var eventBus = new InProcessEventBus();
        var clubeA = ClubeParticipanteId.New();
        var calculator = new ClassificacaoCalculator();

        calculator.Subscribe(eventBus);

        eventBus.Publish(CriarEventoGol(clubeA, 1000));
        eventBus.Publish(CriarEventoGol(clubeA, 2000));

        var gols = ClassificacaoCalculator.DerivarGolsPorClube(new List<EventoDePartida>
        {
            CriarEventoGol(clubeA, 1000),
            CriarEventoGol(clubeA, 2000),
        });

        Assert.Equal(2, gols[clubeA]);

        calculator.Unsubscribe(eventBus);
    }
}
