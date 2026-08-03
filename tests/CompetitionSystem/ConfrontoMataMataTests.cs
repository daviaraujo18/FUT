using FutSimulator.CompetitionSystem;
using FutSimulator.MatchEngine;
using FutSimulator.Season;
using Xunit;

namespace FutSimulator.Tests.CompetitionSystem;

/// <summary>
/// Testes de aceite da Tarefa 7.10 (Sprint 7): <see cref="ConfrontoMataMata"/>
/// agrega os jogos de ida e volta (ou o jogo único) de um confronto de
/// mata-mata e calcula o placar agregado, sem usar gol fora como critério de
/// desempate (RN-22).
/// </summary>
public class ConfrontoMataMataTests
{
    private static Confronto CriarConfronto(
        ClubeParticipanteId mandanteId,
        ClubeParticipanteId visitanteId,
        FaseId faseId,
        int rodadaIndice) =>
        new(ConfrontoId.New(), mandanteId, visitanteId, "Copa do Brasil", faseId, rodadaIndice);

    private static MatchResult CriarResultado(int placarMandante, int placarVisitante) => new(
        placarFinal: new Score(placarMandante, placarVisitante),
        eventos: new List<EventoDePartida>(),
        motivoEncerramento: MotivoEncerramento.TempoNormal,
        totalTicksExecutados: 5400,
        duracaoReal: TimeSpan.FromMinutes(90));

    [Fact]
    public void PlacarAgregado_IdaEVolta_PlacaresConhecidos_DeterminaClassificadoCorretamente()
    {
        var faseId = FaseId.New();
        var clubeA = ClubeParticipanteId.New();
        var clubeB = ClubeParticipanteId.New();

        var jogo1 = CriarConfronto(clubeA, clubeB, faseId, rodadaIndice: 0); // ida: A manda
        jogo1.RegistrarResultado(CriarResultado(2, 0)); // A 2 x 0 B

        var confrontoMataMata = new ConfrontoMataMata(faseId, jogo1, jogoUnico: false);

        var jogo2 = CriarConfronto(clubeB, clubeA, faseId, rodadaIndice: 1); // volta: mando invertido, B manda
        jogo2.RegistrarResultado(CriarResultado(1, 0)); // B 1 x 0 A
        confrontoMataMata.RegistrarJogoDeVolta(jogo2);

        Assert.True(confrontoMataMata.ProntoParaApuracao);

        var (golsA, golsB) = confrontoMataMata.PlacarAgregado();
        Assert.Equal(2, golsA); // 2 (ida) + 0 (volta, visitante)
        Assert.Equal(1, golsB); // 0 (ida) + 1 (volta, mandante)

        Assert.False(confrontoMataMata.EmpateAgregado());
        Assert.Equal(clubeA, confrontoMataMata.Classificado());
    }

    [Fact]
    public void PlacarAgregado_EmpateNoAgregado_ClassificadoNuloEEmpateAgregadoVerdadeiro()
    {
        var faseId = FaseId.New();
        var clubeA = ClubeParticipanteId.New();
        var clubeB = ClubeParticipanteId.New();

        var jogo1 = CriarConfronto(clubeA, clubeB, faseId, rodadaIndice: 0);
        jogo1.RegistrarResultado(CriarResultado(1, 0)); // A 1 x 0 B

        var confrontoMataMata = new ConfrontoMataMata(faseId, jogo1, jogoUnico: false);

        var jogo2 = CriarConfronto(clubeB, clubeA, faseId, rodadaIndice: 1);
        jogo2.RegistrarResultado(CriarResultado(1, 0)); // B 1 x 0 A — agregado 1x1
        confrontoMataMata.RegistrarJogoDeVolta(jogo2);

        var (golsA, golsB) = confrontoMataMata.PlacarAgregado();
        Assert.Equal(1, golsA);
        Assert.Equal(1, golsB);
        Assert.True(confrontoMataMata.EmpateAgregado());
        Assert.Null(confrontoMataMata.Classificado());
    }

    [Fact]
    public void PlacarAgregado_GolForaNaoInflueNoResultado_ApenasSomaDeGolsDecide()
    {
        // A vence a ida em casa 1x0; B vence a volta em casa 2x1 (gol de A fora
        // de casa). No mundo real (com gol fora), B se classificaria; sem gol
        // fora (RN-22), o agregado é 2x2 (empate), forçando prorrogação.
        var faseId = FaseId.New();
        var clubeA = ClubeParticipanteId.New();
        var clubeB = ClubeParticipanteId.New();

        var jogo1 = CriarConfronto(clubeA, clubeB, faseId, rodadaIndice: 0);
        jogo1.RegistrarResultado(CriarResultado(1, 0)); // A 1 x 0 B

        var confrontoMataMata = new ConfrontoMataMata(faseId, jogo1, jogoUnico: false);

        var jogo2 = CriarConfronto(clubeB, clubeA, faseId, rodadaIndice: 1);
        jogo2.RegistrarResultado(CriarResultado(2, 1)); // B 2 x 1 A (A marcou fora)
        confrontoMataMata.RegistrarJogoDeVolta(jogo2);

        var (golsA, golsB) = confrontoMataMata.PlacarAgregado();
        Assert.Equal(2, golsA); // 1 (ida) + 1 (volta, visitante)
        Assert.Equal(2, golsB); // 0 (ida) + 2 (volta, mandante)
        Assert.True(confrontoMataMata.EmpateAgregado());
        Assert.Null(confrontoMataMata.Classificado()); // nunca resolvido por gol fora
    }

    [Fact]
    public void JogoUnico_NaoExigeSegundoJogo_PlacarAgregadoEhOPlacarDoJogoUnico()
    {
        var faseId = FaseId.New();
        var clubeA = ClubeParticipanteId.New();
        var clubeB = ClubeParticipanteId.New();

        var jogoUnico = CriarConfronto(clubeA, clubeB, faseId, rodadaIndice: 0);
        jogoUnico.RegistrarResultado(CriarResultado(3, 1));

        var confrontoMataMata = new ConfrontoMataMata(faseId, jogoUnico, jogoUnico: true);

        Assert.True(confrontoMataMata.ProntoParaApuracao);
        Assert.Null(confrontoMataMata.Jogo2);

        var (golsA, golsB) = confrontoMataMata.PlacarAgregado();
        Assert.Equal(3, golsA);
        Assert.Equal(1, golsB);
        Assert.Equal(clubeA, confrontoMataMata.Classificado());
    }

    [Fact]
    public void JogoUnico_RegistrarJogoDeVolta_LancaExcecao()
    {
        var faseId = FaseId.New();
        var clubeA = ClubeParticipanteId.New();
        var clubeB = ClubeParticipanteId.New();

        var jogoUnico = CriarConfronto(clubeA, clubeB, faseId, rodadaIndice: 0);
        jogoUnico.RegistrarResultado(CriarResultado(1, 1));

        var confrontoMataMata = new ConfrontoMataMata(faseId, jogoUnico, jogoUnico: true);

        var segundoJogo = CriarConfronto(clubeB, clubeA, faseId, rodadaIndice: 1);
        segundoJogo.RegistrarResultado(CriarResultado(0, 0));

        Assert.Throws<InvalidOperationException>(() => confrontoMataMata.RegistrarJogoDeVolta(segundoJogo));
    }

    [Fact]
    public void PlacarAgregado_AntesDeAmbosJogosEncerrados_LancaExcecao()
    {
        var faseId = FaseId.New();
        var clubeA = ClubeParticipanteId.New();
        var clubeB = ClubeParticipanteId.New();

        var jogo1 = CriarConfronto(clubeA, clubeB, faseId, rodadaIndice: 0);
        jogo1.RegistrarResultado(CriarResultado(1, 0));

        var confrontoMataMata = new ConfrontoMataMata(faseId, jogo1, jogoUnico: false);

        // Jogo de volta ainda não registrado.
        Assert.False(confrontoMataMata.ProntoParaApuracao);
        Assert.Throws<InvalidOperationException>(() => confrontoMataMata.PlacarAgregado());
    }

    [Fact]
    public void RegistrarJogoDeVolta_MandoNaoInvertido_LancaExcecao()
    {
        var faseId = FaseId.New();
        var clubeA = ClubeParticipanteId.New();
        var clubeB = ClubeParticipanteId.New();

        var jogo1 = CriarConfronto(clubeA, clubeB, faseId, rodadaIndice: 0);
        jogo1.RegistrarResultado(CriarResultado(1, 0));

        var confrontoMataMata = new ConfrontoMataMata(faseId, jogo1, jogoUnico: false);

        // Mando não invertido: A continua mandante no "jogo de volta" — inválido.
        var jogo2Invalido = CriarConfronto(clubeA, clubeB, faseId, rodadaIndice: 1);
        jogo2Invalido.RegistrarResultado(CriarResultado(0, 0));

        Assert.Throws<ArgumentException>(() => confrontoMataMata.RegistrarJogoDeVolta(jogo2Invalido));
    }

    [Fact]
    public void Construtor_JogoDeIdaDeOutraFase_LancaExcecao()
    {
        var faseId = FaseId.New();
        var outraFaseId = FaseId.New();
        var clubeA = ClubeParticipanteId.New();
        var clubeB = ClubeParticipanteId.New();

        var jogo1 = CriarConfronto(clubeA, clubeB, outraFaseId, rodadaIndice: 0);

        Assert.Throws<ArgumentException>(() => new ConfrontoMataMata(faseId, jogo1, jogoUnico: false));
    }
}
