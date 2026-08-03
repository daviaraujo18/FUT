using FutSimulator.Core;
using FutSimulator.Debug;
using FutSimulator.MatchEngine;
using Xunit;

namespace FutSimulator.Tests.Debug;

/// <summary>
/// Testes da Tarefa 6.4 — <c>DebugInspector</c> expõe candidatos e scores da
/// Utility AI a partir dos metadados de <c>EventoDePartida</c> (RF-28, RN-05).
/// Assina o <c>IEventBus</c> como read-only, exatamente como
/// <c>EstatisticaAggregator</c> (Tarefa 6.1/6.2).
/// </summary>
public class DebugInspectorTests
{
    private static EventoDePartida CriarEventoComDecisao(
        long timestamp,
        JogadorId autorId,
        string acaoEscolhida,
        double scoreVencedor,
        (string Acao, double Score)[] candidatos,
        string fatoresDominantes = "role",
        string atributoChave = "Passe",
        ulong matchId = 0)
    {
        var candidatosSerializavel = candidatos
            .Select(c => new Dictionary<string, object>
            {
                ["acao"] = c.Acao,
                ["score"] = c.Score
            })
            .ToList();

        var metadata = new Dictionary<string, object>
        {
            ["candidatos"] = candidatosSerializavel,
            ["acao_escolhida"] = acaoEscolhida,
            ["score_vencedor"] = scoreVencedor,
            ["fatores_dominantes"] = fatoresDominantes,
            ["atributo_chave"] = atributoChave
        };

        return new EventoDePartida(
            timestampTick: timestamp,
            tipo: TipoEvento.Passe,
            autorId: autorId,
            alvoId: null,
            clubeId: null,
            posX: 50,
            posY: 34,
            descricao: "Passe do jogador.",
            metadata: metadata,
            matchId: matchId);
    }

    private static EventoDePartida CriarEventoSemDebug(long timestamp, JogadorId autorId)
    {
        return new EventoDePartida(
            timestampTick: timestamp,
            tipo: TipoEvento.Passe,
            autorId: autorId,
            alvoId: null,
            clubeId: null,
            posX: 50,
            posY: 34,
            descricao: "Passe do jogador.",
            metadata: null);
    }

    // -----------------------------------------------------------------
    // modoDebug = true
    // -----------------------------------------------------------------

    [Fact]
    public void ConsultarTodasDecisoes_LogComModoDebugAtivo_RecuperaCandidatosEScoreVencedor()
    {
        var jogador = JogadorId.New();
        var inspector = new DebugInspector();
        var eventBus = new InProcessEventBus();
        inspector.Subscribe(eventBus);

        var evento = CriarEventoComDecisao(
            timestamp: 1000,
            autorId: jogador,
            acaoEscolhida: "Passe",
            scoreVencedor: 0.87,
            candidatos: new[] { ("Passe", 0.87), ("Conduzir", 0.62), ("Finalizar", 0.15) },
            fatoresDominantes: "Passe",
            atributoChave: "Passe");

        eventBus.Publish(evento);

        var resultado = inspector.ConsultarTodasDecisoes();

        Assert.True(resultado.Disponivel);
        Assert.Null(resultado.Mensagem);
        var decisao = Assert.Single(resultado.Decisoes);
        Assert.Equal("Passe", decisao.AcaoEscolhida);
        Assert.Equal(0.87, decisao.ScoreVencedor);
        Assert.Equal(3, decisao.Candidatos.Count);
        Assert.Contains(decisao.Candidatos, c => c.Acao == "Passe" && c.Score == 0.87);
        Assert.Contains(decisao.Candidatos, c => c.Acao == "Conduzir" && c.Score == 0.62);
        Assert.Equal(jogador, decisao.AutorId);
    }

    [Fact]
    public void ConsultarPorJogador_MultiplosJogadores_FiltraApenasDecisoesDoAutorInformado()
    {
        var jogadorA = JogadorId.New();
        var jogadorB = JogadorId.New();
        var inspector = new DebugInspector();
        var eventBus = new InProcessEventBus();
        inspector.Subscribe(eventBus);

        eventBus.Publish(CriarEventoComDecisao(1000, jogadorA, "Passe", 0.9, new[] { ("Passe", 0.9) }));
        eventBus.Publish(CriarEventoComDecisao(2000, jogadorB, "Conduzir", 0.7, new[] { ("Conduzir", 0.7) }));

        var resultado = inspector.ConsultarPorJogador(jogadorA);

        Assert.True(resultado.Disponivel);
        var decisao = Assert.Single(resultado.Decisoes);
        Assert.Equal(jogadorA, decisao.AutorId);
        Assert.Equal("Passe", decisao.AcaoEscolhida);
    }

    [Fact]
    public void ConsultarPorTick_TickEspecifico_RetornaApenasDecisoesDaqueleTick()
    {
        var jogador = JogadorId.New();
        var inspector = new DebugInspector();
        var eventBus = new InProcessEventBus();
        inspector.Subscribe(eventBus);

        eventBus.Publish(CriarEventoComDecisao(1000, jogador, "Passe", 0.9, new[] { ("Passe", 0.9) }));
        eventBus.Publish(CriarEventoComDecisao(2000, jogador, "Finalizar", 0.5, new[] { ("Finalizar", 0.5) }));

        var resultado = inspector.ConsultarPorTick(2000);

        Assert.True(resultado.Disponivel);
        var decisao = Assert.Single(resultado.Decisoes);
        Assert.Equal(2000, decisao.TimestampTick);
        Assert.Equal("Finalizar", decisao.AcaoEscolhida);
    }

    [Fact]
    public void ConsultarPorTipoAcao_AcaoInformada_FiltraIgnorandoCase()
    {
        var jogador = JogadorId.New();
        var inspector = new DebugInspector();
        var eventBus = new InProcessEventBus();
        inspector.Subscribe(eventBus);

        eventBus.Publish(CriarEventoComDecisao(1000, jogador, "Passe", 0.9, new[] { ("Passe", 0.9) }));
        eventBus.Publish(CriarEventoComDecisao(2000, jogador, "Finalizar", 0.5, new[] { ("Finalizar", 0.5) }));

        var resultado = inspector.ConsultarPorTipoAcao("passe");

        Assert.True(resultado.Disponivel);
        var decisao = Assert.Single(resultado.Decisoes);
        Assert.Equal("Passe", decisao.AcaoEscolhida);
    }

    // -----------------------------------------------------------------
    // modoDebug = false
    // -----------------------------------------------------------------

    [Fact]
    public void ConsultarTodasDecisoes_LogSemMetadataDeDebug_RetornaIndisponivelComMensagemClara()
    {
        var jogador = JogadorId.New();
        var inspector = new DebugInspector();
        var eventBus = new InProcessEventBus();
        inspector.Subscribe(eventBus);

        eventBus.Publish(CriarEventoSemDebug(1000, jogador));
        eventBus.Publish(CriarEventoSemDebug(2000, jogador));

        var resultado = inspector.ConsultarTodasDecisoes();

        Assert.False(resultado.Disponivel);
        Assert.False(inspector.ModoDebugAtivo);
        Assert.NotNull(resultado.Mensagem);
        Assert.Empty(resultado.Decisoes);
    }

    [Fact]
    public void ConsultarPorJogador_LogSemMetadataDeDebug_RetornaIndisponivel()
    {
        var jogador = JogadorId.New();
        var inspector = new DebugInspector();
        var eventBus = new InProcessEventBus();
        inspector.Subscribe(eventBus);

        eventBus.Publish(CriarEventoSemDebug(1000, jogador));

        var resultado = inspector.ConsultarPorJogador(jogador);

        Assert.False(resultado.Disponivel);
        Assert.NotNull(resultado.Mensagem);
        Assert.Empty(resultado.Decisoes);
    }

    [Fact]
    public void ModoDebugAtivo_SemNenhumEventoAcumulado_RetornaFalso()
    {
        var inspector = new DebugInspector();

        Assert.False(inspector.ModoDebugAtivo);
    }

    [Fact]
    public void Unsubscribe_AposDesinscrever_NaoAcumulaMaisEventos()
    {
        var jogador = JogadorId.New();
        var inspector = new DebugInspector();
        var eventBus = new InProcessEventBus();
        inspector.Subscribe(eventBus);
        inspector.Unsubscribe(eventBus);

        eventBus.Publish(CriarEventoComDecisao(1000, jogador, "Passe", 0.9, new[] { ("Passe", 0.9) }));

        var resultado = inspector.ConsultarTodasDecisoes();

        Assert.False(resultado.Disponivel);
        Assert.Empty(resultado.Decisoes);
    }

    [Fact]
    public void Subscribe_PublicacaoConcorrenteDeDezenasDeMilharesDeEventos_NenhumEventoPerdido()
    {
        // Bug 1 (Bug Finder, Sprint 6): List<EventoDePartida> desprotegido
        // perdia eventos sob publicação concorrente de múltiplas partidas
        // em paralelo (Task.WhenAll, Tarefa 6.7).
        var jogador = JogadorId.New();
        var inspector = new DebugInspector();
        var eventBus = new InProcessEventBus();
        inspector.Subscribe(eventBus);

        const int threads = 20;
        const int eventosPorThread = 1000; // 20.000 eventos no total

        System.Threading.Tasks.Parallel.For(0, threads, i =>
        {
            for (int j = 0; j < eventosPorThread; j++)
            {
                eventBus.Publish(CriarEventoComDecisao(
                    j + 1, jogador, "Passe", 0.9, new[] { ("Passe", 0.9) }));
            }
        });

        var resultado = inspector.ConsultarTodasDecisoes();

        Assert.True(resultado.Disponivel);
        Assert.Equal(threads * eventosPorThread, resultado.Decisoes.Count);

        inspector.Unsubscribe(eventBus);
    }

    // -----------------------------------------------------------------
    // Isolamento por MatchId (Bug 🟠, Bug Finder — Sprint 6)
    // -----------------------------------------------------------------

    [Fact]
    public void ConsultarPorTick_DuasPartidasConcorrentesNoMesmoTick_SemFiltroMisturaDecisoesDeAmbas()
    {
        // Reproduz o cenário do Bug Finder: um único DebugInspector assinado
        // a duas partidas concorrentes (Task.WhenAll, Tarefa 6.7) publica
        // decisões de MatchId diferentes no mesmo tick relativo. Sem filtro
        // por MatchId, ConsultarPorTick retorna decisões de AMBAS as
        // partidas misturadas — documentando o comportamento legado
        // (compatibilidade) antes da correção ser exercitada abaixo.
        const ulong matchIdA = 1UL;
        const ulong matchIdB = 2UL;
        var jogadorA = JogadorId.New();
        var jogadorB = JogadorId.New();
        var inspector = new DebugInspector();
        var eventBus = new InProcessEventBus();
        inspector.Subscribe(eventBus);

        eventBus.Publish(CriarEventoComDecisao(
            1000, jogadorA, "Passe", 0.9, new[] { ("Passe", 0.9) }, matchId: matchIdA));
        eventBus.Publish(CriarEventoComDecisao(
            1000, jogadorB, "Finalizar", 0.5, new[] { ("Finalizar", 0.5) }, matchId: matchIdB));

        var resultadoSemFiltro = inspector.ConsultarPorTick(1000);

        Assert.True(resultadoSemFiltro.Disponivel);
        Assert.Equal(2, resultadoSemFiltro.Decisoes.Count);
    }

    [Fact]
    public void ConsultarPorTick_ComMatchIdInformado_IsolaDecisoesDaPartidaCorreta()
    {
        const ulong matchIdA = 1UL;
        const ulong matchIdB = 2UL;
        var jogadorA = JogadorId.New();
        var jogadorB = JogadorId.New();
        var inspector = new DebugInspector();
        var eventBus = new InProcessEventBus();
        inspector.Subscribe(eventBus);

        eventBus.Publish(CriarEventoComDecisao(
            1000, jogadorA, "Passe", 0.9, new[] { ("Passe", 0.9) }, matchId: matchIdA));
        eventBus.Publish(CriarEventoComDecisao(
            1000, jogadorB, "Finalizar", 0.5, new[] { ("Finalizar", 0.5) }, matchId: matchIdB));

        var resultadoA = inspector.ConsultarPorTick(1000, matchIdA);
        var resultadoB = inspector.ConsultarPorTick(1000, matchIdB);

        Assert.True(resultadoA.Disponivel);
        var decisaoA = Assert.Single(resultadoA.Decisoes);
        Assert.Equal(matchIdA, decisaoA.MatchId);
        Assert.Equal("Passe", decisaoA.AcaoEscolhida);

        Assert.True(resultadoB.Disponivel);
        var decisaoB = Assert.Single(resultadoB.Decisoes);
        Assert.Equal(matchIdB, decisaoB.MatchId);
        Assert.Equal("Finalizar", decisaoB.AcaoEscolhida);
    }

    [Fact]
    public void ConsultarPorPartida_DuasPartidasConcorrentes_RetornaApenasDecisoesDaPartidaInformada()
    {
        const ulong matchIdA = 10UL;
        const ulong matchIdB = 20UL;
        var jogador = JogadorId.New();
        var inspector = new DebugInspector();
        var eventBus = new InProcessEventBus();
        inspector.Subscribe(eventBus);

        eventBus.Publish(CriarEventoComDecisao(
            500, jogador, "Passe", 0.8, new[] { ("Passe", 0.8) }, matchId: matchIdA));
        eventBus.Publish(CriarEventoComDecisao(
            500, jogador, "Conduzir", 0.6, new[] { ("Conduzir", 0.6) }, matchId: matchIdB));
        eventBus.Publish(CriarEventoComDecisao(
            1500, jogador, "Finalizar", 0.4, new[] { ("Finalizar", 0.4) }, matchId: matchIdA));

        var resultadoA = inspector.ConsultarPorPartida(matchIdA);

        Assert.True(resultadoA.Disponivel);
        Assert.Equal(2, resultadoA.Decisoes.Count);
        Assert.All(resultadoA.Decisoes, d => Assert.Equal(matchIdA, d.MatchId));
    }

    [Fact]
    public void ConsultarPorJogadorETipoAcao_ComMatchIdInformado_IsolamPorPartida()
    {
        const ulong matchIdA = 1UL;
        const ulong matchIdB = 2UL;
        var jogador = JogadorId.New();
        var inspector = new DebugInspector();
        var eventBus = new InProcessEventBus();
        inspector.Subscribe(eventBus);

        eventBus.Publish(CriarEventoComDecisao(
            1000, jogador, "Passe", 0.9, new[] { ("Passe", 0.9) }, matchId: matchIdA));
        eventBus.Publish(CriarEventoComDecisao(
            1000, jogador, "Passe", 0.7, new[] { ("Passe", 0.7) }, matchId: matchIdB));

        var resultadoJogadorA = inspector.ConsultarPorJogador(jogador, matchIdA);
        var resultadoTipoAcaoB = inspector.ConsultarPorTipoAcao("passe", matchIdB);

        Assert.True(resultadoJogadorA.Disponivel);
        var decisaoJogadorA = Assert.Single(resultadoJogadorA.Decisoes);
        Assert.Equal(matchIdA, decisaoJogadorA.MatchId);
        Assert.Equal(0.9, decisaoJogadorA.ScoreVencedor);

        Assert.True(resultadoTipoAcaoB.Disponivel);
        var decisaoTipoAcaoB = Assert.Single(resultadoTipoAcaoB.Decisoes);
        Assert.Equal(matchIdB, decisaoTipoAcaoB.MatchId);
        Assert.Equal(0.7, decisaoTipoAcaoB.ScoreVencedor);
    }
}
