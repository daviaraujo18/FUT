using FutSimulator.Core;
using FutSimulator.MatchEngine;
using FutSimulator.Stats;
using Xunit;

namespace FutSimulator.Tests.Stats;

/// <summary>
/// Testes da Tarefa 9.2 — <c>SeasonRankingJogadores</c> deriva os rankings
/// finais de jogadores (artilharia, assistências, cartões amarelos, cartões
/// vermelhos, minutos jogados) exclusivamente do log agregado de
/// <c>EventoDePartida</c> de toda a temporada, via
/// <see cref="EstatisticaAggregator.DerivarEstatisticasJogadores"/> (RF-08,
/// RN-09, RN-30) — sem reimplementar agregação e sem acessar <c>MatchState</c>.
/// </summary>
public class SeasonRankingJogadoresTests
{
    private static EventoDePartida CriarEvento(
        TipoEvento tipo,
        long timestamp,
        JogadorId? autorId = null,
        JogadorId? alvoId = null,
        string descricao = "Evento",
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
            descricao: descricao,
            metadata: null,
            matchId: matchId);
    }

    /// <summary>
    /// Log conhecido de uma "temporada" de duas partidas (MatchIds 1 e 2) com
    /// totais manuais: A=2 gols (partida 1), B=1 gol + 1 amarelo (partida 1),
    /// C=3 gols (partida 2), D=0 gols mas presente nas duas partidas
    /// (participação via falta cometida em cada uma — 180 min jogados).
    /// </summary>
    private static List<EventoDePartida> CriarLogDeTemporadaConhecida()
    {
        var jogadorA = JogadorId.From("jogador_a");
        var jogadorB = JogadorId.From("jogador_b");
        var jogadorC = JogadorId.From("jogador_c");
        var jogadorD = JogadorId.From("jogador_d");

        return new List<EventoDePartida>
        {
            // Partida 1 (MatchId 1): A 2 gols, B 1 gol + 1 amarelo, D participa (falta cometida).
            CriarEvento(TipoEvento.Gol, 1000, autorId: jogadorA, descricao: "Gol de A.", matchId: 1),
            CriarEvento(TipoEvento.Gol, 2000, autorId: jogadorA, descricao: "Gol de A.", matchId: 1),
            CriarEvento(TipoEvento.Gol, 3000, autorId: jogadorB, descricao: "Gol de B.", matchId: 1),
            CriarEvento(TipoEvento.CartaoAmarelo, 4000, autorId: jogadorB, descricao: "Amarelo para B.", matchId: 1),
            CriarEvento(TipoEvento.Falta, 5000, autorId: jogadorD, descricao: "Falta de D.", matchId: 1),

            // Partida 2 (MatchId 2): C 3 gols, D participa (falta cometida).
            CriarEvento(TipoEvento.Gol, 1000, autorId: jogadorC, descricao: "Gol de C.", matchId: 2),
            CriarEvento(TipoEvento.Gol, 2000, autorId: jogadorC, descricao: "Gol de C.", matchId: 2),
            CriarEvento(TipoEvento.Gol, 3000, autorId: jogadorC, descricao: "Gol de C.", matchId: 2),
            CriarEvento(TipoEvento.Falta, 4000, autorId: jogadorD, descricao: "Falta de D.", matchId: 2),
        };
    }

    [Fact]
    public void Derivar_LogDeTemporadaConhecida_ArtilhariaBateComSomaManualDeGols()
    {
        var log = CriarLogDeTemporadaConhecida();
        var jogadorA = JogadorId.From("jogador_a");
        var jogadorB = JogadorId.From("jogador_b");
        var jogadorC = JogadorId.From("jogador_c");
        var jogadorD = JogadorId.From("jogador_d");

        var ranking = SeasonRankingJogadores.Derivar(log);

        // Soma manual de gols por jogador na fixture: C=3, A=2, B=1, D=0 —
        // a artilharia ordena exatamente nessa ordem (sem empate no topo).
        var esperado = new[] { jogadorC, jogadorA, jogadorB, jogadorD };
        Assert.Equal(esperado, ranking.Artilharia.Select(e => e.JogadorId));
        Assert.Equal(3, ranking.Artilharia[0].Gols);
        Assert.Equal(2, ranking.Artilharia[1].Gols);
        Assert.Equal(1, ranking.Artilharia[2].Gols);
        Assert.Equal(0, ranking.Artilharia[3].Gols);

        // O ranking contém exatamente os participantes do log — sem fantasmas.
        Assert.Equal(4, ranking.Artilharia.Count);
    }

    [Fact]
    public void Derivar_EmpateDeGols_DesempateDeterministicoPorJogadorId()
    {
        var jogadorX = JogadorId.From("empate_x");
        var jogadorY = JogadorId.From("empate_y");

        // X = 2 gols, Y = 2 gols — empate exato na artilharia.
        var log = new List<EventoDePartida>
        {
            CriarEvento(TipoEvento.Gol, 1000, autorId: jogadorX, descricao: "Gol de X."),
            CriarEvento(TipoEvento.Gol, 2000, autorId: jogadorY, descricao: "Gol de Y."),
            CriarEvento(TipoEvento.Gol, 3000, autorId: jogadorY, descricao: "Gol de Y."),
            CriarEvento(TipoEvento.Gol, 4000, autorId: jogadorX, descricao: "Gol de X."),
        };

        var ranking = SeasonRankingJogadores.Derivar(log);

        // Desempate declarado: JogadorId (Guid) em ordem crescente — nunca a
        // ordem de inserção do dicionário. A ordem esperada é computada
        // independentemente aqui, comparando os Guids diretamente.
        var esperado = new[] { jogadorX, jogadorY }.OrderBy(j => j.Value).ToArray();
        Assert.Equal(esperado, ranking.Artilharia.Select(e => e.JogadorId));
        Assert.Equal(2, ranking.Artilharia[0].Gols);
        Assert.Equal(2, ranking.Artilharia[1].Gols);

        // Idempotência: derivar novamente sobre o mesmo log produz o mesmo
        // ranking (função pura — RN-09, RN-30).
        Assert.Equal(ranking.Artilharia, SeasonRankingJogadores.Derivar(log).Artilharia);
    }

    [Fact]
    public void Derivar_MesmoLogEmOrdemDiferente_ProduzMesmoRanking()
    {
        var log = CriarLogDeTemporadaConhecida();

        var original = SeasonRankingJogadores.Derivar(log);

        // Embaralha o log com seed fixa — muda a ordem de chegada dos eventos
        // (e, portanto, a ordem de inserção do dicionário interno de
        // DerivarEstatisticasJogadores), mas não o conteúdo semântico. Os
        // rankings devem permanecer idênticos: derivação pura, comutativa e
        // com desempate explícito — nunca dependente da ordem do dicionário.
        var rng = new Random(42);
        var embaralhado = log.OrderBy(_ => rng.Next()).ToList();

        var rankingEmbaralhado = SeasonRankingJogadores.Derivar(embaralhado);

        Assert.Equal(original.Artilharia, rankingEmbaralhado.Artilharia);
        Assert.Equal(original.Assistencias, rankingEmbaralhado.Assistencias);
        Assert.Equal(original.CartoesAmarelos, rankingEmbaralhado.CartoesAmarelos);
        Assert.Equal(original.CartoesVermelhos, rankingEmbaralhado.CartoesVermelhos);
        Assert.Equal(original.MinutosJogados, rankingEmbaralhado.MinutosJogados);
    }

    [Fact]
    public void Derivar_CadaRanking_OrdenadoPelaPropriaMetrica()
    {
        var log = CriarLogDeTemporadaConhecida();
        var jogadorA = JogadorId.From("jogador_a");
        var jogadorB = JogadorId.From("jogador_b");
        var jogadorC = JogadorId.From("jogador_c");
        var jogadorD = JogadorId.From("jogador_d");

        var ranking = SeasonRankingJogadores.Derivar(log);

        // Cartões amarelos: líder é B (1); os demais (0) empatam e seguem por JogadorId.
        Assert.Equal(jogadorB, ranking.CartoesAmarelos[0].JogadorId);
        Assert.Equal(1, ranking.CartoesAmarelos[0].CartoesAmarelos);
        var demaisAmarelos = new[] { jogadorA, jogadorC, jogadorD }.OrderBy(j => j.Value);
        Assert.Equal(demaisAmarelos, ranking.CartoesAmarelos.Skip(1).Select(e => e.JogadorId));

        // Cartões vermelhos: ninguém recebeu vermelho — todos empatados em 0,
        // seguem por JogadorId (desempate explícito).
        var esperadoVermelhos = new[] { jogadorA, jogadorB, jogadorC, jogadorD }.OrderBy(j => j.Value);
        Assert.Equal(esperadoVermelhos, ranking.CartoesVermelhos.Select(e => e.JogadorId));
        Assert.All(ranking.CartoesVermelhos, e => Assert.Equal(0, e.CartoesVermelhos));

        // Minutos jogados: D participou das duas partidas (180); A/B/C de uma
        // só (90) e empatam por JogadorId.
        Assert.Equal(jogadorD, ranking.MinutosJogados[0].JogadorId);
        Assert.Equal(180, ranking.MinutosJogados[0].MinutosJogados);
        var demaisMinutos = new[] { jogadorA, jogadorB, jogadorC }.OrderBy(j => j.Value);
        Assert.Equal(demaisMinutos, ranking.MinutosJogados.Skip(1).Select(e => e.JogadorId));
        Assert.All(ranking.MinutosJogados.Skip(1), e => Assert.Equal(90, e.MinutosJogados));
    }

    [Fact]
    public void Derivar_JogadorSemParticipacao_NaoApareceEmNenhumRanking()
    {
        var participante = JogadorId.From("participante");
        var foraDaTemporada = JogadorId.From("fora_da_temporada");

        var log = new List<EventoDePartida>
        {
            CriarEvento(TipoEvento.Gol, 1000, autorId: participante, descricao: "Gol."),
            CriarEvento(TipoEvento.CartaoAmarelo, 2000, autorId: participante, descricao: "Amarelo."),
        };

        var ranking = SeasonRankingJogadores.Derivar(log);

        // Jogador sem nenhuma participação no log não aparece em ranking algum
        // (mesmo padrão de EstatisticaJogador — sem estatísticas fantasmas).
        Assert.Single(ranking.Artilharia);
        Assert.Equal(participante, ranking.Artilharia[0].JogadorId);
        Assert.DoesNotContain(ranking.Artilharia, e => e.JogadorId == foraDaTemporada);
        Assert.DoesNotContain(ranking.Assistencias, e => e.JogadorId == foraDaTemporada);
        Assert.DoesNotContain(ranking.CartoesAmarelos, e => e.JogadorId == foraDaTemporada);
        Assert.DoesNotContain(ranking.CartoesVermelhos, e => e.JogadorId == foraDaTemporada);
        Assert.DoesNotContain(ranking.MinutosJogados, e => e.JogadorId == foraDaTemporada);
    }

    [Fact]
    public void Derivar_Assistencias_ZeradasPorLimitacaoConhecida()
    {
        // Limitação conhecida desde a Sprint 6 (vínculo Passe→Gol ausente no
        // log de eventos): o ranking de assistências existe e é exposto, mas
        // toda entrada apresenta Assistencias = 0 — comportamento ESPERADO
        // nesta sprint, não um bug (resolução completa é fora de escopo da
        // Tarefa 9.2 — não reabre a Match Engine).
        var log = CriarLogDeTemporadaConhecida();
        var jogadorA = JogadorId.From("jogador_a");
        var jogadorB = JogadorId.From("jogador_b");
        var jogadorC = JogadorId.From("jogador_c");
        var jogadorD = JogadorId.From("jogador_d");

        var ranking = SeasonRankingJogadores.Derivar(log);

        Assert.All(ranking.Assistencias, e => Assert.Equal(0, e.Assistencias));

        // Todos os participantes aparecem (empatados em 0), ordenados pelo
        // desempate explícito por JogadorId.
        var esperado = new[] { jogadorA, jogadorB, jogadorC, jogadorD }.OrderBy(j => j.Value);
        Assert.Equal(esperado, ranking.Assistencias.Select(e => e.JogadorId));
    }

    [Fact]
    public void Derivar_LogVazio_RankingsVazios()
    {
        var ranking = SeasonRankingJogadores.Derivar(new List<EventoDePartida>());

        Assert.Empty(ranking.Artilharia);
        Assert.Empty(ranking.Assistencias);
        Assert.Empty(ranking.CartoesAmarelos);
        Assert.Empty(ranking.CartoesVermelhos);
        Assert.Empty(ranking.MinutosJogados);
    }

    [Fact]
    public void Derivar_LogNulo_LancaArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => SeasonRankingJogadores.Derivar(null!));
    }
}
