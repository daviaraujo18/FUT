using FutSimulator.App;
using FutSimulator.CompetitionSystem;
using FutSimulator.Core;
using FutSimulator.Draft;
using FutSimulator.MatchEngine;
using FutSimulator.Persistence;
using FutSimulator.Season;
using FutSimulator.Stats;
using FutSimulator.World;
using Xunit;

namespace FutSimulator.Tests.App;

/// <summary>
/// Correção pós-Sprint 8 (Bug Finder — débito técnico crítico, <c>iteration_8.md</c>
/// Tarefa 8.15): além de <see cref="Persistence.Tests.SaveLoadMataMataTests"/>
/// (nível genérico <c>Fase</c>/<c>ConfrontoMataMata</c>), estes testes cobrem
/// especificamente a metade da correção que vive em <c>App</c>:
/// <see cref="SeasonCalendario.ObterTodasAsFases"/>/
/// <see cref="SeasonCalendario.ObterTodosOsConfrontosMataMata"/>/
/// <see cref="SeasonCalendario.ParaOrquestracaoSnapshot"/>/
/// <see cref="SeasonCalendario.ReconstruirDeSnapshot"/> — os cursores de
/// orquestração (qual rodada/fase de cada torneio já foi processada) que a
/// versão 1 do schema simplesmente não persistia.
/// </summary>
public class SeasonCalendarioPersistenceTests
{
    private static Clube CriarClube(string id, string nome) => new(
        ClubeId.From(id), nome, "Brasil", "XXX", "#FFF",
        EstadioId.From($"estadio_{id}"), new List<string> { "Brasileirao" });

    private static Jogador CriarJogador(string id, string nome, Posicao posicao, ClubeId clubeOrigem) => new(
        JogadorId.From(id), nome, 25, "Brasil", posicao, new List<Posicao>(),
        new AtributosTecnicos(70, 65, 60, 55, 50, 75),
        new AtributosFisicos(70, 65, 60, 55),
        new AtributosMentais(70, 65, 60, 55),
        clubeOrigem);

    private static ClubeParticipante CriarParticipanteConfigurado(string clubeId, string nome, string formacaoNome = "4-4-2")
    {
        var clube = CriarClube(clubeId, nome);
        var formacao = Formacao.Criar(formacaoNome).Value;
        var participante = new ClubeParticipante(clube, formacao);

        var slots = FormacaoHelper.ObterSlots(formacaoNome).Value;
        var elenco = slots.Select((s, i) => CriarJogador($"{clubeId}_j{i:D2}", $"Jogador {clubeId} {i}", s.Posicao, clube.Id)).ToList();
        participante.PreencherElenco(elenco);

        var ids = elenco.Select(j => j.Id).ToArray();
        participante.Escalacao = Escalacao.Criar(ids.Take(11).ToArray(), ids.Skip(11).Take(9).ToArray(), ids[0]).Value;
        participante.TeamIdentity = TeamIdentity.Default;

        return participante;
    }

    private static CompetitionConfig CriarConfigBrasileirao(int numeroParticipantes) => new(
        Nome: "Brasileirao",
        Formato: FormatoCompeticao.PontosCorridos,
        NumeroRodadas: 1,
        NumeroParticipantes: numeroParticipantes,
        CriteriosDesempate: new List<string> { "vitorias", "saldoDeGols", "golsPro" },
        KnockoutRules: new KnockoutRules(TemProrrogacao: false, TemPenaltis: false, GolForaDesempata: false),
        ClassificadosPorFase: 0);

    private static CompetitionConfig CriarConfigCopaDoBrasil(int numeroParticipantes) => new(
        Nome: "CopaDoBrasil",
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

    private static (TorneiosParticipantes torneios, Dictionary<ClubeParticipanteId, ClubeParticipante> clubesParticipantes)
        CriarFixtureTresTorneios()
    {
        var clubesBrasileirao = Enumerable.Range(0, 4).Select(i => CriarParticipanteConfigurado($"br{i}", $"Brasileirao FC {i}")).ToList();
        var clubesCopa = Enumerable.Range(0, 4).Select(i => CriarParticipanteConfigurado($"cb{i}", $"Copa FC {i}")).ToList();
        var clubesLibertadores = Enumerable.Range(0, 4).Select(i => CriarParticipanteConfigurado($"lib{i}", $"Libertadores FC {i}")).ToList();

        var torneios = new TorneiosParticipantes(
            CriarConfigBrasileirao(4), clubesBrasileirao,
            CriarConfigCopaDoBrasil(4), clubesCopa,
            CriarConfigLibertadores(4, tamanhoGrupo: 4, classificadosPorFase: 2), clubesLibertadores);

        var todosOsClubes = clubesBrasileirao.Concat(clubesCopa).Concat(clubesLibertadores).ToDictionary(c => c.Id, c => c);

        return (torneios, todosOsClubes);
    }

    private static SeasonLoopOrquestrador CriarLoop()
    {
        var matchEngine = new MatchEngineService();
        var matchSetupService = new MatchSetupService(
            new PreMatchValidator(new EscalacaoValidator()), new IAEscalacaoGenerator(), new IATeamIdentityGenerator());
        var rodadaOrquestrador = new RodadaOrquestrador(matchEngine, matchSetupService);

        return new(
            new DraftOrchestrator(new DraftSorter(), new DraftChoiceHandler()),
            new EscalacaoValidator(),
            new IAEscalacaoGenerator(),
            new IATeamIdentityGenerator(),
            new CompetitionOrquestrador(rodadaOrquestrador),
            new MataMataOrquestrador(matchEngine),
            matchSetupService);
    }

    private static IReadOnlyDictionary<JogadorId, EstatisticaJogador> EstatisticasJogadoresVazias() => new Dictionary<JogadorId, EstatisticaJogador>();
    private static IReadOnlyDictionary<ClubeParticipanteId, EstatisticaClube> EstatisticasClubesVazias() => new Dictionary<ClubeParticipanteId, EstatisticaClube>();

    [Fact]
    public void SaveLoad_CalendarioDeTemporadaCompleta_ReconstroiCursoresECampeoesIdenticos()
    {
        var (torneios, clubesParticipantes) = CriarFixtureTresTorneios();
        var temporada = new Temporada(seed: 2024UL);
        Assert.True(temporada.AvancarParaEmAndamento().IsSuccess);

        var seasonEngine = new RandomEngine(2024);
        var loop = CriarLoop();

        var calendario = loop.GerarCalendario(temporada, torneios, seasonEngine);

        // Tarefa 9.4: agregador da temporada assinado ao bus desde antes do
        // início do loop (CA1) — o loop reaproveita a acumulação existente.
        var eventBus = new InProcessEventBus();
        var agregadorEstatisticas = new EstatisticaAggregator();
        agregadorEstatisticas.Subscribe(eventBus);

        loop.ExecutarTemporadaCompleta(temporada, calendario, torneios, clubesParticipantes, seasonEngine, eventBus, agregadorEstatisticas, new FutSimulator.Debug.DebugInspector());

        Assert.True(calendario.TemporadaCompleta);
        Assert.Equal(SeasonState.Encerrada, temporada.Estado);

        var caminho = Path.Combine(Path.GetTempPath(), $"fut_save_calendario_{Guid.NewGuid():N}.json");
        try
        {
            SeasonSaveService.Salvar(
                temporada,
                clubesParticipantes.Values.ToList(),
                calendario.ObterTodasAsFases(),
                new List<global::FutSimulator.CompetitionSystem.ClassificacaoFase> { calendario.ClassificacaoBrasileirao, calendario.ClassificacaoLibertadoresGrupos },
                EstatisticasJogadoresVazias(),
                EstatisticasClubesVazias(),
                caminho,
                eventosAcumulados: Array.Empty<global::FutSimulator.Persistence.EventoDePartidaSnapshot>(),
                records: null,
                confrontosMataMata: calendario.ObterTodosOsConfrontosMataMata(),
                orquestracao: calendario.ParaOrquestracaoSnapshot());

            var loadResult = SeasonLoadService.Carregar(caminho);
            Assert.NotNull(loadResult.Orquestracao);

            var reconstruido = SeasonCalendario.ReconstruirDeSnapshot(
                loadResult.Fases,
                loadResult.Classificacoes,
                loadResult.ConfrontosMataMata,
                loadResult.Orquestracao!,
                torneios.ConfigBrasileirao.Nome,
                torneios.ConfigCopaDoBrasil.Nome,
                torneios.ConfigLibertadores.Nome);

            // Cursores/estado de orquestração idênticos (o que a versão 1 do
            // schema perdia por completo).
            Assert.Equal(calendario.BrasileiraoCursor, reconstruido.BrasileiraoCursor);
            Assert.Equal(calendario.FaseCopaDoBrasilAtualIndice, reconstruido.FaseCopaDoBrasilAtualIndice);
            Assert.Equal(calendario.CopaDoBrasilCursor, reconstruido.CopaDoBrasilCursor);
            Assert.Equal(calendario.LibertadoresGruposCursor, reconstruido.LibertadoresGruposCursor);
            Assert.Equal(calendario.LibertadoresGruposResolvidos, reconstruido.LibertadoresGruposResolvidos);
            Assert.Equal(calendario.FaseMataMataLibertadoresAtualIndice, reconstruido.FaseMataMataLibertadoresAtualIndice);
            Assert.Equal(calendario.LibertadoresMataMataCursor, reconstruido.LibertadoresMataMataCursor);
            Assert.Equal(calendario.CampeaoCopaDoBrasil, reconstruido.CampeaoCopaDoBrasil);
            Assert.Equal(calendario.CampeaoLibertadores, reconstruido.CampeaoLibertadores);
            Assert.True(reconstruido.TemporadaCompleta);

            Assert.Equal(
                SeasonLoopOrquestrador.ObterCampeaoBrasileirao(calendario, torneios.ConfigBrasileirao),
                SeasonLoopOrquestrador.ObterCampeaoBrasileirao(reconstruido, torneios.ConfigBrasileirao));

            // Todos os ConfrontoMataMata (Copa do Brasil + Libertadores) restaurados, mesma contagem.
            int totalOriginal = calendario.ConfrontosMataMataCopaDoBrasil.Values.Sum(l => l.Count)
                + calendario.ConfrontosMataMataLibertadores.Values.Sum(l => l.Count);
            int totalReconstruido = reconstruido.ConfrontosMataMataCopaDoBrasil.Values.Sum(l => l.Count)
                + reconstruido.ConfrontosMataMataLibertadores.Values.Sum(l => l.Count);
            Assert.Equal(totalOriginal, totalReconstruido);
            Assert.True(totalOriginal > 0);
        }
        finally
        {
            if (File.Exists(caminho))
            {
                File.Delete(caminho);
            }
        }
    }
}
