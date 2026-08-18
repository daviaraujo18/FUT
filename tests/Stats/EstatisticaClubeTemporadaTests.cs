using FutSimulator.CompetitionSystem;
using FutSimulator.MatchEngine;
using FutSimulator.Season;
using FutSimulator.Stats;
using Xunit;

namespace FutSimulator.Tests.Stats;

/// <summary>
/// Testes da Tarefa 9.3 — <c>EstatisticaClubeTemporada</c> agrega as
/// estatísticas coletivas de cada clube ao longo de toda a temporada (gols
/// pró/contra totais, saldo, finalizações, escanteios, faltas, posse média)
/// exclusivamente do log agregado de <c>EventoDePartida</c>, via
/// <see cref="EstatisticaAggregator.DerivarEstatisticasClubes"/> (reaproveitado
/// sem reimplementação, segmentado por <c>MatchId</c> internamente — ADR-009/L15),
/// e calcula o aproveitamento a partir da <see cref="Classificacao"/> do
/// Brasileirão já existente (Sprint 7) — sem duplicar cálculo de pontos
/// (RF-08, RN-09, RN-30).
/// </summary>
public class EstatisticaClubeTemporadaTests
{
    private static EventoDePartida CriarEvento(
        TipoEvento tipo,
        long timestamp,
        ClubeParticipanteId? clubeId = null,
        string descricao = "Evento",
        ulong matchId = 0)
    {
        return new EventoDePartida(
            timestampTick: timestamp,
            tipo: tipo,
            autorId: null,
            alvoId: null,
            clubeId: clubeId,
            posX: 50,
            posY: 34,
            descricao: descricao,
            metadata: null,
            matchId: matchId);
    }

    /// <summary>
    /// Id de clube determinístico a partir do nome (mesmo padrão de
    /// <c>JogadorId.From</c>) — a fixture e as asserções reutilizam o mesmo
    /// nome para obter o mesmo <see cref="ClubeParticipanteId"/> (RN-30).
    /// </summary>
    private static ClubeParticipanteId ClubeIdFixo(string nome)
    {
        var hash = System.Security.Cryptography.MD5.HashData(
            System.Text.Encoding.UTF8.GetBytes("ClubeParticipanteId:" + nome));
        return new ClubeParticipanteId(new Guid(hash));
    }

    /// <summary>
    /// Log conhecido de uma temporada de 3 partidas e 4 clubes, com totais
    /// manuais por partida:
    /// Partida 1 (MatchId 1): A 2 x 1 B — A: 3 finalizações, 0 escanteios, 2 faltas, posse 6000ms;
    ///                                   B: 1 finalização, 2 escanteios, 1 falta, posse 3000ms.
    /// Partida 2 (MatchId 2): B 1 x 3 C — B: 2 finalizações, 1 escanteio, 1 falta, posse 4000ms;
    ///                                   C: 4 finalizações, 0 escanteios, 3 faltas, posse 2000ms.
    /// Partida 3 (MatchId 3): C 0 x 2 D — C: 1 finalização, 1 escanteio, 2 faltas, posse 3000ms;
    ///                                   D: 2 finalizações, 3 escanteios, 0 faltas, posse 9000ms.
    /// Totais de temporada (soma manual): A: GP 2, GC 1, saldo +1, posse 6000;
    /// B: GP 2, GC 5, saldo -3, posse 7000; C: GP 3, GC 3, saldo 0, posse 5000;
    /// D: GP 2, GC 0, saldo +2, posse 9000. Total de posse: 27000ms.
    /// </summary>
    private static List<EventoDePartida> CriarLogDeTemporadaConhecida()
    {
        var clubeA = ClubeIdFixo("clube_a");
        var clubeB = ClubeIdFixo("clube_b");
        var clubeC = ClubeIdFixo("clube_c");
        var clubeD = ClubeIdFixo("clube_d");

        return new List<EventoDePartida>
        {
            // Partida 1 (MatchId 1): A 2 x 1 B.
            CriarEvento(TipoEvento.Posse, 0, clubeA, "Posse: A.", matchId: 1),
            CriarEvento(TipoEvento.Finalizacao, 700, clubeA, "Finalização de A.", matchId: 1),
            CriarEvento(TipoEvento.Gol, 1000, clubeA, "Gol de A.", matchId: 1),
            CriarEvento(TipoEvento.Finalizacao, 1500, clubeA, "Finalização de A.", matchId: 1),
            CriarEvento(TipoEvento.Falta, 1800, clubeA, "Falta de A.", matchId: 1),
            CriarEvento(TipoEvento.Gol, 2000, clubeA, "Gol de A.", matchId: 1),
            CriarEvento(TipoEvento.Escanteio, 2500, clubeB, "Escanteio de B.", matchId: 1),
            CriarEvento(TipoEvento.Falta, 3000, clubeA, "Falta de A.", matchId: 1),
            CriarEvento(TipoEvento.Finalizacao, 3500, clubeA, "Finalização de A.", matchId: 1),
            CriarEvento(TipoEvento.Gol, 4000, clubeB, "Gol de B.", matchId: 1),
            CriarEvento(TipoEvento.Finalizacao, 4500, clubeB, "Finalização de B.", matchId: 1),
            CriarEvento(TipoEvento.Escanteio, 5200, clubeB, "Escanteio de B.", matchId: 1),
            CriarEvento(TipoEvento.Falta, 5500, clubeB, "Falta de B.", matchId: 1),
            CriarEvento(TipoEvento.Posse, 6000, clubeB, "Posse: B.", matchId: 1),
            CriarEvento(TipoEvento.ApitoFinal, 9000, descricao: "Fim de jogo.", matchId: 1),

            // Partida 2 (MatchId 2): B 1 x 3 C.
            CriarEvento(TipoEvento.Posse, 0, clubeB, "Posse: B.", matchId: 2),
            CriarEvento(TipoEvento.Gol, 1000, clubeC, "Gol de C.", matchId: 2),
            CriarEvento(TipoEvento.Finalizacao, 1200, clubeC, "Finalização de C.", matchId: 2),
            CriarEvento(TipoEvento.Gol, 2000, clubeC, "Gol de C.", matchId: 2),
            CriarEvento(TipoEvento.Finalizacao, 2200, clubeC, "Finalização de C.", matchId: 2),
            CriarEvento(TipoEvento.Falta, 2500, clubeC, "Falta de C.", matchId: 2),
            CriarEvento(TipoEvento.Gol, 3000, clubeB, "Gol de B.", matchId: 2),
            CriarEvento(TipoEvento.Falta, 3200, clubeB, "Falta de B.", matchId: 2),
            CriarEvento(TipoEvento.Finalizacao, 3500, clubeB, "Finalização de B.", matchId: 2),
            CriarEvento(TipoEvento.Escanteio, 3800, clubeB, "Escanteio de B.", matchId: 2),
            CriarEvento(TipoEvento.Posse, 4000, clubeC, "Posse: C.", matchId: 2),
            CriarEvento(TipoEvento.Falta, 4200, clubeC, "Falta de C.", matchId: 2),
            CriarEvento(TipoEvento.Finalizacao, 4500, clubeC, "Finalização de C.", matchId: 2),
            CriarEvento(TipoEvento.Finalizacao, 4800, clubeC, "Finalização de C.", matchId: 2),
            CriarEvento(TipoEvento.Gol, 5000, clubeC, "Gol de C.", matchId: 2),
            CriarEvento(TipoEvento.Falta, 5200, clubeC, "Falta de C.", matchId: 2),
            CriarEvento(TipoEvento.Finalizacao, 5500, clubeB, "Finalização de B.", matchId: 2),
            CriarEvento(TipoEvento.ApitoFinal, 6000, descricao: "Fim de jogo.", matchId: 2),

            // Partida 3 (MatchId 3): C 0 x 2 D.
            CriarEvento(TipoEvento.Posse, 0, clubeC, "Posse: C.", matchId: 3),
            CriarEvento(TipoEvento.Gol, 1000, clubeD, "Gol de D.", matchId: 3),
            CriarEvento(TipoEvento.Finalizacao, 1200, clubeD, "Finalização de D.", matchId: 3),
            CriarEvento(TipoEvento.Escanteio, 1500, clubeD, "Escanteio de D.", matchId: 3),
            CriarEvento(TipoEvento.Falta, 2000, clubeC, "Falta de C.", matchId: 3),
            CriarEvento(TipoEvento.Gol, 3000, clubeD, "Gol de D.", matchId: 3),
            CriarEvento(TipoEvento.Posse, 3000, clubeD, "Posse: D.", matchId: 3),
            CriarEvento(TipoEvento.Escanteio, 3200, clubeC, "Escanteio de C.", matchId: 3),
            CriarEvento(TipoEvento.Finalizacao, 3500, clubeD, "Finalização de D.", matchId: 3),
            CriarEvento(TipoEvento.Falta, 3800, clubeC, "Falta de C.", matchId: 3),
            CriarEvento(TipoEvento.Escanteio, 4000, clubeD, "Escanteio de D.", matchId: 3),
            CriarEvento(TipoEvento.Finalizacao, 4200, clubeC, "Finalização de C.", matchId: 3),
            CriarEvento(TipoEvento.Escanteio, 5000, clubeD, "Escanteio de D.", matchId: 3),
            CriarEvento(TipoEvento.ApitoFinal, 12_000, descricao: "Fim de jogo.", matchId: 3),
        };
    }

    [Fact]
    public void Derivar_LogDeTemporadaConhecida_SomaDeGolsProContraESaldoBateComSomaManualPorPartida()
    {
        var log = CriarLogDeTemporadaConhecida();
        var clubeA = ClubeIdFixo("clube_a");
        var clubeB = ClubeIdFixo("clube_b");
        var clubeC = ClubeIdFixo("clube_c");
        var clubeD = ClubeIdFixo("clube_d");

        var resultado = EstatisticaClubeTemporada.Derivar(log);

        // Soma manual por partida: A 2x1 B (P1); B 1x3 C (P2); C 0x2 D (P3).
        Assert.Equal(2, resultado[clubeA].GolsPro);
        Assert.Equal(1, resultado[clubeA].GolsContra);
        Assert.Equal(1, resultado[clubeA].SaldoGols);

        // B jogou as duas primeiras partidas: 1+1 gols pró; 2 (de A) + 3 (de C) contra.
        Assert.Equal(2, resultado[clubeB].GolsPro);
        Assert.Equal(5, resultado[clubeB].GolsContra);
        Assert.Equal(-3, resultado[clubeB].SaldoGols);

        // C jogou as duas últimas partidas: 3 gols pró; 1 (de B) + 2 (de D) contra.
        Assert.Equal(3, resultado[clubeC].GolsPro);
        Assert.Equal(3, resultado[clubeC].GolsContra);
        Assert.Equal(0, resultado[clubeC].SaldoGols);

        Assert.Equal(2, resultado[clubeD].GolsPro);
        Assert.Equal(0, resultado[clubeD].GolsContra);
        Assert.Equal(2, resultado[clubeD].SaldoGols);
    }

    [Fact]
    public void Derivar_LogDeTemporadaConhecida_FinalizacoesEscanteiosEFaltasSomadosEntrePartidas()
    {
        var log = CriarLogDeTemporadaConhecida();
        var clubeA = ClubeIdFixo("clube_a");
        var clubeB = ClubeIdFixo("clube_b");
        var clubeC = ClubeIdFixo("clube_c");
        var clubeD = ClubeIdFixo("clube_d");

        var resultado = EstatisticaClubeTemporada.Derivar(log);

        Assert.Equal(3, resultado[clubeA].Finalizacoes);
        Assert.Equal(0, resultado[clubeA].Escanteios);
        Assert.Equal(2, resultado[clubeA].Faltas);

        Assert.Equal(3, resultado[clubeB].Finalizacoes); // 1 (P1) + 2 (P2)
        Assert.Equal(3, resultado[clubeB].Escanteios); // 2 (P1) + 1 (P2)
        Assert.Equal(2, resultado[clubeB].Faltas); // 1 (P1) + 1 (P2)

        Assert.Equal(5, resultado[clubeC].Finalizacoes); // 4 (P2) + 1 (P3)
        Assert.Equal(1, resultado[clubeC].Escanteios); // 1 (P3)
        Assert.Equal(5, resultado[clubeC].Faltas); // 3 (P2) + 2 (P3)

        Assert.Equal(2, resultado[clubeD].Finalizacoes);
        Assert.Equal(3, resultado[clubeD].Escanteios);
        Assert.Equal(0, resultado[clubeD].Faltas);
    }

    [Fact]
    public void Derivar_LogDeTemporadaConhecida_PosseMediaPercentualBateComCalculoManual()
    {
        var log = CriarLogDeTemporadaConhecida();
        var clubeA = ClubeIdFixo("clube_a");
        var clubeB = ClubeIdFixo("clube_b");
        var clubeC = ClubeIdFixo("clube_c");
        var clubeD = ClubeIdFixo("clube_d");

        var resultado = EstatisticaClubeTemporada.Derivar(log);

        // Total de ticks de posse da temporada: 6000 + 7000 + 5000 + 9000 = 27000.
        // A: 6000/27000 = 2/9; B: 7000/27000 = 7/27; C: 5000/27000 = 5/27; D: 9000/27000 = 1/3
        // — em percentual (0-100), mesmo domínio de EstatisticaClube.PosseAproximadaPercentual.
        Assert.Equal(2.0 / 9.0 * 100, resultado[clubeA].PosseMediaPercentual, precision: 2);
        Assert.Equal(7.0 / 27.0 * 100, resultado[clubeB].PosseMediaPercentual, precision: 2);
        Assert.Equal(5.0 / 27.0 * 100, resultado[clubeC].PosseMediaPercentual, precision: 2);
        Assert.Equal(1.0 / 3.0 * 100, resultado[clubeD].PosseMediaPercentual, precision: 2);
    }

    [Fact]
    public void Derivar_ComClassificacaoConhecida_AproveitamentoBateComCalculoManual()
    {
        var log = CriarLogDeTemporadaConhecida();
        var clubeA = ClubeIdFixo("clube_a");
        var clubeD = ClubeIdFixo("clube_d");

        // Classificação conhecida (fixture determinística): A jogou 4 jogos
        // (V 2x0, V 1x0, E 1x1, D 0x2 → 7 pontos de 12 possíveis); D jogou 2
        // jogos (V 1x0, D 0x1 → 3 pontos de 6 possíveis). Os pontos esperados
        // são calculados manualmente no teste — nunca lidos da Classificacao.
        var classificacoes = new Dictionary<ClubeParticipanteId, Classificacao>
        {
            [clubeA] = Classificacao.Inicial(clubeA)
                .RegistrarPartida(2, 0)
                .RegistrarPartida(1, 0)
                .RegistrarPartida(1, 1)
                .RegistrarPartida(0, 2),
            [clubeD] = Classificacao.Inicial(clubeD)
                .RegistrarPartida(1, 0)
                .RegistrarPartida(0, 1),
        };

        var resultado = EstatisticaClubeTemporada.Derivar(log, classificacoes);

        Assert.Equal(7, resultado[clubeA].Pontos);
        Assert.Equal(4, resultado[clubeA].JogosDisputados);
        Assert.Equal(7 * 100.0 / 12, resultado[clubeA].AproveitamentoPercentual, precision: 2);

        Assert.Equal(3, resultado[clubeD].Pontos);
        Assert.Equal(2, resultado[clubeD].JogosDisputados);
        Assert.Equal(3 * 100.0 / 6, resultado[clubeD].AproveitamentoPercentual, precision: 2);
    }

    [Fact]
    public void Derivar_ClassificacaoFaseRealDoBrasileirao_AproveitamentoBateComClassificacaoFinalConhecida()
    {
        // Integração com a Sprint 7: a classificação é produzida por uma
        // ClassificacaoFase real (ClassificacaoFase.RegistrarConfrontoEncerrado
        // → Stats.ClassificacaoCalculator) — exatamente o caminho de produção
        // que o aproveitamento da Tarefa 9.3 deve consumir.
        var faseId = FaseId.New();
        var classificacaoFase = new ClassificacaoFase(faseId);
        var clubeA = ClubeIdFixo("clube_a");
        var clubeB = ClubeIdFixo("clube_b");
        var clubeC = ClubeIdFixo("clube_c");
        var clubeD = ClubeIdFixo("clube_d");

        // Fixture determinística de 3 confrontos: A 2x0 B; C 1x1 D; B 0x3 A.
        // Classificação final: A 6 pts/2 jogos (100%); B 0 pts/2 jogos (0%);
        // C 1 pt/1 jogo (33,33%); D 1 pt/1 jogo (33,33%).
        var confronto1 = CriarConfronto(clubeA, clubeB, faseId);
        RegistraConfronto(confronto1, placarMandante: 2, placarVisitante: 0);
        classificacaoFase.RegistrarConfrontoEncerrado(confronto1, CriarResultado(2, 0));

        var confronto2 = CriarConfronto(clubeC, clubeD, faseId);
        RegistraConfronto(confronto2, placarMandante: 1, placarVisitante: 1);
        classificacaoFase.RegistrarConfrontoEncerrado(confronto2, CriarResultado(1, 1));

        var confronto3 = CriarConfronto(clubeB, clubeA, faseId);
        RegistraConfronto(confronto3, placarMandante: 0, placarVisitante: 3);
        classificacaoFase.RegistrarConfrontoEncerrado(confronto3, CriarResultado(0, 3));

        var resultado = EstatisticaClubeTemporada.Derivar(CriarLogDeTemporadaConhecida(), classificacaoFase.Classificacoes);

        Assert.Equal(6, resultado[clubeA].Pontos);
        Assert.Equal(2, resultado[clubeA].JogosDisputados);
        Assert.Equal(100.0, resultado[clubeA].AproveitamentoPercentual, precision: 2);

        Assert.Equal(0, resultado[clubeB].Pontos);
        Assert.Equal(2, resultado[clubeB].JogosDisputados);
        Assert.Equal(0.0, resultado[clubeB].AproveitamentoPercentual, precision: 2);

        Assert.Equal(1, resultado[clubeC].Pontos);
        Assert.Equal(1, resultado[clubeC].JogosDisputados);
        Assert.Equal(1 * 100.0 / 3, resultado[clubeC].AproveitamentoPercentual, precision: 2);

        Assert.Equal(1, resultado[clubeD].Pontos);
        Assert.Equal(1, resultado[clubeD].JogosDisputados);
        Assert.Equal(1 * 100.0 / 3, resultado[clubeD].AproveitamentoPercentual, precision: 2);
    }

    [Fact]
    public void Derivar_ClubeSemEntradaNaClassificacao_PontosEAproveitamentoZerados()
    {
        var log = CriarLogDeTemporadaConhecida();
        var clubeA = ClubeIdFixo("clube_a");
        var clubeB = ClubeIdFixo("clube_b");

        // Apenas A entra na classificação — B permanece sem entrada (ex.:
        // clube que só disputou Copa/Libertadores nesta temporada).
        var classificacoes = new Dictionary<ClubeParticipanteId, Classificacao>
        {
            [clubeA] = Classificacao.Inicial(clubeA).RegistrarPartida(1, 0),
        };

        var resultado = EstatisticaClubeTemporada.Derivar(log, classificacoes);

        // Estatísticas de jogo permanecem preenchidas (derivadas do log)...
        Assert.Equal(2, resultado[clubeB].GolsPro);

        // ...mas aproveitamento fica zerado — nunca divisão por zero, nunca fantasma de pontos.
        Assert.Equal(0, resultado[clubeB].Pontos);
        Assert.Equal(0, resultado[clubeB].JogosDisputados);
        Assert.Equal(0.0, resultado[clubeB].AproveitamentoPercentual, precision: 2);
    }

    [Fact]
    public void Derivar_MesmoLogEmOrdemDiferente_ProduzMesmoResultado()
    {
        var log = CriarLogDeTemporadaConhecida();
        var clubeA = ClubeIdFixo("clube_a");
        var clubeD = ClubeIdFixo("clube_d");

        var classificacoes = new Dictionary<ClubeParticipanteId, Classificacao>
        {
            [clubeA] = Classificacao.Inicial(clubeA).RegistrarPartida(1, 0),
            [clubeD] = Classificacao.Inicial(clubeD).RegistrarPartida(0, 1),
        };

        var original = EstatisticaClubeTemporada.Derivar(log, classificacoes);

        // Embaralha o log com seed fixa — muda a ordem de chegada dos eventos
        // (e a ordem de inserção dos dicionários internos), mas não o conteúdo
        // semântico. O resultado deve permanecer idêntico: derivação pura,
        // comutativa, segmentada por MatchId e com agregação 100% delegada ao
        // EstatisticaAggregator (RN-09, RN-30).
        var rng = new Random(42);
        var embaralhado = log.OrderBy(_ => rng.Next()).ToList();

        var emOrdemDiferente = EstatisticaClubeTemporada.Derivar(embaralhado, classificacoes);

        // Record struct compara por valor (incluindo os doubles); a ordem do
        // dicionário não é garantida, então projeta listas ordenadas por ClubeId.
        Assert.Equal(
            original.Values.OrderBy(e => e.ClubeId.Value),
            emOrdemDiferente.Values.OrderBy(e => e.ClubeId.Value));
    }

    [Fact]
    public void Derivar_LogVazio_ResultadoVazio()
    {
        var resultado = EstatisticaClubeTemporada.Derivar(new List<EventoDePartida>());

        Assert.Empty(resultado);
    }

    [Fact]
    public void Derivar_LogNulo_LancaArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => EstatisticaClubeTemporada.Derivar(null!));
    }

    [Fact]
    public void ComAproveitamento_ClassificacaoDeOutroClube_LancaArgumentException()
    {
        var clubeA = ClubeIdFixo("clube_a");
        var clubeB = ClubeIdFixo("clube_b");

        var estatistica = new EstatisticaClubeTemporada(clubeA);
        var classificacaoDeOutroClube = Classificacao.Inicial(clubeB).RegistrarPartida(1, 0);

        Assert.Throws<ArgumentException>(() => estatistica.ComAproveitamento(classificacaoDeOutroClube));
    }

    [Fact]
    public void ComAproveitamento_ClassificacaoSemJogos_AproveitamentoZero()
    {
        var clubeA = ClubeIdFixo("clube_a");

        var estatistica = new EstatisticaClubeTemporada(clubeA, golsPro: 5, golsContra: 2);
        var classificacaoSemJogos = Classificacao.Inicial(clubeA);

        var comAproveitamento = estatistica.ComAproveitamento(classificacaoSemJogos);

        Assert.Equal(0, comAproveitamento.Pontos);
        Assert.Equal(0, comAproveitamento.JogosDisputados);
        Assert.Equal(0.0, comAproveitamento.AproveitamentoPercentual, precision: 2);

        // Estatísticas de jogo preservadas.
        Assert.Equal(5, comAproveitamento.GolsPro);
        Assert.Equal(2, comAproveitamento.GolsContra);
    }

    private static Confronto CriarConfronto(
        ClubeParticipanteId mandanteId,
        ClubeParticipanteId visitanteId,
        FaseId faseId) =>
        new(ConfrontoId.New(), mandanteId, visitanteId, "Brasileirão", faseId, rodadaIndice: 0);

    private static void RegistraConfronto(Confronto confronto, int placarMandante, int placarVisitante)
    {
        confronto.RegistrarResultado(CriarResultado(placarMandante, placarVisitante));
    }

    private static MatchResult CriarResultado(int placarMandante, int placarVisitante) => new(
        placarFinal: new Score(placarMandante, placarVisitante),
        eventos: new List<EventoDePartida>(),
        motivoEncerramento: MotivoEncerramento.TempoNormal,
        totalTicksExecutados: 5400,
        duracaoReal: TimeSpan.FromMinutes(90));
}
