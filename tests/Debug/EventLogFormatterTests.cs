using FutSimulator.Core;
using FutSimulator.Debug;
using FutSimulator.MatchEngine;
using FutSimulator.Season;
using FutSimulator.Stats;
using Xunit;

namespace FutSimulator.Tests.Debug;

/// <summary>
/// Testes da Tarefa 6.5 — <c>EventLogFormatter</c> converte
/// <c>EventoDePartida</c> em log narrativo legível, ordenado por tempo de
/// jogo (RF-29, NFR-05).
/// </summary>
public class EventLogFormatterTests
{
    private static readonly JogadorId Jogador1 = new(Guid.NewGuid());
    private static readonly JogadorId Jogador2 = new(Guid.NewGuid());

    private static EventoDePartida CriarEvento(
        long timestampTick,
        TipoEvento tipo,
        string descricao,
        JogadorId? autorId = null,
        Dictionary<string, object>? metadata = null)
    {
        return new EventoDePartida(
            timestampTick: timestampTick,
            tipo: tipo,
            autorId: autorId,
            alvoId: null,
            clubeId: null,
            posX: 50,
            posY: 34,
            descricao: descricao,
            metadata: metadata);
    }

    [Fact]
    public void Formatar_EventoUnicoPrimeiroTempo_ProduzLinhaComMinutoETag1T()
    {
        // 44min59s = 2699s -> minuto 45, 1T (limite do formato do exemplo do critério de aceite)
        var evento = CriarEvento(2699_000, TipoEvento.Gol, "Gol do mandante (X)!", Jogador1);

        string resultado = EventLogFormatter.Formatar(new[] { evento });

        Assert.Equal("[45' 1T] Gol — Gol do mandante (X)! | Placar: 1x0", resultado);
    }

    [Fact]
    public void Formatar_EventoSegundoTempo_ProduzTagCorreta2T()
    {
        // Início do 2º tempo: 2700s decorridos -> minuto 46, 2T
        var evento = CriarEvento(2700_000, TipoEvento.Falta, "Falta cometida.", Jogador1);

        string resultado = EventLogFormatter.Formatar(new[] { evento });

        Assert.StartsWith("[46' 2T] Falta —", resultado);
    }

    [Fact]
    public void Formatar_MultiplosEventos_OrdenaPorTimestampIndependenteDaOrdemDeEntrada()
    {
        var eventoTardio = CriarEvento(3000_000, TipoEvento.CartaoAmarelo, "Cartão amarelo.", Jogador1);
        var eventoInicial = CriarEvento(100_000, TipoEvento.Passe, "Passe do jogador.", Jogador1);

        string resultado = EventLogFormatter.Formatar(new[] { eventoTardio, eventoInicial });

        var linhas = resultado.Split(Environment.NewLine);
        Assert.Equal(2, linhas.Length);
        Assert.Contains("Passe", linhas[0]);
        Assert.Contains("Cartão Amarelo", linhas[1]);
    }

    [Fact]
    public void Formatar_GolComMetadataDeDebug_UsaPlacarAutoritativoDoMetadata()
    {
        var metadata = new Dictionary<string, object>
        {
            ["gol_mandante"] = false,
            ["placar_mandante"] = 1,
            ["placar_visitante"] = 2
        };
        var evento = CriarEvento(1000_000, TipoEvento.Gol, "Gol do visitante (X)!", Jogador2, metadata);

        string resultado = EventLogFormatter.Formatar(new[] { evento });

        Assert.Contains("Placar: 1x2", resultado);
    }

    [Fact]
    public void Formatar_GolSemMetadata_DerivaPlacarPorHeuristicaDeTextoNaDescricao()
    {
        var golMandante = CriarEvento(100_000, TipoEvento.Gol, "Gol do mandante (X)!", Jogador1);
        var golVisitante = CriarEvento(200_000, TipoEvento.Gol, "Gol do visitante (Y)!", Jogador2);

        string resultado = EventLogFormatter.Formatar(new[] { golMandante, golVisitante });

        var linhas = resultado.Split(Environment.NewLine);
        Assert.Contains("Placar: 1x0", linhas[0]);
        Assert.Contains("Placar: 1x1", linhas[1]);
    }

    [Fact]
    public void Formatar_GolSemIndicacaoDeLado_MantemPlacarInalteradoENaoQuebra()
    {
        // Gol de pênalti em jogo corrido: Descricao não menciona mandante/visitante (ver RulesEngine).
        var evento = CriarEvento(100_000, TipoEvento.Gol, "Gol de pênalti! X marca!", Jogador1);

        string resultado = EventLogFormatter.Formatar(new[] { evento });

        Assert.Contains("Placar: 0x0", resultado);
        Assert.Contains("Gol —", resultado);
    }

    [Theory]
    [InlineData(TipoEvento.Falta, "Falta")]
    [InlineData(TipoEvento.CartaoAmarelo, "Cartão Amarelo")]
    [InlineData(TipoEvento.CartaoVermelho, "Cartão Vermelho")]
    [InlineData(TipoEvento.Impedimento, "Impedimento")]
    [InlineData(TipoEvento.Escanteio, "Escanteio")]
    [InlineData(TipoEvento.Lateral, "Lateral")]
    [InlineData(TipoEvento.TiroDeMeta, "Tiro de Meta")]
    [InlineData(TipoEvento.Penalti, "Pênalti")]
    [InlineData(TipoEvento.Defesa, "Defesa")]
    [InlineData(TipoEvento.ApitoInicial, "Apito Inicial")]
    [InlineData(TipoEvento.ApitoFinal, "Apito Final")]
    [InlineData(TipoEvento.Passe, "Passe")]
    [InlineData(TipoEvento.Finalizacao, "Finalização")]
    [InlineData(TipoEvento.Posse, "Posse de Bola")]
    [InlineData(TipoEvento.Substituicao, "Substituição")]
    [InlineData(TipoEvento.InicioSegundoTempo, "Início do 2º Tempo")]
    [InlineData(TipoEvento.Acrescimo, "Acréscimo")]
    [InlineData(TipoEvento.BolaFora, "Bola Fora")]
    public void Formatar_CobreTodosOsTiposDeEvento_UsaRotuloEsperado(TipoEvento tipo, string rotuloEsperado)
    {
        var evento = CriarEvento(100_000, tipo, "Descrição genérica.", Jogador1);

        string resultado = EventLogFormatter.Formatar(new[] { evento });

        Assert.Contains($"] {rotuloEsperado} —", resultado);
    }

    [Fact]
    public void Formatar_EventosDeProrrogacaoEPenaltis_UsamTagsEspecificas()
    {
        var inicioProrrogacao = CriarEvento(5400_000, TipoEvento.InicioProrrogacao, "Início da prorrogação!");
        var fimProrrogacao = CriarEvento(7200_000, TipoEvento.FimProrrogacao, "Fim da prorrogação!");
        var inicioPenaltis = CriarEvento(7300_000, TipoEvento.InicioPenaltis, "Início dos pênaltis!");
        var fimPenaltis = CriarEvento(7400_000, TipoEvento.FimPenaltis, "Fim dos pênaltis!");

        string resultado = EventLogFormatter.Formatar(
            new[] { inicioProrrogacao, fimProrrogacao, inicioPenaltis, fimPenaltis });

        var linhas = resultado.Split(Environment.NewLine);
        Assert.Contains("PROR] Início da Prorrogação —", linhas[0]);
        Assert.Contains("PROR] Fim da Prorrogação —", linhas[1]);
        Assert.Contains("PEN] Início dos Pênaltis —", linhas[2]);
        Assert.Contains("PEN] Fim dos Pênaltis —", linhas[3]);
    }

    [Fact]
    public void Formatar_TipoDeEventoDesconhecidoFuturo_NaoQuebraEUsaFallbackGenerico()
    {
        // Simula um valor de enum futuro ainda não mapeado no switch do formatter.
        var tipoFuturo = (TipoEvento)9999;
        var evento = CriarEvento(100_000, tipoFuturo, "Evento de tipo futuro ainda não suportado.");

        string resultado = EventLogFormatter.Formatar(new[] { evento });

        Assert.Contains("9999", resultado);
        Assert.Contains("Evento de tipo futuro ainda não suportado.", resultado);
    }

    [Fact]
    public void Formatar_ListaVazia_RetornaStringVazia()
    {
        string resultado = EventLogFormatter.Formatar(Array.Empty<EventoDePartida>());

        Assert.Equal(string.Empty, resultado);
    }

    [Fact]
    public void Formatar_EventosNulos_LancaArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => EventLogFormatter.Formatar(null!));
    }

    // -----------------------------------------------------------------
    // Tarefa 10.5 (BF9-2) — desempate canônico alinhado a
    // EstatisticaAggregator.EmOrdemCanonica
    // -----------------------------------------------------------------

    [Fact]
    public void Formatar_EventosComTimestampEmpatado_UsaOMesmoDesempateCanonicoDoEstatisticaAggregator()
    {
        // Mesmo estilo de fixture de EstatisticaAggregatorTests (família
        // BF9-2): três eventos no MESMO TimestampTick, cujo desempate só é
        // resolvido pela chave canônica completa (MatchId -> Tipo -> ClubeId
        // -> AutorId -> AlvoId -> PosX -> PosY -> Descricao -> metadata).
        var clubeA = ClubeParticipanteId.New();
        var clubeB = ClubeParticipanteId.New();
        var clubeC = ClubeParticipanteId.New();

        var eventoA = new EventoDePartida(
            timestampTick: 10_000, tipo: TipoEvento.Posse, autorId: null, alvoId: null,
            clubeId: clubeA, posX: 50, posY: 34, descricao: "Posse: A.", metadata: null, matchId: 1);
        var eventoB = new EventoDePartida(
            timestampTick: 10_000, tipo: TipoEvento.Posse, autorId: null, alvoId: null,
            clubeId: clubeB, posX: 50, posY: 34, descricao: "Posse: B.", metadata: null, matchId: 1);
        var eventoC = new EventoDePartida(
            timestampTick: 10_000, tipo: TipoEvento.Posse, autorId: null, alvoId: null,
            clubeId: clubeC, posX: 50, posY: 34, descricao: "Posse: C.", metadata: null, matchId: 1);

        var log = new List<EventoDePartida> { eventoA, eventoB, eventoC };

        // Ordem canônica esperada, calculada pelo MESMO método que
        // EstatisticaAggregator usa para agregação — prova direta de que
        // EventLogFormatter reaproveita o critério, não duplica.
        var esperadoNaOrdemCanonica = EstatisticaAggregator.EmOrdemCanonica(log).ToList();
        string resultadoEsperado = EventLogFormatter.Formatar(esperadoNaOrdemCanonica);

        // Todas as permutações de entrada devem produzir a MESMA string.
        var permutacoes = new List<List<EventoDePartida>>
        {
            new() { eventoA, eventoB, eventoC },
            new() { eventoC, eventoB, eventoA },
            new() { eventoB, eventoA, eventoC },
            new() { eventoC, eventoA, eventoB },
        };

        foreach (var permutacao in permutacoes)
        {
            string resultado = EventLogFormatter.Formatar(permutacao);
            Assert.Equal(resultadoEsperado, resultado);
        }
    }

    [Fact]
    public void Formatar_EventosComTimestampEmpatado_OrdemDasLinhasSegueEmOrdemCanonicaDoEstatisticaAggregator()
    {
        // Confirma explicitamente que a SEQUÊNCIA de linhas produzida por
        // Formatar corresponde, evento a evento, à ordem produzida por
        // EstatisticaAggregator.EmOrdemCanonica para o MESMO conjunto — não
        // apenas que o resultado é estável entre permutações.
        var clubeA = ClubeParticipanteId.New();
        var clubeB = ClubeParticipanteId.New();

        var eventoBaixo = new EventoDePartida(
            timestampTick: 5_000, tipo: TipoEvento.Falta, autorId: null, alvoId: null,
            clubeId: clubeA, posX: 10, posY: 10, descricao: "Falta A.", metadata: null, matchId: 7);
        var eventoAlto = new EventoDePartida(
            timestampTick: 5_000, tipo: TipoEvento.Falta, autorId: null, alvoId: null,
            clubeId: clubeB, posX: 10, posY: 10, descricao: "Falta B.", metadata: null, matchId: 7);

        // Entrada deliberadamente na ordem "errada" (clubeId maior primeiro,
        // se for o caso) para expor qualquer regressão para OrderBy simples.
        var log = new List<EventoDePartida> { eventoAlto, eventoBaixo };

        var esperado = EstatisticaAggregator.EmOrdemCanonica(log).ToList();
        var linhasEsperadas = esperado.Select(e => e.Descricao).ToList();

        string resultado = EventLogFormatter.Formatar(log);
        var linhas = resultado.Split(Environment.NewLine);

        Assert.Equal(linhasEsperadas.Count, linhas.Length);
        for (int i = 0; i < linhasEsperadas.Count; i++)
        {
            Assert.Contains(linhasEsperadas[i], linhas[i]);
        }
    }
}
