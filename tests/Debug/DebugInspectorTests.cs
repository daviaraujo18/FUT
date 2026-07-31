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
        string atributoChave = "Passe")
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
            metadata: metadata);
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
}
