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
        Dictionary<string, object>? metadata = null,
        ulong matchId = 0)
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
            metadata: metadata,
            matchId: matchId);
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

    // -----------------------------------------------------------------
    // Regressão pós-Bug Finder (Sprint 6): concorrência + multi-partida
    // -----------------------------------------------------------------

    [Fact]
    public void Subscribe_PublicacaoConcorrenteDeDezenasDeMilharesDeEventos_NenhumEventoPerdido()
    {
        // Bug 1: List<EventoDePartida> desprotegido perdia ~15-20% dos
        // eventos sob publicação concorrente de múltiplas partidas em
        // paralelo (Task.WhenAll, Tarefa 6.7).
        var eventBus = new InProcessEventBus();
        var aggregator = new EstatisticaAggregator();
        aggregator.Subscribe(eventBus);

        const int threads = 20;
        const int eventosPorThread = 2000; // 40.000 eventos no total
        var jogador = JogadorId.New();

        System.Threading.Tasks.Parallel.For(0, threads, i =>
        {
            for (int j = 0; j < eventosPorThread; j++)
            {
                eventBus.Publish(CriarEvento(TipoEvento.Gol, timestamp: j + 1, autorId: jogador));
            }
        });

        Assert.Equal(threads * eventosPorThread, aggregator.EstatisticasJogadores[jogador].Gols);

        aggregator.Unsubscribe(eventBus);
    }

    [Fact]
    public void DerivarEstatisticasClubes_LogComTresClubesEDuasPartidas_CalculaGolsContraPorConfrontoDireto()
    {
        // Bug 2: GolsContra era a soma do GolsPro de TODOS os outros clubes
        // já vistos no log ACUMULADO INTEIRO, premissa válida apenas para um
        // log de exatamente 2 clubes/1 partida. Com log de temporada (3+
        // clubes, 2+ partidas), o cálculo ficava incorreto.
        var clubeA = ClubeParticipanteId.New();
        var clubeB = ClubeParticipanteId.New();
        var clubeC = ClubeParticipanteId.New();

        var eventos = new List<EventoDePartida>
        {
            // Partida 1 (MatchId 1): A 2 x 1 B
            CriarEvento(TipoEvento.Gol, 1000, clubeId: clubeA, matchId: 1),
            CriarEvento(TipoEvento.Gol, 2000, clubeId: clubeA, matchId: 1),
            CriarEvento(TipoEvento.Gol, 3000, clubeId: clubeB, matchId: 1),

            // Partida 2 (MatchId 2): B 1 x 3 C
            CriarEvento(TipoEvento.Gol, 1000, clubeId: clubeB, matchId: 2),
            CriarEvento(TipoEvento.Gol, 2000, clubeId: clubeC, matchId: 2),
            CriarEvento(TipoEvento.Gol, 3000, clubeId: clubeC, matchId: 2),
            CriarEvento(TipoEvento.Gol, 4000, clubeId: clubeC, matchId: 2),
        };

        var estatisticas = EstatisticaAggregator.DerivarEstatisticasClubes(eventos);

        // Clube A só jogou a partida 1: sofreu os gols de B naquela partida (1), nunca os de C.
        Assert.Equal(2, estatisticas[clubeA].GolsPro);
        Assert.Equal(1, estatisticas[clubeA].GolsContra);

        // Clube B jogou as duas partidas e marcou 1 gol em cada (2 no total):
        // sofreu 2 de A (partida 1) + 3 de C (partida 2) = 5.
        Assert.Equal(2, estatisticas[clubeB].GolsPro);
        Assert.Equal(5, estatisticas[clubeB].GolsContra);

        // Clube C só jogou a partida 2: sofreu apenas o gol de B naquela partida (1), nunca os de A.
        Assert.Equal(3, estatisticas[clubeC].GolsPro);
        Assert.Equal(1, estatisticas[clubeC].GolsContra);
    }

    [Fact]
    public void DerivarEstatisticasJogadores_MesmoJogadorEmDuasPartidas_SomaMinutosJogadosEntrePartidas()
    {
        // Bug 3: duracaoTotalMinutos (90) era aplicado uma única vez por
        // jogador, não somado entre partidas (log de temporada acumulado
        // pelo assinante de vida longa EstatisticaAggregator).
        var jogador = JogadorId.New();

        var eventos = new List<EventoDePartida>
        {
            CriarEvento(TipoEvento.Gol, 1000, autorId: jogador, matchId: 1),
            CriarEvento(TipoEvento.Gol, 1000, autorId: jogador, matchId: 2),
        };

        var estatisticas = EstatisticaAggregator.DerivarEstatisticasJogadores(eventos, duracaoTotalMinutos: 90);

        // Jogou os 90 minutos completos em cada uma das 2 partidas = 180, nunca travado em 90.
        Assert.Equal(180, estatisticas[jogador].MinutosJogados);
        Assert.Equal(2, estatisticas[jogador].Gols);
    }

    [Fact]
    public void DerivarEstatisticasClubes_PosseCruzandoFronteiraDePartidaComTimestampReiniciado_ContabilizaCorretamente()
    {
        // Bug 4: quando o log acumula eventos de 2+ partidas, o timestamp
        // reinicia do zero na partida seguinte, gerando delta negativo entre
        // o último evento da partida 1 e o primeiro da partida 2 — esse
        // segmento era descartado silenciosamente (`if (ticks > 0)`).
        var mandante = ClubeParticipanteId.New();
        var visitante = ClubeParticipanteId.New();

        var eventos = new List<EventoDePartida>
        {
            // Partida 1 (MatchId 1): mandante com a posse dos 0ms aos 10000ms (10s).
            CriarEvento(TipoEvento.Posse, 0, clubeId: mandante, descricao: "Posse: Mandante.", matchId: 1),
            CriarEvento(TipoEvento.ApitoFinal, 10_000, descricao: "Fim de jogo.", matchId: 1),

            // Partida 2 (MatchId 2): timestamp reinicia do zero. Visitante com
            // a posse dos 0ms aos 4000ms (4s) desta nova partida.
            CriarEvento(TipoEvento.Posse, 0, clubeId: visitante, descricao: "Posse: Visitante.", matchId: 2),
            CriarEvento(TipoEvento.ApitoFinal, 4_000, descricao: "Fim de jogo.", matchId: 2),
        };

        var estatisticas = EstatisticaAggregator.DerivarEstatisticasClubes(eventos);

        // Segmento de posse do mandante na partida 1 (0-10000ms) fechado no
        // próprio último evento da partida 1 — nunca descartado por delta
        // negativo contra o primeiro evento (timestamp 0) da partida 2.
        Assert.Equal(10_000, estatisticas[mandante].PosseTicksAcumulados);

        // Segmento de posse do visitante na partida 2 (0-4000ms), com o
        // marco zero de tempo corretamente reiniciado na fronteira.
        Assert.Equal(4_000, estatisticas[visitante].PosseTicksAcumulados);
    }

    [Fact]
    public void DerivarEstatisticasClubes_PosseDeDuasPartidasIntercaladasNoLog_ContabilizaCorretamentePorMatchId()
    {
        // Bug Finder (Sprint 6, achado crítico pós-verificação): a correção
        // anterior (Bug 4) só cobria o caso em que o log tem partidas em
        // BLOCOS SEQUENCIAIS (partida 1 termina, depois partida 2 começa).
        // Sob concorrência real (Task.WhenAll, Tarefa 6.7), eventos de Posse
        // de partidas diferentes chegam INTERCALADOS no log compartilhado
        // (A, B, A, B, ...) — a cada alternância de MatchId entre eventos
        // consecutivos, um cálculo com estado global comparava timestamps de
        // partidas diferentes (cada uma reiniciando do zero), zerando ou
        // corrompendo o resultado. Este teste reproduz exatamente o cenário
        // relatado pelo Bug Finder: 2 partidas com posse claramente definida,
        // eventos intercalados por MatchId (1, 2, 1, 2, 1, 2).
        var clubeA = ClubeParticipanteId.New(); // Partida 1 (MatchId 1)
        var clubeB = ClubeParticipanteId.New(); // Partida 1 (MatchId 1)
        var clubeC = ClubeParticipanteId.New(); // Partida 2 (MatchId 2)
        var clubeD = ClubeParticipanteId.New(); // Partida 2 (MatchId 2)

        var eventos = new List<EventoDePartida>
        {
            // Ordem de chegada no log INTERCALADA entre MatchId 1 e 2 —
            // nunca em blocos sequenciais.
            CriarEvento(TipoEvento.Posse, 0, clubeId: clubeA, descricao: "Posse: A.", matchId: 1),
            CriarEvento(TipoEvento.Posse, 0, clubeId: clubeC, descricao: "Posse: C.", matchId: 2),
            CriarEvento(TipoEvento.Posse, 60_000, clubeId: clubeB, descricao: "Posse: B.", matchId: 1),
            CriarEvento(TipoEvento.Posse, 40_000, clubeId: clubeD, descricao: "Posse: D.", matchId: 2),
            CriarEvento(TipoEvento.ApitoFinal, 90_000, descricao: "Fim de jogo (partida 1).", matchId: 1),
            CriarEvento(TipoEvento.ApitoFinal, 80_000, descricao: "Fim de jogo (partida 2).", matchId: 2),
        };

        var estatisticas = EstatisticaAggregator.DerivarEstatisticasClubes(eventos);

        // Partida 1: A tem a posse de 0 a 60000ms (60s); B, de 60000 a
        // 90000ms (30s) — isolado da partida 2, apesar da intercalação.
        Assert.Equal(60_000, estatisticas[clubeA].PosseTicksAcumulados);
        Assert.Equal(30_000, estatisticas[clubeB].PosseTicksAcumulados);

        // Partida 2: C tem a posse de 0 a 40000ms (40s); D, de 40000 a
        // 80000ms (40s) — isolado da partida 1, apesar da intercalação.
        Assert.Equal(40_000, estatisticas[clubeC].PosseTicksAcumulados);
        Assert.Equal(40_000, estatisticas[clubeD].PosseTicksAcumulados);
    }

    [Fact]
    public void DerivarEstatisticasClubes_EventosDoMesmoMatchIdForaDeOrdemCronologicaNaChegada_ContabilizaCorretamente()
    {
        // Bug Finder (Sprint 6, achado 🟡 médio — hardening preventivo): o
        // cálculo de posse assumia que grupoPartida.foreach (agrupado por
        // MatchId) já entregava os eventos em ordem cronológica, mas o
        // GroupBy preserva apenas a ORDEM DE CHEGADA no log, não ordena por
        // TimestampTick. Não é explorável hoje (cada partida roda em laço
        // síncrono único), mas é um risco latente se a função vier a
        // processar logs de persistência/replay/merge de múltiplas fontes.
        // Cenário exato do Bug Finder: ApitoFinal@70000 chega ANTES de
        // Posse@30000(B) na lista, apesar de MatchId ser o mesmo (1).
        var clubeA = ClubeParticipanteId.New();
        var clubeB = ClubeParticipanteId.New();

        var eventos = new List<EventoDePartida>
        {
            CriarEvento(TipoEvento.Posse, 0, clubeId: clubeA, descricao: "Posse: A.", matchId: 1),
            CriarEvento(TipoEvento.ApitoFinal, 70_000, descricao: "Fim de jogo.", matchId: 1),
            CriarEvento(TipoEvento.Posse, 30_000, clubeId: clubeB, descricao: "Posse: B.", matchId: 1),
        };

        var estatisticas = EstatisticaAggregator.DerivarEstatisticasClubes(eventos);

        // A tem a posse de 0 a 30000ms (30s); B, de 30000 a 70000ms (40s) —
        // resultado correto independentemente da ordem de chegada na lista,
        // graças à ordenação defensiva por TimestampTick dentro do grupo.
        Assert.Equal(30_000, estatisticas[clubeA].PosseTicksAcumulados);
        Assert.Equal(40_000, estatisticas[clubeB].PosseTicksAcumulados);
    }

    // -----------------------------------------------------------------
    // Ordem canônica de agregação (pós-Sprint 9 — família BF9-2)
    // -----------------------------------------------------------------

    [Fact]
    public void DerivarEstatisticasClubes_PosseComEmpateDeTimestampEntreClubesDistintos_ReordenacoesProduzemMesmaPosse()
    {
        // Correção pós-Sprint 9 (família BF9-2): com o BF9-5 (ClubeId populado
        // na origem), dois eventos Posse de clubes DIFERENTES no mesmo
        // TimestampTick tornaram a posse sensível ao desempate do OrderBy
        // estável (ordem de chegada): inverter/embaralhar o log trocava qual
        // clube fecha o segmento empatado (ResumoDeTemporadaRN09Tests,
        // seeds 111/222/333). A ordem canônica (EmOrdemCanonica — desempate
        // por chave derivada dos DADOS do evento, nunca pela posição de
        // chegada) garante que qualquer permutação do MESMO log produza a
        // MESMA posse (RN-09/RN-30).
        var clubeA = ClubeParticipanteId.New();
        var clubeB = ClubeParticipanteId.New();
        var clubeC = ClubeParticipanteId.New();

        // Posse(A)@0; Posse(B)@10s; Posse(C)@10s (MESMO tick de B);
        // Posse(A)@20s. O delta de 10s→20s pertence ao clube cujo Posse vem
        // por ÚLTIMO no tick empatado — o desempate canônico fixa essa
        // escolha de forma determinística, independente da ordem de chegada.
        var log = new List<EventoDePartida>
        {
            CriarEvento(TipoEvento.Posse, 0, clubeId: clubeA, descricao: "Posse: A (inicio).", matchId: 1),
            CriarEvento(TipoEvento.Posse, 10_000, clubeId: clubeB, descricao: "Posse: B.", matchId: 1),
            CriarEvento(TipoEvento.Posse, 10_000, clubeId: clubeC, descricao: "Posse: C.", matchId: 1),
            CriarEvento(TipoEvento.Posse, 20_000, clubeId: clubeA, descricao: "Posse: A (retomada).", matchId: 1),
        };

        var baseline = ProjetarPosse(EstatisticaAggregator.DerivarEstatisticasClubes(log));

        // Reversão total + embaralhamentos determinísticos via RandomEngine
        // (RN-30 — nunca System.Random): todas as permutações devem produzir
        // a MESMA posse do log original.
        var reordenacoes = new List<List<EventoDePartida>> { Enumerable.Reverse(log).ToList() };
        for (int seed = 1; seed <= 5; seed++)
        {
            var embaralhado = log.ToList();
            new RandomEngine(seed).Shuffle(embaralhado);
            reordenacoes.Add(embaralhado);
        }

        foreach (var reordenado in reordenacoes)
        {
            Assert.Equal(baseline, ProjetarPosse(EstatisticaAggregator.DerivarEstatisticasClubes(reordenado)));
        }
    }

    [Fact]
    public void DerivarEstatisticasJogadores_SubstituicoesEmCadeiaNaMesmaPartida_ReordenacoesProduzemMesmosMinutos()
    {
        // Correção pós-Sprint 9 (família BF9-2): a derivação de jogadores
        // agora processa o log em ORDEM CANÔNICA (EmOrdemCanonica). O caso
        // sensível é o jogador com MÚLTIPLAS substituições na mesma partida
        // (entra como substituto e depois sai): o minuto final é o do ÚLTIMO
        // evento de substituição na ordem de processamento — que, com a
        // iteração em ordem de chegada, dependia da ordem do log. Com a ordem
        // canônica, original e reordenado coincidem.
        var clube = ClubeParticipanteId.New();
        var p1 = JogadorId.From("p1");
        var p2 = JogadorId.From("p2");
        var p3 = JogadorId.From("p3");

        // Substituição 1 aos 10min: sai p1, entra p2 (p2 passa a estar em
        // campo, minutosExplicitos[p2]=80). Substituição 2 aos 20min: sai p2,
        // entra p3 → p2 é reescrito para 20min. Sob ordem de chegada
        // invertida, o antigo last-write-wins atribuiria 80min a p2 (bug de
        // ordem); a ordem canônica (cronológica por TimestampTick) fixa 20min.
        var log = new List<EventoDePartida>
        {
            CriarEvento(TipoEvento.Substituicao, 600_000, alvoId: p1,
                metadata: new Dictionary<string, object> { ["jogador_entrada"] = p2.Value.ToString("D") },
                clubeId: clube, descricao: "Substituicao: sai p1, entra p2.", matchId: 1),
            CriarEvento(TipoEvento.Substituicao, 1_200_000, alvoId: p2,
                metadata: new Dictionary<string, object> { ["jogador_entrada"] = p3.Value.ToString("D") },
                clubeId: clube, descricao: "Substituicao: sai p2, entra p3.", matchId: 1),
            CriarEvento(TipoEvento.Gol, 900_000, autorId: p2, clubeId: clube, descricao: "Gol de p2.", matchId: 1),
        };

        var baseline = ProjetarJogadores(EstatisticaAggregator.DerivarEstatisticasJogadores(log));

        // p1: 10min (sai aos 10min); p2: 20min (última substituição canônica
        // aos 20min — não 80min do last-write-wins invertido); p3: 70min
        // (entra aos 20min, joga até o fim).
        Assert.Equal(10, baseline.Single(t => t.JogadorId == p1).MinutosJogados);
        Assert.Equal(20, baseline.Single(t => t.JogadorId == p2).MinutosJogados);
        Assert.Equal(70, baseline.Single(t => t.JogadorId == p3).MinutosJogados);

        // Reversão total + embaralhamentos determinísticos (RN-30): todas as
        // permutações produzem as MESMAS estatísticas do log original.
        var reordenacoes = new List<List<EventoDePartida>> { Enumerable.Reverse(log).ToList() };
        for (int seed = 1; seed <= 5; seed++)
        {
            var embaralhado = log.ToList();
            new RandomEngine(seed).Shuffle(embaralhado);
            reordenacoes.Add(embaralhado);
        }

        foreach (var reordenado in reordenacoes)
        {
            Assert.Equal(baseline, ProjetarJogadores(EstatisticaAggregator.DerivarEstatisticasJogadores(reordenado)));
        }
    }

    /// <summary>
    /// Projeção da posse (ticks + percentual) por clube, ordenada por id,
    /// para comparação estrutural entre permutações do log (L9).
    /// </summary>
    private static IReadOnlyList<(ClubeParticipanteId ClubeId, long PosseTicksAcumulados, double PosseAproximadaPercentual)> ProjetarPosse(
        IReadOnlyDictionary<ClubeParticipanteId, EstatisticaClube> estatisticas) =>
        estatisticas
            .Select(e => (ClubeId: e.Key, PosseTicksAcumulados: e.Value.PosseTicksAcumulados, PosseAproximadaPercentual: e.Value.PosseAproximadaPercentual))
            .OrderBy(t => t.ClubeId.Value)
            .ToList();

    /// <summary>
    /// Projeção dos campos semânticos de <see cref="EstatisticaJogador"/>
    /// relevantes à ordem canônica (gols e minutos), ordenada por id, para
    /// comparação estrutural entre permutações do log (L9).
    /// </summary>
    private static IReadOnlyList<(JogadorId JogadorId, int Gols, int MinutosJogados)> ProjetarJogadores(
        IReadOnlyDictionary<JogadorId, EstatisticaJogador> estatisticas) =>
        estatisticas
            .Select(e => (JogadorId: e.Key, Gols: e.Value.Gols, MinutosJogados: e.Value.MinutosJogados))
            .OrderBy(t => t.JogadorId.Value)
            .ToList();
}
