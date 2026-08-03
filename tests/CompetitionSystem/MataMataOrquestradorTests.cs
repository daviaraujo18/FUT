using FutSimulator.Core;
using FutSimulator.CompetitionSystem;
using FutSimulator.MatchEngine;
using FutSimulator.Season;
using FutSimulator.World;
using Xunit;

namespace FutSimulator.Tests.CompetitionSystem;

/// <summary>
/// Testes de aceite da Tarefa 7.11 (Sprint 7): <see cref="MataMataOrquestrador"/>
/// aciona a Match Engine já existente (<c>KnockoutRulesHandler</c>, Sprint 5)
/// para resolver um <see cref="ConfrontoMataMata"/> com placar agregado
/// empatado, sem reimplementar prorrogação/pênaltis (RN-22).
/// </summary>
public class MataMataOrquestradorTests
{
    /// <summary>
    /// Dublê de <see cref="IMatchEngine"/> que apenas captura a chamada
    /// (incluindo o <see cref="KnockoutRules"/> recebido) e devolve um
    /// <see cref="MatchResult"/> pré-configurado — usado para verificar que o
    /// orquestrador aciona a Match Engine corretamente, sem reimplementar
    /// nem re-testar a lógica interna de prorrogação/pênaltis já validada na
    /// Sprint 5.
    /// </summary>
    private sealed class MatchEngineSpy : IMatchEngine
    {
        public MatchSetupRequest? RequestRecebido { get; private set; }
        public KnockoutRules? KnockoutRulesRecebido { get; private set; }
        public int ChamadasExecutarPartida { get; private set; }

        private readonly MatchResult _resultado;

        public MatchEngineSpy(MatchResult resultado)
        {
            _resultado = resultado;
        }

        public MatchResult ExecutarPartida(
            MatchSetupRequest request,
            Formacao formacaoMandante,
            Formacao formacaoVisitante,
            IRandomEngine matchEngine,
            IEventBus eventBus,
            KnockoutRules? knockoutRules = null,
            bool modoDebug = false)
        {
            ChamadasExecutarPartida++;
            RequestRecebido = request;
            KnockoutRulesRecebido = knockoutRules;
            return _resultado;
        }
    }

    private static readonly KnockoutRules RegrasMataMata = new(
        TemProrrogacao: true, TemPenaltis: true, GolForaDesempata: false, MinutosProrrogacao: 30);

    private static Confronto CriarConfronto(
        ClubeParticipanteId mandanteId, ClubeParticipanteId visitanteId, FaseId faseId, int rodadaIndice) =>
        new(ConfrontoId.New(), mandanteId, visitanteId, "Copa do Brasil", faseId, rodadaIndice);

    private static MatchResult CriarResultadoEncerrado(int placarMandante, int placarVisitante) => new(
        placarFinal: new Score(placarMandante, placarVisitante),
        eventos: new List<EventoDePartida>(),
        motivoEncerramento: MotivoEncerramento.TempoNormal,
        totalTicksExecutados: 5400,
        duracaoReal: TimeSpan.FromMinutes(90));

    private static (Formacao Mandante, Formacao Visitante) CriarFormacoes() =>
        (Formacao.Criar("4-4-2").Value, Formacao.Criar("4-4-2").Value);

    private static Escalacao CriarEscalacao(string prefixo)
    {
        var titulares = new JogadorId[11];
        for (int i = 0; i < 11; i++)
            titulares[i] = JogadorId.From($"{prefixo}_t_{i}");

        var reservas = new JogadorId[9];
        for (int i = 0; i < 9; i++)
            reservas[i] = JogadorId.From($"{prefixo}_r_{i}");

        return Escalacao.Criar(titulares, reservas, titulares[0]).Value;
    }

    private static ConfrontoMataMata CriarConfrontoMataMataEmpatado(
        out ClubeParticipanteId clubeA, out ClubeParticipanteId clubeB, out FaseId faseId)
    {
        faseId = FaseId.New();
        clubeA = ClubeParticipanteId.New();
        clubeB = ClubeParticipanteId.New();

        var jogo1 = CriarConfronto(clubeA, clubeB, faseId, rodadaIndice: 0);
        jogo1.RegistrarResultado(CriarResultadoEncerrado(1, 0)); // A 1 x 0 B

        var confrontoMataMata = new ConfrontoMataMata(faseId, jogo1, jogoUnico: false);

        var jogo2 = CriarConfronto(clubeB, clubeA, faseId, rodadaIndice: 1);
        jogo2.RegistrarResultado(CriarResultadoEncerrado(1, 0)); // B 1 x 0 A — agregado 1x1
        confrontoMataMata.RegistrarJogoDeVolta(jogo2);

        Assert.True(confrontoMataMata.EmpateAgregado());
        return confrontoMataMata;
    }

    private static MatchSetupRequest CriarRequestDesempate(ClubeParticipanteId mandanteId, ClubeParticipanteId visitanteId) =>
        new(
            MandanteId: mandanteId,
            VisitanteId: visitanteId,
            EscalacaoMandante: CriarEscalacao("mand"),
            EscalacaoVisitante: CriarEscalacao("vis"),
            TeamIdentityMandante: TeamIdentity.Default,
            TeamIdentityVisitante: TeamIdentity.Default,
            MatchSeed: 999UL,
            PartidaIndex: 0);

    [Fact]
    public void ResolverEmpateAgregado_AgregadoEmpatado_AcionaMatchEngineComKnockoutRulesAtivo()
    {
        var confronto = CriarConfrontoMataMataEmpatado(out var clubeA, out var clubeB, out _);
        var request = CriarRequestDesempate(clubeA, clubeB);
        var (formMand, formVis) = CriarFormacoes();

        var resultado = CriarResultadoDecididoNosPenaltis(placarPenaltisMandanteVence: true);
        var spy = new MatchEngineSpy(resultado);
        var orquestrador = new MataMataOrquestrador(spy);

        orquestrador.ResolverEmpateAgregado(
            confronto, RegrasMataMata, request, formMand, formVis, new RandomEngine(1), new InProcessEventBus());

        Assert.Equal(1, spy.ChamadasExecutarPartida);
        Assert.NotNull(spy.KnockoutRulesRecebido);
        Assert.True(spy.KnockoutRulesRecebido!.TemProrrogacao);
        Assert.True(spy.KnockoutRulesRecebido!.TemPenaltis);
        Assert.False(spy.KnockoutRulesRecebido!.GolForaDesempata);
        Assert.Equal(request.MandanteId, spy.RequestRecebido!.Value.MandanteId);
        Assert.Equal(request.VisitanteId, spy.RequestRecebido!.Value.VisitanteId);
    }

    private static MatchResult CriarResultadoDecididoNosPenaltis(bool placarPenaltisMandanteVence) => new(
        placarFinal: new Score(1, 1), // agregado da própria partida de desempate também empatado
        eventos: new List<EventoDePartida>(),
        motivoEncerramento: MotivoEncerramento.Penaltis,
        totalTicksExecutados: 6000,
        duracaoReal: TimeSpan.FromMinutes(120),
        placarPenaltis: placarPenaltisMandanteVence ? "5x4" : "4x5");

    [Fact]
    public void ResolverEmpateAgregado_ResultadoDecididoNosPenaltis_ClassificadoEhOVencedorDosPenaltis()
    {
        var confronto = CriarConfrontoMataMataEmpatado(out var clubeA, out var clubeB, out _);
        var request = CriarRequestDesempate(clubeA, clubeB); // A manda a partida de desempate
        var (formMand, formVis) = CriarFormacoes();

        var resultado = CriarResultadoDecididoNosPenaltis(placarPenaltisMandanteVence: true); // A (mandante) vence
        var spy = new MatchEngineSpy(resultado);
        var orquestrador = new MataMataOrquestrador(spy);

        var retornado = orquestrador.ResolverEmpateAgregado(
            confronto, RegrasMataMata, request, formMand, formVis, new RandomEngine(1), new InProcessEventBus());

        Assert.Equal(resultado, retornado);
        Assert.Equal(clubeA, confronto.ClassificadoPorDesempate);
        Assert.Equal(clubeA, confronto.ClassificadoFinal());
    }

    [Fact]
    public void ResolverEmpateAgregado_ResultadoDecididoNosPenaltis_VisitanteVencedor_ClassificadoEhOVisitante()
    {
        var confronto = CriarConfrontoMataMataEmpatado(out var clubeA, out var clubeB, out _);
        var request = CriarRequestDesempate(clubeA, clubeB); // A manda, B visita

        var resultado = CriarResultadoDecididoNosPenaltis(placarPenaltisMandanteVence: false); // B (visitante) vence
        var spy = new MatchEngineSpy(resultado);
        var orquestrador = new MataMataOrquestrador(spy);
        var (formMand, formVis) = CriarFormacoes();

        orquestrador.ResolverEmpateAgregado(
            confronto, RegrasMataMata, request, formMand, formVis, new RandomEngine(1), new InProcessEventBus());

        Assert.Equal(clubeB, confronto.ClassificadoPorDesempate);
        Assert.Equal(clubeB, confronto.ClassificadoFinal());
    }

    [Fact]
    public void ResolverEmpateAgregado_DecididoEmProrrogacaoSemPenaltis_ClassificadoEhOPlacarFinal()
    {
        var confronto = CriarConfrontoMataMataEmpatado(out var clubeA, out var clubeB, out _);
        var request = CriarRequestDesempate(clubeA, clubeB);
        var (formMand, formVis) = CriarFormacoes();

        // Decidido na prorrogação, sem necessidade de pênaltis: PlacarPenaltis nulo.
        var resultado = new MatchResult(
            placarFinal: new Score(2, 1), // mandante (A) vence na prorrogação
            eventos: new List<EventoDePartida>(),
            motivoEncerramento: MotivoEncerramento.Prorrogacao,
            totalTicksExecutados: 6000,
            duracaoReal: TimeSpan.FromMinutes(120));

        var spy = new MatchEngineSpy(resultado);
        var orquestrador = new MataMataOrquestrador(spy);

        orquestrador.ResolverEmpateAgregado(
            confronto, RegrasMataMata, request, formMand, formVis, new RandomEngine(1), new InProcessEventBus());

        Assert.Equal(clubeA, confronto.ClassificadoPorDesempate);
    }

    [Fact]
    public void ResolverEmpateAgregado_AgregadoNaoEmpatado_LancaExcecao()
    {
        var faseId = FaseId.New();
        var clubeA = ClubeParticipanteId.New();
        var clubeB = ClubeParticipanteId.New();

        var jogo1 = CriarConfronto(clubeA, clubeB, faseId, rodadaIndice: 0);
        jogo1.RegistrarResultado(CriarResultadoEncerrado(2, 0)); // A vence sem empate agregado
        var confronto = new ConfrontoMataMata(faseId, jogo1, jogoUnico: true);

        var request = CriarRequestDesempate(clubeA, clubeB);
        var (formMand, formVis) = CriarFormacoes();
        var spy = new MatchEngineSpy(CriarResultadoDecididoNosPenaltis(true));
        var orquestrador = new MataMataOrquestrador(spy);

        Assert.Throws<InvalidOperationException>(() => orquestrador.ResolverEmpateAgregado(
            confronto, RegrasMataMata, request, formMand, formVis, new RandomEngine(1), new InProcessEventBus()));

        Assert.Equal(0, spy.ChamadasExecutarPartida);
    }

    [Fact]
    public void ResolverEmpateAgregado_ClubesDaRequestNaoCorrespondemAoConfronto_LancaExcecao()
    {
        var confronto = CriarConfrontoMataMataEmpatado(out _, out _, out _);
        var clubeTerceiro = ClubeParticipanteId.New();
        var outroClube = ClubeParticipanteId.New();

        var request = CriarRequestDesempate(clubeTerceiro, outroClube); // nenhum dos dois pertence ao confronto
        var (formMand, formVis) = CriarFormacoes();
        var spy = new MatchEngineSpy(CriarResultadoDecididoNosPenaltis(true));
        var orquestrador = new MataMataOrquestrador(spy);

        Assert.Throws<ArgumentException>(() => orquestrador.ResolverEmpateAgregado(
            confronto, RegrasMataMata, request, formMand, formVis, new RandomEngine(1), new InProcessEventBus()));
    }

    [Fact]
    public void ResolverEmpateAgregado_ResultadoPermaneceEmpatadoSemPenaltis_LancaExcecao()
    {
        var confronto = CriarConfrontoMataMataEmpatado(out var clubeA, out var clubeB, out _);
        var request = CriarRequestDesempate(clubeA, clubeB);
        var (formMand, formVis) = CriarFormacoes();

        // Resultado inconsistente: partida de desempate encerrou empatada e
        // sem disputa de pênaltis publicada (nunca deveria acontecer com
        // KnockoutRules.TemPenaltis=true, mas o orquestrador deve falhar
        // explicitamente em vez de escolher um classificado arbitrário).
        var resultadoInconsistente = new MatchResult(
            placarFinal: new Score(1, 1),
            eventos: new List<EventoDePartida>(),
            motivoEncerramento: MotivoEncerramento.TempoNormal,
            totalTicksExecutados: 5400,
            duracaoReal: TimeSpan.FromMinutes(90));

        var spy = new MatchEngineSpy(resultadoInconsistente);
        var orquestrador = new MataMataOrquestrador(spy);

        Assert.Throws<InvalidOperationException>(() => orquestrador.ResolverEmpateAgregado(
            confronto, RegrasMataMata, request, formMand, formVis, new RandomEngine(1), new InProcessEventBus()));
    }

    [Fact]
    public void ConfrontoMataMata_RegistrarClassificadoPorDesempate_AgregadoNaoEmpatado_LancaExcecao()
    {
        var faseId = FaseId.New();
        var clubeA = ClubeParticipanteId.New();
        var clubeB = ClubeParticipanteId.New();

        var jogo1 = CriarConfronto(clubeA, clubeB, faseId, rodadaIndice: 0);
        jogo1.RegistrarResultado(CriarResultadoEncerrado(2, 0));
        var confronto = new ConfrontoMataMata(faseId, jogo1, jogoUnico: true);

        Assert.Throws<InvalidOperationException>(() => confronto.RegistrarClassificadoPorDesempate(clubeA));
    }

    [Fact]
    public void ConfrontoMataMata_RegistrarClassificadoPorDesempate_ClubeForaDoConfronto_LancaExcecao()
    {
        var confronto = CriarConfrontoMataMataEmpatado(out _, out _, out _);
        var clubeTerceiro = ClubeParticipanteId.New();

        Assert.Throws<ArgumentException>(() => confronto.RegistrarClassificadoPorDesempate(clubeTerceiro));
    }

    [Fact]
    public void ConfrontoMataMata_ClassificadoFinal_AgregadoNaoEmpatado_RetornaClassificadoPeloAgregado()
    {
        var faseId = FaseId.New();
        var clubeA = ClubeParticipanteId.New();
        var clubeB = ClubeParticipanteId.New();

        var jogo1 = CriarConfronto(clubeA, clubeB, faseId, rodadaIndice: 0);
        jogo1.RegistrarResultado(CriarResultadoEncerrado(2, 0));
        var confronto = new ConfrontoMataMata(faseId, jogo1, jogoUnico: true);

        Assert.Equal(clubeA, confronto.ClassificadoFinal());
        Assert.Null(confronto.ClassificadoPorDesempate);
    }

    [Fact]
    public void ConfrontoMataMata_ClassificadoFinal_AgregadoEmpatadoSemDesempateRegistrado_LancaExcecao()
    {
        var confronto = CriarConfrontoMataMataEmpatado(out _, out _, out _);

        Assert.Throws<InvalidOperationException>(() => confronto.ClassificadoFinal());
    }
}
