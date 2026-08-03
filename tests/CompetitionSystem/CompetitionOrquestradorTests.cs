using FutSimulator.Core;
using FutSimulator.CompetitionSystem;
using FutSimulator.MatchEngine;
using FutSimulator.Season;
using FutSimulator.World;
using Xunit;

namespace FutSimulator.Tests.CompetitionSystem;

/// <summary>
/// Testes de aceite da Tarefa 7.14 (Sprint 7): <see cref="CompetitionOrquestrador"/>
/// compõe <see cref="RodadaOrquestrador"/> (Tarefa 7.13), <see cref="ClassificacaoFase"/>
/// (Tarefas 7.7/7.8) e <see cref="ConfrontoMataMata"/> (Tarefas 7.10/7.11) no
/// fluxo de pós-rodada (RF-22, RF-07): atualiza a classificação de fases de
/// pontos corridos automaticamente após a rodada, e avança fases de
/// mata-mata apenas quando todos os confrontos estão resolvidos, gerando os
/// confrontos da próxima fase a partir dos classificados reais.
/// </summary>
public class CompetitionOrquestradorTests
{
    // ---------------------------------------------------------------
    // Fixtures — mesma convenção de RodadaOrquestradorTests (Tarefa 7.13).
    // ---------------------------------------------------------------

    private static Jogador CriarJogador(string id, Posicao posicao)
    {
        return new Jogador(
            JogadorId.From(id),
            $"Jogador {id}",
            25, "Brasil", posicao,
            new List<Posicao>(),
            new AtributosTecnicos(70, 65, 60, 55, 50, 75),
            new AtributosFisicos(70, 65, 60, 55),
            new AtributosMentais(70, 65, 60, 55),
            ClubeId.From("cTest"));
    }

    private static List<Jogador> CriarElenco(string formacaoNome, string prefixo)
    {
        var slots = FormacaoHelper.ObterSlots(formacaoNome).Value;
        return slots.Select((s, i) => CriarJogador($"{prefixo}_j{i:D2}", s.Posicao)).ToList();
    }

    private static Clube CriarClube(string id, string nome)
    {
        return new Clube(ClubeId.From(id), nome, "Brasil", "XXX", "#FFF",
            EstadioId.From($"e_{id}"), new List<string> { "Brasileirao" });
    }

    private static ClubeParticipante CriarParticipanteConfigurado(
        string clubeId, string nome, string formacaoNome)
    {
        var clube = CriarClube(clubeId, nome);
        var formacao = Formacao.Criar(formacaoNome).Value;
        var participante = new ClubeParticipante(clube, formacao);
        var elenco = CriarElenco(formacaoNome, clubeId);
        participante.PreencherElenco(elenco);

        var ids = elenco.Select(j => j.Id).ToArray();
        var escalacao = Escalacao.Criar(
            ids.Take(11).ToArray(),
            ids.Skip(11).Take(9).ToArray(),
            ids[0]).Value;
        participante.Escalacao = escalacao;
        participante.TeamIdentity = TeamIdentity.Default;

        return participante;
    }

    private static MatchSetupService CriarMatchSetupService()
    {
        return new MatchSetupService(
            new PreMatchValidator(new EscalacaoValidator()),
            new IAEscalacaoGenerator(),
            new IATeamIdentityGenerator());
    }

    private static CompetitionConfig CriarConfigBrasileirao() => new(
        Nome: "Brasileirão",
        Formato: FormatoCompeticao.PontosCorridos,
        NumeroRodadas: 1,
        NumeroParticipantes: 20,
        CriteriosDesempate: new List<string> { "vitorias", "saldoDeGols", "golsPro" },
        KnockoutRules: new KnockoutRules(TemProrrogacao: false, TemPenaltis: false, GolForaDesempata: false),
        ClassificadosPorFase: 0);

    private static CompetitionConfig CriarConfigCopaDoBrasil() => new(
        Nome: "Copa do Brasil",
        Formato: FormatoCompeticao.MataMataPuro,
        NumeroRodadas: 1,
        NumeroParticipantes: 8,
        CriteriosDesempate: new List<string> { "agregado" },
        KnockoutRules: new KnockoutRules(TemProrrogacao: true, TemPenaltis: true, GolForaDesempata: false),
        ClassificadosPorFase: 0);

    private const int NumeroDeConfrontos = 10;
    private const int SeasonSeed = 4242;

    private static (Rodada rodada, FaseId faseId, Dictionary<ClubeParticipanteId, ClubeParticipante> clubes) CriarRodadaFixture(
        string competicaoNome)
    {
        var faseId = FaseId.New();
        var clubes = new Dictionary<ClubeParticipanteId, ClubeParticipante>();
        var confrontos = new List<Confronto>();

        for (int i = 0; i < NumeroDeConfrontos; i++)
        {
            var mandante = CriarParticipanteConfigurado($"m{i}", $"Mandante {i}", "4-4-2");
            var visitante = CriarParticipanteConfigurado($"v{i}", $"Visitante {i}", "4-4-2");

            clubes[mandante.Id] = mandante;
            clubes[visitante.Id] = visitante;

            confrontos.Add(new Confronto(
                ConfrontoId.New(), mandante.Id, visitante.Id, competicaoNome, faseId, rodadaIndice: 0));
        }

        var rodada = new Rodada(RodadaId.New(), indice: 0, confrontos);
        return (rodada, faseId, clubes);
    }

    private sealed class EventBusFake : IEventBus
    {
        private readonly object _gate = new();
        private readonly List<object> _publishedEvents = new();

        public IReadOnlyList<object> PublishedEvents
        {
            get { lock (_gate) { return _publishedEvents.ToList(); } }
        }

        public void Publish<T>(T evento)
        {
            lock (_gate) { _publishedEvents.Add(evento!); }
        }

        public void Subscribe<T>(Action<T> handler) { }
        public void Unsubscribe<T>(Action<T> handler) { }
    }

    // ---------------------------------------------------------------
    // Critério de aceite 1: após RodadaOrquestrador concluir, Classificacao
    // das fases de pontos corridos afetadas é recalculada automaticamente.
    // ---------------------------------------------------------------

    [Fact]
    public void ExecutarRodadaEAtualizarClassificacao_RodadaCompletaDoBrasileirao_AtualizaClassificacaoCorretamente()
    {
        var (rodada, faseId, clubes) = CriarRodadaFixture("Brasileirão");
        var classificacaoFase = new ClassificacaoFase(faseId);
        var orquestrador = new CompetitionOrquestrador(
            new RodadaOrquestrador(new MatchEngineService(), CriarMatchSetupService()));

        var resultados = orquestrador.ExecutarRodadaEAtualizarClassificacao(
            rodada, classificacaoFase, clubes, new RandomEngine(SeasonSeed), new EventBusFake());

        Assert.Equal(NumeroDeConfrontos, resultados.Count);

        // Todos os confrontos da rodada foram encerrados e cada um dos 20
        // clubes participantes já tem exatamente 1 jogo computado na
        // classificação (pontos = soma consistente com V/E/D).
        Assert.Equal(clubes.Count, classificacaoFase.Classificacoes.Count);

        foreach (var resultado in resultados)
        {
            var mandante = classificacaoFase.Classificacoes[resultado.Confronto.MandanteId];
            var visitante = classificacaoFase.Classificacoes[resultado.Confronto.VisitanteId];
            Assert.Equal(1, mandante.JogosDisputados);
            Assert.Equal(1, visitante.JogosDisputados);
        }

        var somaPontos = classificacaoFase.Classificacoes.Values.Sum(c => c.Pontos);
        // Cada confronto contribui com 3 pontos (V/D) ou 2 pontos (empate 1+1).
        Assert.True(somaPontos >= NumeroDeConfrontos * 2 && somaPontos <= NumeroDeConfrontos * 3);
    }

    [Fact]
    public void ExecutarRodadaEAtualizarClassificacao_ClassificacaoNula_NaoLancaEApenasExecutaRodada()
    {
        var (rodada, _, clubes) = CriarRodadaFixture("Copa do Brasil");
        var orquestrador = new CompetitionOrquestrador(
            new RodadaOrquestrador(new MatchEngineService(), CriarMatchSetupService()));

        var resultados = orquestrador.ExecutarRodadaEAtualizarClassificacao(
            rodada, classificacaoFase: null, clubes, new RandomEngine(SeasonSeed), new EventBusFake());

        Assert.Equal(NumeroDeConfrontos, resultados.Count);
        Assert.All(resultados, r => Assert.Equal(StatusConfronto.Encerrado, r.Confronto.Status));
    }

    [Fact]
    public void ExecutarRodadaEAtualizarClassificacao_ConfrontoDeOutraFase_NaoEContabilizadoNaClassificacao()
    {
        var (rodada, _, clubes) = CriarRodadaFixture("Brasileirão");
        var classificacaoDeOutraFase = new ClassificacaoFase(FaseId.New());
        var orquestrador = new CompetitionOrquestrador(
            new RodadaOrquestrador(new MatchEngineService(), CriarMatchSetupService()));

        orquestrador.ExecutarRodadaEAtualizarClassificacao(
            rodada, classificacaoDeOutraFase, clubes, new RandomEngine(SeasonSeed), new EventBusFake());

        Assert.Empty(classificacaoDeOutraFase.Classificacoes);
    }

    // ---------------------------------------------------------------
    // Critérios de aceite 2/3: fase de mata-mata avança apenas quando todos
    // os ConfrontoMataMata estão encerrados/classificados; próxima fase é
    // gerada a partir dos classificados reais.
    // ---------------------------------------------------------------

    private static ConfrontoMataMata CriarConfrontoMataMataResolvido(
        FaseId faseId, ClubeParticipanteId clubeA, ClubeParticipanteId clubeB,
        int placarA, int placarB, string competicaoNome = "Copa do Brasil")
    {
        var jogo = new Confronto(ConfrontoId.New(), clubeA, clubeB, competicaoNome, faseId, rodadaIndice: 0);
        jogo.RegistrarResultado(new MatchResult(
            placarFinal: new Score(placarA, placarB),
            eventos: new List<EventoDePartida>(),
            motivoEncerramento: MotivoEncerramento.TempoNormal,
            totalTicksExecutados: 5400,
            duracaoReal: TimeSpan.FromMinutes(90)));

        return new ConfrontoMataMata(faseId, jogo, jogoUnico: true);
    }

    [Fact]
    public void AvancarFaseMataMata_TodosOsConfrontosResolvidos_AvancaComOsClassificadosCorretos()
    {
        var config = CriarConfigCopaDoBrasil();
        var faseAtualId = FaseId.New();
        var proximaFase = new Fase(FaseId.New(), "Semifinal", config, indice: 1);

        var clubeA = ClubeParticipanteId.New();
        var clubeB = ClubeParticipanteId.New();
        var clubeC = ClubeParticipanteId.New();
        var clubeD = ClubeParticipanteId.New();

        var confronto1 = CriarConfrontoMataMataResolvido(faseAtualId, clubeA, clubeB, 2, 0); // A classifica
        var confronto2 = CriarConfrontoMataMataResolvido(faseAtualId, clubeC, clubeD, 1, 3); // D classifica

        var confrontos = new List<ConfrontoMataMata> { confronto1, confronto2 };

        Assert.True(CompetitionOrquestrador.FaseMataMataCompleta(confrontos));

        var rodadaGerada = CompetitionOrquestrador.AvancarFaseMataMata(proximaFase, confrontos);

        Assert.Single(proximaFase.Rodadas);
        Assert.Same(rodadaGerada, proximaFase.Rodadas[0]);
        Assert.Single(rodadaGerada.Confrontos);

        var confrontoDaProximaFase = rodadaGerada.Confrontos[0];
        Assert.Equal(proximaFase.Id, confrontoDaProximaFase.FaseId);
        Assert.Equal(clubeA, confrontoDaProximaFase.MandanteId);
        Assert.Equal(clubeD, confrontoDaProximaFase.VisitanteId);
        Assert.Equal(StatusConfronto.Agendado, confrontoDaProximaFase.Status);
    }

    [Fact]
    public void AvancarFaseMataMata_FaseIncompleta_LancaExcecaoENaoAvanca()
    {
        var config = CriarConfigCopaDoBrasil();
        var proximaFase = new Fase(FaseId.New(), "Semifinal", config, indice: 1);
        var faseAtualId = FaseId.New();

        var clubeA = ClubeParticipanteId.New();
        var clubeB = ClubeParticipanteId.New();
        var clubeC = ClubeParticipanteId.New();
        var clubeD = ClubeParticipanteId.New();

        var confronto1 = CriarConfrontoMataMataResolvido(faseAtualId, clubeA, clubeB, 2, 0);
        // confronto2 ainda não teve o jogo encerrado — fase incompleta.
        var jogo2 = new Confronto(ConfrontoId.New(), clubeC, clubeD, "Copa do Brasil", faseAtualId, rodadaIndice: 0);
        var confronto2 = new ConfrontoMataMata(faseAtualId, jogo2, jogoUnico: true);

        var confrontos = new List<ConfrontoMataMata> { confronto1, confronto2 };

        Assert.False(CompetitionOrquestrador.FaseMataMataCompleta(confrontos));
        Assert.Throws<InvalidOperationException>(() => CompetitionOrquestrador.AvancarFaseMataMata(proximaFase, confrontos));
        Assert.Empty(proximaFase.Rodadas);
    }

    [Fact]
    public void FaseMataMataCompleta_EmpateAgregadoSemDesempateRegistrado_RetornaFalso()
    {
        var faseId = FaseId.New();
        var clubeA = ClubeParticipanteId.New();
        var clubeB = ClubeParticipanteId.New();

        // Empate agregado (jogo único 1x1) — sem desempate por prorrogação/pênaltis registrado.
        var confrontoEmpatado = CriarConfrontoMataMataResolvido(faseId, clubeA, clubeB, 1, 1);

        Assert.True(confrontoEmpatado.EmpateAgregado());
        Assert.False(CompetitionOrquestrador.FaseMataMataCompleta(new[] { confrontoEmpatado }));
    }

    [Fact]
    public void FaseMataMataCompleta_EmpateAgregadoComDesempateJaRegistrado_RetornaTrue()
    {
        var faseId = FaseId.New();
        var clubeA = ClubeParticipanteId.New();
        var clubeB = ClubeParticipanteId.New();

        var confrontoEmpatado = CriarConfrontoMataMataResolvido(faseId, clubeA, clubeB, 1, 1);
        confrontoEmpatado.RegistrarClassificadoPorDesempate(clubeB);

        Assert.True(CompetitionOrquestrador.FaseMataMataCompleta(new[] { confrontoEmpatado }));
    }

    [Fact]
    public void AvancarFaseMataMata_NumeroImparDeClassificados_LancaExcecao()
    {
        var faseId = FaseId.New();
        var clubeA = ClubeParticipanteId.New();
        var clubeB = ClubeParticipanteId.New();

        var confrontoEmpatado = CriarConfrontoMataMataResolvido(faseId, clubeA, clubeB, 1, 1);
        confrontoEmpatado.RegistrarClassificadoPorDesempate(clubeB);

        var config = CriarConfigCopaDoBrasil();
        var proximaFase = new Fase(FaseId.New(), "Final", config, indice: 2);

        Assert.Throws<InvalidOperationException>(
            () => CompetitionOrquestrador.AvancarFaseMataMata(proximaFase, new[] { confrontoEmpatado }));
    }

    [Fact]
    public void FaseMataMataCompleta_ListaVazia_RetornaFalso()
    {
        Assert.False(CompetitionOrquestrador.FaseMataMataCompleta(Array.Empty<ConfrontoMataMata>()));
    }

    // ---------------------------------------------------------------
    // Validação de argumentos.
    // ---------------------------------------------------------------

    [Fact]
    public void Construtor_RecusaRodadaOrquestradorNulo()
    {
        Assert.Throws<ArgumentNullException>(() => new CompetitionOrquestrador(null!));
    }

    [Fact]
    public void AvancarFaseMataMata_ProximaFaseNula_LancaExcecao()
    {
        Assert.Throws<ArgumentNullException>(
            () => CompetitionOrquestrador.AvancarFaseMataMata(null!, Array.Empty<ConfrontoMataMata>()));
    }
}
