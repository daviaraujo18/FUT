using FutSimulator.Core;
using FutSimulator.MatchEngine;
using FutSimulator.Stats;
using Xunit;

namespace FutSimulator.Tests.Stats;

/// <summary>
/// Testes da Tarefa 9.2 — <c>SeasonRankingJogadores</c> deriva, a partir do
/// log agregado de <c>EventoDePartida</c> de toda a temporada, os rankings
/// finais de artilharia, assistências, cartões e minutos jogados (RF-08,
/// RN-09, RN-30).
/// </summary>
public class SeasonRankingJogadoresTests
{
    private static EventoDePartida CriarEvento(
        TipoEvento tipo,
        long timestamp,
        JogadorId? autorId = null,
        JogadorId? alvoId = null,
        ulong matchId = 0)
    {
        return new EventoDePartida(
            timestampTick: timestamp,
            tipo: tipo,
            autorId: autorId,
            alvoId: alvoId,
            clubeId: null,
            posX: 50,
            posY: 34,
            descricao: "Evento",
            metadata: null,
            matchId: matchId);
    }

    [Fact]
    public void Derivar_RankingArtilharia_BateComSomaManualDeGolsPorJogador()
    {
        var jogadorA = new JogadorId(Guid.Parse("00000000-0000-0000-0000-000000000001"));
        var jogadorB = new JogadorId(Guid.Parse("00000000-0000-0000-0000-000000000002"));
        var jogadorC = new JogadorId(Guid.Parse("00000000-0000-0000-0000-000000000003"));

        var eventos = new List<EventoDePartida>
        {
            // Partida 1 (matchId 1): A marca 2, B marca 1.
            CriarEvento(TipoEvento.Gol, 100, autorId: jogadorA, matchId: 1),
            CriarEvento(TipoEvento.Gol, 200, autorId: jogadorA, matchId: 1),
            CriarEvento(TipoEvento.Gol, 300, autorId: jogadorB, matchId: 1),
            // Partida 2 (matchId 2): A marca mais 1 (total 3), C marca 1.
            CriarEvento(TipoEvento.Gol, 100, autorId: jogadorA, matchId: 2),
            CriarEvento(TipoEvento.Gol, 200, autorId: jogadorC, matchId: 2),
        };

        var ranking = SeasonRankingJogadores.Derivar(eventos);

        Assert.Equal(3, ranking.RankingArtilharia.Count);
        Assert.Equal(jogadorA, ranking.RankingArtilharia[0].JogadorId);
        Assert.Equal(3, ranking.RankingArtilharia[0].Valor);
        Assert.Equal(1, ranking.RankingArtilharia[1].Valor);
        Assert.Equal(1, ranking.RankingArtilharia[2].Valor);
    }

    [Fact]
    public void Derivar_EmpateDeGols_ResolveDeterministicamentePorJogadorIdAscendente()
    {
        var jogadorMaior = new JogadorId(Guid.Parse("ffffffff-0000-0000-0000-000000000001"));
        var jogadorMenor = new JogadorId(Guid.Parse("00000000-0000-0000-0000-000000000001"));

        var eventos = new List<EventoDePartida>
        {
            CriarEvento(TipoEvento.Gol, 100, autorId: jogadorMaior, matchId: 1),
            CriarEvento(TipoEvento.Gol, 200, autorId: jogadorMenor, matchId: 1),
        };

        var ranking = SeasonRankingJogadores.Derivar(eventos);

        Assert.Equal(2, ranking.RankingArtilharia.Count);
        // Ambos com 1 gol — empate resolvido por JogadorId ascendente, não
        // pela ordem de inserção (jogadorMaior foi inserido primeiro).
        Assert.Equal(jogadorMenor, ranking.RankingArtilharia[0].JogadorId);
        Assert.Equal(jogadorMaior, ranking.RankingArtilharia[1].JogadorId);
    }

    [Fact]
    public void Derivar_JogadorSemNenhumaParticipacao_NaoApareceEmNenhumRanking()
    {
        var jogadorComGol = new JogadorId(Guid.NewGuid());
        var jogadorSemParticipacao = new JogadorId(Guid.NewGuid());

        var eventos = new List<EventoDePartida>
        {
            CriarEvento(TipoEvento.Gol, 100, autorId: jogadorComGol, matchId: 1),
        };

        var ranking = SeasonRankingJogadores.Derivar(eventos);

        Assert.DoesNotContain(ranking.RankingArtilharia, e => e.JogadorId == jogadorSemParticipacao);
        Assert.DoesNotContain(ranking.RankingCartoesAmarelos, e => e.JogadorId == jogadorSemParticipacao);
        Assert.DoesNotContain(ranking.RankingCartoesVermelhos, e => e.JogadorId == jogadorSemParticipacao);
        Assert.DoesNotContain(ranking.RankingMinutosJogados, e => e.JogadorId == jogadorSemParticipacao);
        Assert.DoesNotContain(ranking.RankingAssistencias, e => e.JogadorId == jogadorSemParticipacao);
    }

    [Fact]
    public void Derivar_RankingAssistencias_SempreVazio_LimitacaoConhecidaDaMatchEngine()
    {
        var jogador = new JogadorId(Guid.NewGuid());

        var eventos = new List<EventoDePartida>
        {
            CriarEvento(TipoEvento.Gol, 100, autorId: jogador, matchId: 1),
            CriarEvento(TipoEvento.Passe, 50, autorId: jogador, matchId: 1),
        };

        var ranking = SeasonRankingJogadores.Derivar(eventos);

        Assert.Empty(ranking.RankingAssistencias);
    }

    [Fact]
    public void Derivar_RankingCartoes_OrdenaCorretamenteAmarelosEVermelhos()
    {
        var jogadorA = new JogadorId(Guid.Parse("00000000-0000-0000-0000-00000000000a"));
        var jogadorB = new JogadorId(Guid.Parse("00000000-0000-0000-0000-00000000000b"));

        var eventos = new List<EventoDePartida>
        {
            CriarEvento(TipoEvento.CartaoAmarelo, 100, autorId: jogadorA, matchId: 1),
            CriarEvento(TipoEvento.CartaoAmarelo, 200, autorId: jogadorA, matchId: 1),
            CriarEvento(TipoEvento.CartaoAmarelo, 300, autorId: jogadorB, matchId: 1),
            CriarEvento(TipoEvento.CartaoVermelho, 400, autorId: jogadorB, matchId: 1),
        };

        var ranking = SeasonRankingJogadores.Derivar(eventos);

        Assert.Equal(2, ranking.RankingCartoesAmarelos.Count);
        Assert.Equal(jogadorA, ranking.RankingCartoesAmarelos[0].JogadorId);
        Assert.Equal(2, ranking.RankingCartoesAmarelos[0].Valor);

        Assert.Single(ranking.RankingCartoesVermelhos);
        Assert.Equal(jogadorB, ranking.RankingCartoesVermelhos[0].JogadorId);
        Assert.Equal(1, ranking.RankingCartoesVermelhos[0].Valor);
    }

    [Fact]
    public void Derivar_RankingMinutosJogados_SomaMinutosEntrePartidasDoJogador()
    {
        var jogador = new JogadorId(Guid.NewGuid());

        var eventos = new List<EventoDePartida>
        {
            CriarEvento(TipoEvento.ApitoInicial, 0, autorId: jogador, matchId: 1),
            CriarEvento(TipoEvento.ApitoInicial, 0, autorId: jogador, matchId: 2),
        };

        var ranking = SeasonRankingJogadores.Derivar(eventos, duracaoTotalMinutos: 90);

        Assert.Single(ranking.RankingMinutosJogados);
        Assert.Equal(jogador, ranking.RankingMinutosJogados[0].JogadorId);
        Assert.Equal(180, ranking.RankingMinutosJogados[0].Valor);
    }

    [Fact]
    public void Derivar_MesmoLogDeEventos_ProduzSempreOMesmoRanking_Idempotente()
    {
        var jogadorA = new JogadorId(Guid.NewGuid());
        var jogadorB = new JogadorId(Guid.NewGuid());

        var eventos = new List<EventoDePartida>
        {
            CriarEvento(TipoEvento.Gol, 100, autorId: jogadorA, matchId: 1),
            CriarEvento(TipoEvento.Gol, 200, autorId: jogadorA, matchId: 1),
            CriarEvento(TipoEvento.Gol, 300, autorId: jogadorB, matchId: 1),
        };

        var ranking1 = SeasonRankingJogadores.Derivar(eventos);
        var ranking2 = SeasonRankingJogadores.Derivar(eventos);

        Assert.Equal(ranking1.RankingArtilharia, ranking2.RankingArtilharia);
        Assert.Equal(ranking1.RankingCartoesAmarelos, ranking2.RankingCartoesAmarelos);
        Assert.Equal(ranking1.RankingCartoesVermelhos, ranking2.RankingCartoesVermelhos);
        Assert.Equal(ranking1.RankingMinutosJogados, ranking2.RankingMinutosJogados);
        Assert.Equal(ranking1.RankingAssistencias, ranking2.RankingAssistencias);
    }
}
