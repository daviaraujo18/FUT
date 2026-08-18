using System.Reflection;
using FutSimulator.App;
using FutSimulator.CompetitionSystem;
using FutSimulator.Core;
using FutSimulator.Draft;
using FutSimulator.MatchEngine;
using FutSimulator.Season;
using FutSimulator.World;
using Xunit;

namespace FutSimulator.Tests.App;

/// <summary>
/// Correção pós-code-review da Sprint 9 (achado 🟡 #1): <c>RegistrarPartidaEncerrada</c>
/// (privado, invocado a cada partida encerrada durante <see cref="SeasonLoopOrquestrador.ExecutarTemporadaCompleta"/>)
/// acessava <c>resultado.Eventos[0]</c> sem checar se a lista estava vazia —
/// um <see cref="MatchResult"/> sem eventos (teste, variante futura da Match
/// Engine) derrubaria o loop de temporada inteiro com uma
/// <see cref="IndexOutOfRangeException"/> genérica, sem contexto
/// diagnosticável. Testa a guarda explícita via reflexão, já que o método é
/// privado — o cenário adversarial (resultado sem eventos) não é alcançável
/// pelo fluxo público normal (a Match Engine sempre publica ao menos
/// ApitoInicial/ApitoFinal), apenas por uma implementação futura divergente
/// dela ou por um mock de teste — exatamente o cenário do achado.
/// </summary>
public class SeasonLoopOrquestradorGuardaEventosVaziosTests
{
    // ──────────────────────────────
    // Fixture — mesmo padrão de AppHostFiacaoUnicaTests/RejogabilidadeTests
    // (12 clubes, 4 por torneio, Draft real).
    // ──────────────────────────────

    private static Clube CriarClube(string id, string nome) => new(
        ClubeId.From(id), nome, "Brasil", "XXX", "#FFF",
        EstadioId.From($"estadio_{id}"), new List<string> { "Brasileirao" });

    private static Jogador CriarJogador(string id, string nome, Posicao posicao, ClubeId clubeOrigem) => new(
        JogadorId.From(id), nome, 25, "Brasil", posicao, new List<Posicao>(),
        new AtributosTecnicos(70, 65, 60, 55, 50, 75),
        new AtributosFisicos(70, 65, 60, 55),
        new AtributosMentais(70, 65, 60, 55),
        clubeOrigem);

    private static CompetitionConfig CriarConfigBrasileirao(int numeroParticipantes) => new(
        Nome: "Brasileirão",
        Formato: FormatoCompeticao.PontosCorridos,
        NumeroRodadas: 1,
        NumeroParticipantes: numeroParticipantes,
        CriteriosDesempate: new List<string> { "vitorias", "saldoDeGols", "golsPro" },
        KnockoutRules: new KnockoutRules(TemProrrogacao: false, TemPenaltis: false, GolForaDesempata: false),
        ClassificadosPorFase: 0);

    private static CompetitionConfig CriarConfigCopaDoBrasil(int numeroParticipantes) => new(
        Nome: "Copa do Brasil",
        Formato: FormatoCompeticao.MataMataPuro,
        NumeroRodadas: 1,
        NumeroParticipantes: numeroParticipantes,
        CriteriosDesempate: new List<string> { "vitorias" },
        KnockoutRules: new KnockoutRules(TemProrrogacao: true, TemPenaltis: true, GolForaDesempata: false, MinutosProrrogacao: 1),
        ClassificadosPorFase: 0);

    private static CompetitionConfig CriarConfigLibertadores(int numeroParticipantes, int tamanhoGrupo, int classificadosPorFase) => new(
        Nome: "Libertadores",
        Formato: FormatoCompeticao.GruposMaisMatamate,
        NumeroRodadas: 2 * (tamanhoGrupo - 1),
        NumeroParticipantes: numeroParticipantes,
        CriteriosDesempate: new List<string> { "vitorias", "saldoDeGols", "golsPro" },
        KnockoutRules: new KnockoutRules(TemProrrogacao: true, TemPenaltis: true, GolForaDesempata: false, MinutosProrrogacao: 1),
        ClassificadosPorFase: classificadosPorFase);

    private static (SeasonCalendario Calendario, ClubeParticipanteId MandanteId, ClubeParticipanteId VisitanteId) CriarCalendarioReal()
    {
        var matchEngine = new MatchEngineService();
        var matchSetupService = new MatchSetupService(
            new PreMatchValidator(new EscalacaoValidator()),
            new IAEscalacaoGenerator(),
            new IATeamIdentityGenerator());
        var rodadaOrquestrador = new RodadaOrquestrador(matchEngine, matchSetupService);
        var loop = new SeasonLoopOrquestrador(
            new DraftOrchestrator(new DraftSorter(), new DraftChoiceHandler()),
            new EscalacaoValidator(),
            new IAEscalacaoGenerator(),
            new IATeamIdentityGenerator(),
            new CompetitionOrquestrador(rodadaOrquestrador),
            new MataMataOrquestrador(matchEngine),
            matchSetupService);

        var clubes = Enumerable.Range(0, 12).Select(i => CriarClube($"c{i:D3}", $"Clube {i}")).ToList();
        var participantes = clubes.Select(c => new ClubeParticipante(c, Formacao.Criar("4-4-2").Value)).ToList();

        var jogadores = new List<Jogador>();
        int jogadorIdx = 0;
        foreach (Posicao pos in Enum.GetValues<Posicao>())
        {
            for (int i = 0; i < 80; i++)
            {
                jogadores.Add(CriarJogador($"j{jogadorIdx:D5}", $"Jogador {jogadorIdx}", pos, clubes[i % clubes.Count].Id));
                jogadorIdx++;
            }
        }

        var temporada = new Temporada(1);
        var seasonEngine = new RandomEngine(1);
        var pool = DraftPool.Criar(participantes, jogadores);

        var draftResult = loop.ExecutarDraft(participantes, temporada, pool, seasonEngine);
        Assert.True(draftResult.IsSuccess);
        var clubesComElenco = draftResult.Value.Clubes;
        loop.ExecutarTeamSetup(clubesComElenco, temporada, headlessTotal: true);

        var torneios = new TorneiosParticipantes(
            CriarConfigBrasileirao(4), clubesComElenco.Take(4).ToList(),
            CriarConfigCopaDoBrasil(4), clubesComElenco.Skip(4).Take(4).ToList(),
            CriarConfigLibertadores(4, tamanhoGrupo: 4, classificadosPorFase: 2), clubesComElenco.Skip(8).Take(4).ToList());

        var calendario = loop.GerarCalendario(temporada, torneios, seasonEngine);

        return (calendario, clubesComElenco[0].Id, clubesComElenco[1].Id);
    }

    [Fact]
    public void RegistrarPartidaEncerrada_ResultadoComEventosVazios_LancaInvalidOperationExceptionDiagnosticavel()
    {
        var (calendario, mandanteId, visitanteId) = CriarCalendarioReal();

        var resultadoSemEventos = new MatchResult(
            new Score(1, 0),
            Array.Empty<EventoDePartida>(),
            MotivoEncerramento.TempoNormal,
            0,
            TimeSpan.Zero);

        var metodo = typeof(SeasonLoopOrquestrador).GetMethod(
            "RegistrarPartidaEncerrada", BindingFlags.NonPublic | BindingFlags.Static)
            ?? throw new InvalidOperationException(
                "RegistrarPartidaEncerrada não encontrado via reflexão — assinatura pode ter mudado.");

        var excecao = Assert.Throws<TargetInvocationException>(() => metodo.Invoke(
            null,
            new object[] { calendario, resultadoSemEventos, mandanteId, visitanteId, Array.Empty<EventoDePartida>() }));

        Assert.IsType<InvalidOperationException>(excecao.InnerException);
        Assert.Contains("Eventos", excecao.InnerException!.Message, StringComparison.OrdinalIgnoreCase);
    }
}
