using FutSimulator.CompetitionSystem;
using FutSimulator.Core;
using FutSimulator.MatchEngine;
using FutSimulator.Persistence;
using FutSimulator.Season;
using FutSimulator.Stats;
using FutSimulator.World;
using Xunit;

namespace FutSimulator.Tests.Persistence;

/// <summary>
/// Correção pós-Sprint 8 (Bug Finder — débito técnico crítico registrado em
/// <c>iteration_8.md</c>, Tarefa 8.15): <see cref="SeasonSnapshot"/>/
/// <see cref="SeasonSaveService"/>/<see cref="SeasonLoadService"/> não
/// persistiam o estado de <see cref="ConfrontoMataMata"/> (incluindo
/// <see cref="ConfrontoMataMata.ClassificadoPorDesempate"/>, RN-22) — save/load
/// no meio de um torneio de mata-mata (Copa do Brasil/fase eliminatória da
/// Libertadores) perdia essa informação. Estes testes cobrem exatamente o
/// cenário que faltava, no mesmo espírito de <c>SaveLoadContinuacaoTests</c>
/// (Tarefa 8.11): operando sobre o modelo genérico
/// <see cref="Fase"/>/<see cref="Rodada"/>/<see cref="Confronto"/>/
/// <see cref="ConfrontoMataMata"/> — o contrato real de <c>Persistence</c> —
/// sem depender de <c>App.SeasonCalendario</c>.
/// </summary>
public class SaveLoadMataMataTests
{
    // ──────────────────────────────
    // Fixture
    // ──────────────────────────────

    private static Clube CriarClube(string id, string nome) =>
        new(ClubeId.From(id), nome, "Brasil", "XXX", "#FFF", EstadioId.From($"estadio_{id}"), new List<string> { "CopaDoBrasil" });

    private static ClubeParticipante CriarClubeParticipante(string id, string nome)
    {
        var clube = CriarClube(id, nome);
        var formacao = Formacao.Criar("4-4-2").Value;
        return new ClubeParticipante(clube, formacao);
    }

    private static CompetitionConfig CriarConfigMataMata(int numeroParticipantes) => new(
        Nome: "CopaDoBrasil",
        Formato: FormatoCompeticao.MataMataPuro,
        NumeroRodadas: 1,
        NumeroParticipantes: numeroParticipantes,
        CriteriosDesempate: new List<string> { "vitorias" },
        KnockoutRules: new KnockoutRules(TemProrrogacao: true, TemPenaltis: true, GolForaDesempata: false, MinutosProrrogacao: 30),
        ClassificadosPorFase: 0);

    private static Confronto CriarConfrontoEncerrado(
        ClubeParticipanteId mandanteId, ClubeParticipanteId visitanteId, string competicaoNome,
        FaseId faseId, int rodadaIndice, int golsMandante, int golsVisitante)
    {
        var confronto = new Confronto(ConfrontoId.New(), mandanteId, visitanteId, competicaoNome, faseId, rodadaIndice);
        confronto.IniciarPartida();
        confronto.RegistrarResultado(new MatchResult(
            placarFinal: new Score(golsMandante, golsVisitante),
            eventos: Array.Empty<EventoDePartida>(),
            motivoEncerramento: MotivoEncerramento.TempoNormal,
            totalTicksExecutados: 5400,
            duracaoReal: TimeSpan.FromMinutes(90)));
        return confronto;
    }

    private static IReadOnlyDictionary<JogadorId, EstatisticaJogador> EstatisticasJogadoresVazias() => new Dictionary<JogadorId, EstatisticaJogador>();
    private static IReadOnlyDictionary<ClubeParticipanteId, EstatisticaClube> EstatisticasClubesVazias() => new Dictionary<ClubeParticipanteId, EstatisticaClube>();

    // ──────────────────────────────
    // Teste 1 — round-trip estrutural de um ConfrontoMataMata com
    // ClassificadoPorDesempate (RN-22), no meio de um torneio (fase seguinte
    // ainda não gerada).
    // ──────────────────────────────

    [Fact]
    public void SaveLoad_ConfrontoMataMataComClassificadoPorDesempate_RestauraEstadoCompletoAposLoad()
    {
        var temporada = new Temporada(seed: 777UL);
        temporada.AvancarParaEmAndamento();

        var clubeA = CriarClubeParticipante("clubeA", "Clube A");
        var clubeB = CriarClubeParticipante("clubeB", "Clube B");
        var clubes = new List<ClubeParticipante> { clubeA, clubeB };

        var config = CriarConfigMataMata(2);
        var faseId = FaseId.New();
        var fase = new Fase(faseId, "Final", config, indice: 0);

        // Jogo único, agregado empatado — exige partida de desempate.
        var jogo1 = CriarConfrontoEncerrado(clubeA.Id, clubeB.Id, "CopaDoBrasil", faseId, rodadaIndice: 0, golsMandante: 1, golsVisitante: 1);
        fase.AdicionarRodada(new Rodada(RodadaId.New(), indice: 0, new[] { jogo1 }));

        var confrontoMataMata = new ConfrontoMataMata(faseId, jogo1, jogoUnico: true);
        Assert.True(confrontoMataMata.EmpateAgregado());
        confrontoMataMata.RegistrarClassificadoPorDesempate(clubeB.Id);

        var caminho = Path.Combine(Path.GetTempPath(), $"fut_save_matamata_{Guid.NewGuid():N}.json");
        try
        {
            SeasonSaveService.Salvar(
                temporada, clubes, new List<Fase> { fase }, new List<ClassificacaoFase>(),
                EstatisticasJogadoresVazias(), EstatisticasClubesVazias(), caminho,
                eventosAcumulados: Array.Empty<EventoDePartidaSnapshot>(), records: null,
                confrontosMataMata: new[] { confrontoMataMata });

            var loadResult = SeasonLoadService.Carregar(caminho);

            Assert.Single(loadResult.ConfrontosMataMata);
            var restaurado = loadResult.ConfrontosMataMata[0];

            Assert.Equal(faseId, restaurado.FaseId);
            Assert.Equal(clubeA.Id, restaurado.ClubeAId);
            Assert.Equal(clubeB.Id, restaurado.ClubeBId);
            Assert.True(restaurado.JogoUnico);
            Assert.Null(restaurado.Jogo2);
            Assert.True(restaurado.EmpateAgregado());
            Assert.Equal(clubeB.Id, restaurado.ClassificadoPorDesempate);
            Assert.Equal(clubeB.Id, restaurado.ClassificadoFinal());

            // O Confronto (jogo1) referenciado pelo ConfrontoMataMata restaurado
            // é a MESMA instância reconstruída dentro de loadResult.Fases — nunca
            // uma cópia divergente — garantindo que a temporada possa continuar
            // a partir de um único grafo de objetos consistente.
            Assert.Same(loadResult.Fases[0].Rodadas[0].Confrontos[0], restaurado.Jogo1);
        }
        finally
        {
            if (File.Exists(caminho))
            {
                File.Delete(caminho);
            }
        }
    }

    // ──────────────────────────────
    // Teste 2 — save no meio de um torneio de mata-mata (semifinal resolvida,
    // final ainda não gerada), load, continuação até o campeão, comparando
    // com a execução sem interrupção (mesmo padrão de
    // SaveLoadContinuacaoTests.SaveLoadContinuacao_*).
    // ──────────────────────────────

    private sealed record EstadoSemifinal(
        FaseId FaseSemiId,
        Fase FaseSemi,
        List<ConfrontoMataMata> ConfrontosSemi,
        ClubeParticipanteId ClubeA, ClubeParticipanteId ClubeB, ClubeParticipanteId ClubeC, ClubeParticipanteId ClubeD);

    /// <summary>
    /// Monta a semifinal (2 confrontos de jogo único): A x B decidido no
    /// tempo normal (sem desempate); C x D empatado no agregado, decidido por
    /// desempate (RN-22) — exercita exatamente o dado que a versão 1 do
    /// schema perdia.
    /// </summary>
    private static EstadoSemifinal MontarSemifinal(CompetitionConfig config, IReadOnlyList<ClubeParticipante> clubes)
    {
        var faseSemiId = FaseId.New();
        var faseSemi = new Fase(faseSemiId, "Semifinal", config, indice: 0);

        var clubeA = clubes[0].Id;
        var clubeB = clubes[1].Id;
        var clubeC = clubes[2].Id;
        var clubeD = clubes[3].Id;

        var jogoAB = CriarConfrontoEncerrado(clubeA, clubeB, "CopaDoBrasil", faseSemiId, rodadaIndice: 0, golsMandante: 2, golsVisitante: 0);
        var jogoCD = CriarConfrontoEncerrado(clubeC, clubeD, "CopaDoBrasil", faseSemiId, rodadaIndice: 0, golsMandante: 1, golsVisitante: 1);
        faseSemi.AdicionarRodada(new Rodada(RodadaId.New(), indice: 0, new[] { jogoAB, jogoCD }));

        var confrontoAB = new ConfrontoMataMata(faseSemiId, jogoAB, jogoUnico: true);
        var confrontoCD = new ConfrontoMataMata(faseSemiId, jogoCD, jogoUnico: true);
        Assert.True(confrontoCD.EmpateAgregado());
        confrontoCD.RegistrarClassificadoPorDesempate(clubeD);

        var confrontosSemi = new List<ConfrontoMataMata> { confrontoAB, confrontoCD };
        Assert.True(CompetitionOrquestrador.FaseMataMataCompleta(confrontosSemi));

        return new EstadoSemifinal(faseSemiId, faseSemi, confrontosSemi, clubeA, clubeB, clubeC, clubeD);
    }

    /// <summary>Avança para a final a partir da semifinal completa e resolve o campeão (jogo único, sem empate — final decidida no tempo normal).</summary>
    private static ClubeParticipanteId ExecutarFinalERetornarCampeao(
        CompetitionConfig config, EstadoSemifinal semifinal)
    {
        var faseFinal = new Fase(FaseId.New(), "Final", config, indice: 1);
        var rodadaFinal = CompetitionOrquestrador.AvancarFaseMataMata(faseFinal, semifinal.ConfrontosSemi);

        var jogoFinal = rodadaFinal.Confrontos[0];
        jogoFinal.IniciarPartida();
        jogoFinal.RegistrarResultado(new MatchResult(
            placarFinal: new Score(1, 0),
            eventos: Array.Empty<EventoDePartida>(),
            motivoEncerramento: MotivoEncerramento.TempoNormal,
            totalTicksExecutados: 5400,
            duracaoReal: TimeSpan.FromMinutes(90)));

        var confrontoFinal = new ConfrontoMataMata(faseFinal.Id, jogoFinal, jogoUnico: true);
        return confrontoFinal.ClassificadoFinal();
    }

    [Fact]
    public void SaveLoadContinuacao_MataMataInterrompidoAposSemifinal_ProduzMesmoCampeaoQueExecucaoSemInterrupcao()
    {
        var clubes = new List<ClubeParticipante>
        {
            CriarClubeParticipante("clubeA", "Clube A"),
            CriarClubeParticipante("clubeB", "Clube B"),
            CriarClubeParticipante("clubeC", "Clube C"),
            CriarClubeParticipante("clubeD", "Clube D"),
        };
        var config = CriarConfigMataMata(4);

        // Execução sem interrupção.
        var semifinalA = MontarSemifinal(config, clubes);
        var campeaoSemInterrupcao = ExecutarFinalERetornarCampeao(config, semifinalA);

        // Execução com interrupção: semifinal resolvida, save, load, só então a final.
        var semifinalB = MontarSemifinal(config, clubes);

        var temporada = new Temporada(seed: 4242UL);
        temporada.AvancarParaEmAndamento();

        var caminho = Path.Combine(Path.GetTempPath(), $"fut_save_matamata_continuacao_{Guid.NewGuid():N}.json");
        ClubeParticipanteId campeaoComInterrupcao;
        try
        {
            SeasonSaveService.Salvar(
                temporada, clubes, new List<Fase> { semifinalB.FaseSemi }, new List<ClassificacaoFase>(),
                EstatisticasJogadoresVazias(), EstatisticasClubesVazias(), caminho,
                eventosAcumulados: Array.Empty<EventoDePartidaSnapshot>(), records: null,
                confrontosMataMata: semifinalB.ConfrontosSemi);

            var loadResult = SeasonLoadService.Carregar(caminho);

            var faseSemiRestaurada = loadResult.Fases.Single(f => f.Id == semifinalB.FaseSemiId);
            var confrontosSemiRestaurados = loadResult.ConfrontosMataMata;

            Assert.Equal(2, confrontosSemiRestaurados.Count);
            Assert.True(CompetitionOrquestrador.FaseMataMataCompleta(confrontosSemiRestaurados));

            // O confronto que dependia de desempate deve ter sido restaurado
            // com o classificado correto (RN-22) — é exatamente esse dado que
            // a versão 1 do schema perdia, quebrando a continuação abaixo.
            var confrontoCDRestaurado = confrontosSemiRestaurados.Single(c => c.ClubeAId == semifinalB.ClubeC || c.ClubeBId == semifinalB.ClubeC);
            Assert.Equal(semifinalB.ClubeD, confrontoCDRestaurado.ClassificadoPorDesempate);

            var semifinalRestaurada = new EstadoSemifinal(
                faseSemiRestaurada.Id, faseSemiRestaurada, confrontosSemiRestaurados.ToList(),
                semifinalB.ClubeA, semifinalB.ClubeB, semifinalB.ClubeC, semifinalB.ClubeD);

            campeaoComInterrupcao = ExecutarFinalERetornarCampeao(config, semifinalRestaurada);
        }
        finally
        {
            if (File.Exists(caminho))
            {
                File.Delete(caminho);
            }
        }

        Assert.Equal(campeaoSemInterrupcao, campeaoComInterrupcao);
        Assert.Equal(semifinalA.ClubeA, campeaoSemInterrupcao); // A venceu B; D venceu C no desempate; final decidida a favor do mandante (A).
    }
}
