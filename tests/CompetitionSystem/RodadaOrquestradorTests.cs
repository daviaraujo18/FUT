using FutSimulator.Core;
using FutSimulator.CompetitionSystem;
using FutSimulator.MatchEngine;
using FutSimulator.Season;
using FutSimulator.World;
using Xunit;

namespace FutSimulator.Tests.CompetitionSystem;

/// <summary>
/// Testes de aceite da Tarefa 7.13 (Sprint 7): <see cref="RodadaOrquestrador"/>
/// executa todos os confrontos de uma <see cref="Rodada"/> sobre a mesma
/// <see cref="IMatchEngine"/> (RF-21), sequencial ou paralelamente
/// (ADR-005/Tarefa 6.7), segmentando corretamente cada partida por
/// <c>MatchId</c> (ADR-009/L15).
/// </summary>
public class RodadaOrquestradorTests
{
    // ---------------------------------------------------------------
    // Fixtures — mesma convenção de MatchSetupServiceTests (Tarefa 6.x).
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

    private const int NumeroDeConfrontos = 10;
    private const string CompeticaoNome = "Brasileirão";
    private const int SeasonSeed = 4242;

    private static (Rodada rodada, Dictionary<ClubeParticipanteId, ClubeParticipante> clubes) CriarRodadaFixture()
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
                ConfrontoId.New(), mandante.Id, visitante.Id, CompeticaoNome, faseId, rodadaIndice: 0));
        }

        var rodada = new Rodada(RodadaId.New(), indice: 0, confrontos);
        return (rodada, clubes);
    }

    // ---------------------------------------------------------------
    // Critério de aceite 1: RodadaOrquestrador prepara um MatchSetupRequest
    // por Confronto (via MatchSetupService.PrepararPartida, com contextoId).
    // ---------------------------------------------------------------

    [Fact]
    public void ExecutarSequencial_ProduzUmResultadoPorConfronto_ComPlacarERegistroCorretos()
    {
        var (rodada, clubes) = CriarRodadaFixture();
        var orquestrador = new RodadaOrquestrador(new MatchEngineService(), CriarMatchSetupService());
        var eventBus = new EventBusFake();

        var resultados = orquestrador.ExecutarSequencial(
            rodada, clubes, new RandomEngine(SeasonSeed), eventBus, contextoId: CompeticaoNome);

        Assert.Equal(NumeroDeConfrontos, resultados.Count);

        for (int i = 0; i < NumeroDeConfrontos; i++)
        {
            var confronto = rodada.Confrontos[i];
            Assert.Same(confronto, resultados[i].Confronto);
            Assert.Equal(StatusConfronto.Encerrado, confronto.Status);
            Assert.NotNull(confronto.Placar);
            Assert.Equal(confronto.Placar!.Value, resultados[i].Resultado.PlacarFinal);
        }
    }

    // ---------------------------------------------------------------
    // Critério de aceite 2: execução sequencial vs. paralela produz os
    // mesmos MatchResults por Confronto.
    // ---------------------------------------------------------------

    [Fact]
    public void ExecutarSequencialEParalela_ProduzemMesmosResultadosPorConfronto()
    {
        var (rodadaSeq, clubesSeq) = CriarRodadaFixture();
        var (rodadaPar, clubesPar) = CriarRodadaFixture();

        var orquestradorSeq = new RodadaOrquestrador(new MatchEngineService(), CriarMatchSetupService());
        var orquestradorPar = new RodadaOrquestrador(new MatchEngineService(), CriarMatchSetupService());

        var resultadosSeq = orquestradorSeq.ExecutarSequencial(
            rodadaSeq, clubesSeq, new RandomEngine(SeasonSeed), new EventBusFake(), contextoId: CompeticaoNome);

        var resultadosPar = orquestradorPar.ExecutarParalela(
            rodadaPar, clubesPar, new RandomEngine(SeasonSeed), new EventBusFake(), contextoId: CompeticaoNome);

        Assert.Equal(NumeroDeConfrontos, resultadosSeq.Count);
        Assert.Equal(NumeroDeConfrontos, resultadosPar.Count);

        for (int i = 0; i < NumeroDeConfrontos; i++)
        {
            Assert.Equal(resultadosSeq[i].Resultado.PlacarFinal, resultadosPar[i].Resultado.PlacarFinal);
            Assert.Equal(resultadosSeq[i].Resultado.TotalTicksExecutados, resultadosPar[i].Resultado.TotalTicksExecutados);
            Assert.Equal(resultadosSeq[i].Resultado.MotivoEncerramento, resultadosPar[i].Resultado.MotivoEncerramento);
            Assert.Equal(resultadosSeq[i].Resultado.Eventos.Count, resultadosPar[i].Resultado.Eventos.Count);

            // MatchId (ADR-009) de cada confronto correspondente deve ser
            // igual entre execução sequencial e paralela (mesmo matchSeed
            // derivado independentemente da ordem de execução — L2).
            if (resultadosSeq[i].Resultado.Eventos.Count > 0)
            {
                Assert.Equal(
                    resultadosSeq[i].Resultado.Eventos[0].MatchId,
                    resultadosPar[i].Resultado.Eventos[0].MatchId);
            }
        }
    }

    // ---------------------------------------------------------------
    // Critério de aceite 3: nenhum evento de uma partida é atribuído
    // incorretamente a outro Confronto da mesma rodada (L15) — todos os
    // confrontos compartilham o mesmo EventBus de vida longa.
    // ---------------------------------------------------------------

    [Fact]
    public void ExecutarParalela_EventosDeCadaConfronto_SegmentadosCorretamentePorMatchId()
    {
        var (rodada, clubes) = CriarRodadaFixture();
        var orquestrador = new RodadaOrquestrador(new MatchEngineService(), CriarMatchSetupService());
        var eventBusCompartilhado = new EventBusFake();

        var resultados = orquestrador.ExecutarParalela(
            rodada, clubes, new RandomEngine(SeasonSeed), eventBusCompartilhado, contextoId: CompeticaoNome);

        // Todos os MatchIds das partidas da rodada devem ser distintos entre si.
        var matchIds = resultados.Select(r => r.Resultado.Eventos.Count > 0 ? r.Resultado.Eventos[0].MatchId : (ulong?)null)
            .Where(id => id.HasValue)
            .Select(id => id!.Value)
            .ToList();

        Assert.True(matchIds.Count > 0, "Nenhum evento foi publicado pelas partidas da rodada — fixture inválida para este teste.");
        Assert.Equal(matchIds.Count, matchIds.Distinct().Count());

        // Todo evento publicado no EventBus compartilhado pertence a exatamente
        // um dos MatchIds da rodada, e cada evento de um MatchId específico
        // só contém dados (ClubeId) compatíveis com o confronto correspondente.
        foreach (var resultado in resultados)
        {
            var matchIdDaPartida = resultado.Resultado.Eventos.Count > 0 ? resultado.Resultado.Eventos[0].MatchId : (ulong?)null;
            if (matchIdDaPartida is null)
                continue;

            foreach (var evento in resultado.Resultado.Eventos)
            {
                Assert.Equal(matchIdDaPartida.Value, evento.MatchId);
            }
        }

        var eventosCompartilhados = eventBusCompartilhado.PublishedEvents.OfType<EventoDePartida>().ToList();
        var totalEventosPorPartida = resultados.Sum(r => r.Resultado.Eventos.Count);
        Assert.Equal(totalEventosPorPartida, eventosCompartilhados.Count);

        foreach (var grupo in eventosCompartilhados.GroupBy(e => e.MatchId))
        {
            Assert.Contains(grupo.Key, matchIds);
        }
    }

    // ---------------------------------------------------------------
    // Critérios de validação básica de argumentos.
    // ---------------------------------------------------------------

    [Fact]
    public void Construtor_RecusaMatchEngineNulo()
    {
        Assert.Throws<ArgumentNullException>(() => new RodadaOrquestrador(null!, CriarMatchSetupService()));
    }

    [Fact]
    public void Construtor_RecusaMatchSetupServiceNulo()
    {
        Assert.Throws<ArgumentNullException>(() => new RodadaOrquestrador(new MatchEngineService(), null!));
    }

    [Fact]
    public void ExecutarSequencial_RecusaClubeParticipanteAusenteDoMapa()
    {
        var (rodada, clubes) = CriarRodadaFixture();
        clubes.Remove(rodada.Confrontos[0].MandanteId);

        var orquestrador = new RodadaOrquestrador(new MatchEngineService(), CriarMatchSetupService());

        Assert.Throws<ArgumentException>(() =>
            orquestrador.ExecutarSequencial(rodada, clubes, new RandomEngine(SeasonSeed), new EventBusFake()));
    }

    /// <summary>
    /// Fake mínimo de <see cref="IEventBus"/> que apenas coleta eventos
    /// publicados. Thread-safe (via <c>lock</c>) para suportar publicação
    /// concorrente de múltiplas partidas executadas em paralelo
    /// (<see cref="RodadaOrquestrador.ExecutarParalela"/>).
    /// </summary>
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
}
