using FutSimulator.Core;
using FutSimulator.CompetitionSystem;
using FutSimulator.MatchEngine;
using FutSimulator.Season;
using FutSimulator.World;
using Xunit;

namespace FutSimulator.Tests.CompetitionSystem;

/// <summary>
/// Testes de aceite da Tarefa 7.12 (Sprint 7): valida que o fluxo completo de
/// um confronto de mata-mata (ida + volta + eventual prorrogação/pênaltis),
/// integrando <see cref="ConfrontoMataMata"/> e <see cref="MataMataOrquestrador"/>
/// sobre a Match Engine real (<see cref="MatchEngineService"/>), é
/// determinístico dado o mesmo seed mestre (RN-30, NFR-04).
/// </summary>
/// <remarks>
/// Os jogos de ida, volta e (quando necessário) desempate são simulados pela
/// Match Engine real — não hardcoded — para exercitar a integração completa
/// <c>CompetitionSystem</c> + <c>MatchEngine</c> de ponta a ponta, mesmo
/// padrão de "suite dedicada de determinismo" já usado na Tarefa 7.6
/// (calendário) e nas suítes de replay da Sprint 6.
///
/// Como <see cref="MatchController"/> usa atributos neutros/idênticos para
/// os 22 jogadores quando nenhum <c>atributosProvider</c> é fornecido (o que
/// é sempre o caso aqui, pois <see cref="IMatchEngine"/> não expõe esse
/// parâmetro fora da <c>MatchEngine</c>), os dois clubes fictícios usados
/// nestes testes são estruturalmente simétricos — o resultado de cada
/// partida depende exclusivamente do <see cref="IRandomEngine"/> derivado do
/// seed mestre, nunca de uma vantagem de atributo. Isso torna viável
/// encontrar, para um conjunto pequeno de seeds fixas, tanto cenários sem
/// empate agregado quanto cenários que forçam prorrogação/pênaltis — sem
/// precisar hardcodar placares (o que descaracterizaria o teste de
/// integração ponta a ponta). As seeds abaixo foram identificadas
/// empiricamente (busca exaustiva de seeds 1-10, documentada no processo de
/// implementação desta tarefa) e fixadas para reprodutibilidade; mesmo
/// cuidado de L12/L13 (governance/lessons.md) — se uma futura recalibração
/// de coeficientes de probabilidade da Match Engine alterar o resultado
/// dessas seeds específicas, os testes de "ao menos um cenário força
/// pênaltis" podem precisar de nova seed, sem que isso indique regressão
/// funcional real.
/// </remarks>
public class MataMataDeterminismoTests
{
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

    private static (Formacao Mandante, Formacao Visitante) CriarFormacoes() =>
        (Formacao.Criar("4-4-2").Value, Formacao.Criar("4-4-2").Value);

    private static MatchSetupRequest CriarRequest(
        ClubeParticipanteId mandanteId, ClubeParticipanteId visitanteId, ulong seed, int partidaIndex) => new(
        MandanteId: mandanteId,
        VisitanteId: visitanteId,
        EscalacaoMandante: CriarEscalacao("mand"),
        EscalacaoVisitante: CriarEscalacao("vis"),
        TeamIdentityMandante: TeamIdentity.Default,
        TeamIdentityVisitante: TeamIdentity.Default,
        MatchSeed: seed,
        PartidaIndex: partidaIndex);

    private static readonly KnockoutRules RegrasMataMata = new(
        TemProrrogacao: true, TemPenaltis: true, GolForaDesempata: false, MinutosProrrogacao: 5);

    /// <summary>
    /// Resultado agregado de uma execução completa do fluxo de mata-mata,
    /// projetado apenas nos campos determinísticos comparáveis entre
    /// execuções (L9 — nunca comparar coleções/dicionários por referência).
    /// </summary>
    private readonly record struct ResultadoFluxo(
        Guid ClassificadoFinal,
        bool EmpateAgregado,
        bool ExigiuDesempate,
        string? PlacarPenaltisDesempate,
        MotivoEncerramento? MotivoEncerramentoDesempate,
        IReadOnlyList<(TipoEvento Tipo, long TimestampTick, JogadorId? AutorId, JogadorId? AlvoId, ClubeParticipanteId? ClubeId, string Descricao)> LogAgregadoDeEventos);

    /// <summary>
    /// Executa o fluxo completo de um confronto de mata-mata (ida, volta e,
    /// se o agregado empatar, a partida de desempate com <see cref="RegrasMataMata"/>)
    /// via <see cref="MatchEngineService"/> real, derivando um sub-stream de
    /// <see cref="IRandomEngine"/> por jogo a partir do <paramref name="seedMestre"/>
    /// (mesmo padrão de <c>Derive(contextKey)</c> já usado na Tarefa 7.6/ADR-006).
    /// </summary>
    private static ResultadoFluxo ExecutarFluxoCompleto(
        int seedMestre, ClubeParticipanteId clubeA, ClubeParticipanteId clubeB, FaseId faseId)
    {
        IMatchEngine engine = new MatchEngineService();
        var (formMandante, formVisitante) = CriarFormacoes();
        var eventBus = new InProcessEventBus();
        var master = new RandomEngine(seedMestre);

        var logAgregado = new List<(TipoEvento, long, JogadorId?, JogadorId?, ClubeParticipanteId?, string)>();

        // Jogo de ida: clubeA manda.
        var reqIda = CriarRequest(clubeA, clubeB, (ulong)seedMestre, partidaIndex: 0);
        var resultadoIda = engine.ExecutarPartida(
            reqIda, formMandante, formVisitante, master.Derive("Jogo1"), eventBus);
        RegistrarNoLog(logAgregado, resultadoIda);

        var jogo1 = new Confronto(ConfrontoId.New(), clubeA, clubeB, "Copa do Brasil", faseId, rodadaIndice: 0);
        jogo1.RegistrarResultado(resultadoIda);
        var confrontoMataMata = new ConfrontoMataMata(faseId, jogo1, jogoUnico: false);

        // Jogo de volta: mando invertido, clubeB manda.
        var reqVolta = CriarRequest(clubeB, clubeA, (ulong)seedMestre, partidaIndex: 1);
        var resultadoVolta = engine.ExecutarPartida(
            reqVolta, formMandante, formVisitante, master.Derive("Jogo2"), eventBus);
        RegistrarNoLog(logAgregado, resultadoVolta);

        var jogo2 = new Confronto(ConfrontoId.New(), clubeB, clubeA, "Copa do Brasil", faseId, rodadaIndice: 1);
        jogo2.RegistrarResultado(resultadoVolta);
        confrontoMataMata.RegistrarJogoDeVolta(jogo2);

        bool empateAgregado = confrontoMataMata.EmpateAgregado();
        string? placarPenaltisDesempate = null;
        MotivoEncerramento? motivoDesempate = null;

        if (empateAgregado)
        {
            var reqDesempate = CriarRequest(clubeA, clubeB, (ulong)seedMestre, partidaIndex: 2);
            var orquestrador = new MataMataOrquestrador(engine);

            var resultadoDesempate = orquestrador.ResolverEmpateAgregado(
                confrontoMataMata,
                RegrasMataMata,
                reqDesempate,
                formMandante,
                formVisitante,
                master.Derive("Desempate"),
                eventBus);

            RegistrarNoLog(logAgregado, resultadoDesempate);
            placarPenaltisDesempate = resultadoDesempate.PlacarPenaltis;
            motivoDesempate = resultadoDesempate.MotivoEncerramento;
        }

        return new ResultadoFluxo(
            ClassificadoFinal: confrontoMataMata.ClassificadoFinal().Value,
            EmpateAgregado: empateAgregado,
            ExigiuDesempate: empateAgregado,
            PlacarPenaltisDesempate: placarPenaltisDesempate,
            MotivoEncerramentoDesempate: motivoDesempate,
            LogAgregadoDeEventos: logAgregado);
    }

    private static void RegistrarNoLog(
        List<(TipoEvento, long, JogadorId?, JogadorId?, ClubeParticipanteId?, string)> log, MatchResult resultado)
    {
        foreach (var evento in resultado.Eventos)
        {
            // L9: exclui `Metadata` (Dictionary não value-equatable) da
            // comparação estrutural; os demais campos são determinísticos.
            log.Add((evento.Tipo, evento.TimestampTick, evento.AutorId, evento.AlvoId, evento.ClubeId, evento.Descricao));
        }
    }

    public static IEnumerable<object[]> CincoSeedsVariadas()
    {
        // Seeds identificadas empiricamente (ver remarks da classe): 1/2/5 não
        // empatam no agregado; 3 empata mas o desempate resolve em tempo
        // normal (sem pênaltis); 4 empata e o desempate só se resolve nos
        // pênaltis — garante cobertura do caminho completo de prorrogação/pênaltis.
        yield return new object[] { 1 };
        yield return new object[] { 2 };
        yield return new object[] { 3 };
        yield return new object[] { 4 };
        yield return new object[] { 5 };
    }

    [Theory]
    [MemberData(nameof(CincoSeedsVariadas))]
    public void ExecutarFluxoCompleto_MesmoSeedMestre_ProduzMesmoClassificadoEMesmoLogDeEventos(int seedMestre)
    {
        // L14: identificadores gerados por Guid.NewGuid() devem ser criados
        // uma única vez e reutilizados entre as execuções comparadas.
        var faseId = FaseId.New();
        var clubeA = ClubeParticipanteId.New();
        var clubeB = ClubeParticipanteId.New();

        var execucao1 = ExecutarFluxoCompleto(seedMestre, clubeA, clubeB, faseId);
        var execucao2 = ExecutarFluxoCompleto(seedMestre, clubeA, clubeB, faseId);

        Assert.Equal(execucao1.ClassificadoFinal, execucao2.ClassificadoFinal);
        Assert.Equal(execucao1.EmpateAgregado, execucao2.EmpateAgregado);
        Assert.Equal(execucao1.ExigiuDesempate, execucao2.ExigiuDesempate);
        Assert.Equal(execucao1.PlacarPenaltisDesempate, execucao2.PlacarPenaltisDesempate);
        Assert.Equal(execucao1.MotivoEncerramentoDesempate, execucao2.MotivoEncerramentoDesempate);

        // Log agregado de eventos das duas (ou três) partidas, campo a campo.
        Assert.Equal(execucao1.LogAgregadoDeEventos.Count, execucao2.LogAgregadoDeEventos.Count);
        for (int i = 0; i < execucao1.LogAgregadoDeEventos.Count; i++)
        {
            Assert.Equal(execucao1.LogAgregadoDeEventos[i], execucao2.LogAgregadoDeEventos[i]);
        }
    }

    [Fact]
    public void ExecutarFluxoCompleto_Seed4_ForcaEmpateAgregadoEDesempateNosPenaltis()
    {
        var faseId = FaseId.New();
        var clubeA = ClubeParticipanteId.New();
        var clubeB = ClubeParticipanteId.New();

        var resultado = ExecutarFluxoCompleto(seedMestre: 4, clubeA, clubeB, faseId);

        Assert.True(resultado.EmpateAgregado);
        Assert.True(resultado.ExigiuDesempate);
        Assert.NotNull(resultado.PlacarPenaltisDesempate);
        Assert.Equal(MotivoEncerramento.Penaltis, resultado.MotivoEncerramentoDesempate);
    }

    [Fact]
    public void ExecutarFluxoCompleto_Seed3_ForcaEmpateAgregadoMasDesempateResolveSemPenaltis()
    {
        var faseId = FaseId.New();
        var clubeA = ClubeParticipanteId.New();
        var clubeB = ClubeParticipanteId.New();

        var resultado = ExecutarFluxoCompleto(seedMestre: 3, clubeA, clubeB, faseId);

        Assert.True(resultado.EmpateAgregado);
        Assert.True(resultado.ExigiuDesempate);
        Assert.Null(resultado.PlacarPenaltisDesempate);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(5)]
    public void ExecutarFluxoCompleto_SeedsSemEmpateAgregado_NaoExigemPartidaDeDesempate(int seedMestre)
    {
        var faseId = FaseId.New();
        var clubeA = ClubeParticipanteId.New();
        var clubeB = ClubeParticipanteId.New();

        var resultado = ExecutarFluxoCompleto(seedMestre, clubeA, clubeB, faseId);

        Assert.False(resultado.EmpateAgregado);
        Assert.False(resultado.ExigiuDesempate);
        Assert.Null(resultado.PlacarPenaltisDesempate);
    }

    [Fact]
    public void ExecutarFluxoCompleto_SeedsDiferentes_ProduzemClassificadosOuLogsDiferentes()
    {
        var faseId = FaseId.New();
        var clubeA = ClubeParticipanteId.New();
        var clubeB = ClubeParticipanteId.New();

        var resultados = new List<ResultadoFluxo>();
        foreach (var seed in new[] { 1, 2, 3, 4, 5 })
        {
            resultados.Add(ExecutarFluxoCompleto(seed, clubeA, clubeB, faseId));
        }

        // Controle negativo: nem todos os resultados são idênticos entre si
        // (classificado alternando entre clubeA/clubeB, ou log de eventos com
        // tamanho diferente) — prova que o teste de fato exercita caminhos
        // distintos, não apenas repete o mesmo resultado por coincidência.
        bool algumClassificadoDiferente = resultados.Any(r => r.ClassificadoFinal != resultados[0].ClassificadoFinal);
        bool algumLogDeTamanhoDiferente =
            resultados.Any(r => r.LogAgregadoDeEventos.Count != resultados[0].LogAgregadoDeEventos.Count);

        Assert.True(algumClassificadoDiferente || algumLogDeTamanhoDiferente);
    }
}
