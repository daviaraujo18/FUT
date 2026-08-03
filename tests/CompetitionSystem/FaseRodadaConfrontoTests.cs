using FutSimulator.CompetitionSystem;
using FutSimulator.MatchEngine;
using FutSimulator.Season;
using FutSimulator.World;
using Xunit;

namespace FutSimulator.Tests.CompetitionSystem;

/// <summary>
/// Testes de aceite da Tarefa 7.1 (Sprint 7): entidades de domínio
/// Fase/Rodada/Confronto do CompetitionSystem.
/// </summary>
public class FaseRodadaConfrontoTests
{
    private static CompetitionConfig CriarConfig(string nome = "Brasileirão") => new(
        Nome: nome,
        Formato: FormatoCompeticao.PontosCorridos,
        NumeroRodadas: 38,
        NumeroParticipantes: 20,
        CriteriosDesempate: new List<string> { "Pontos", "Vitorias", "SaldoDeGols" },
        KnockoutRules: new KnockoutRules(TemProrrogacao: false, TemPenaltis: false, GolForaDesempata: false),
        ClassificadosPorFase: 20);

    private static MatchResult CriarMatchResult(int golsMandante, int golsVisitante) => new(
        placarFinal: new Score(golsMandante, golsVisitante),
        eventos: new List<EventoDePartida>(),
        motivoEncerramento: MotivoEncerramento.TempoNormal,
        totalTicksExecutados: 5400,
        duracaoReal: TimeSpan.FromMinutes(90));

    // --- Fase --------------------------------------------------------

    [Fact]
    public void Fase_ReferenciaCorretamente_CompetitionConfigDeOrigem()
    {
        var config = CriarConfig();

        var fase = new Fase(FaseId.New(), "Turno Único", config, indice: 0);

        Assert.Same(config, fase.CompetitionConfig);
        Assert.Equal("Turno Único", fase.Nome);
        Assert.Equal(0, fase.Indice);
        Assert.Empty(fase.Rodadas);
    }

    [Fact]
    public void Fase_RecusaConstrucao_ComNomeVazio()
    {
        var config = CriarConfig();

        Assert.Throws<ArgumentException>(() => new Fase(FaseId.New(), "", config, indice: 0));
    }

    [Fact]
    public void Fase_RecusaConstrucao_ComCompetitionConfigNulo()
    {
        Assert.Throws<ArgumentNullException>(() => new Fase(FaseId.New(), "Turno Único", null!, indice: 0));
    }

    [Fact]
    public void Fase_AdicionarRodada_AcumulaNaListaExposta()
    {
        var config = CriarConfig();
        var fase = new Fase(FaseId.New(), "Turno Único", config, indice: 0);
        var confrontos = new List<Confronto>
        {
            new(ConfrontoId.New(), ClubeParticipanteId.New(), ClubeParticipanteId.New(), config.Nome, fase.Id, 0)
        };
        var rodada = new Rodada(RodadaId.New(), 0, confrontos);

        fase.AdicionarRodada(rodada);

        Assert.Single(fase.Rodadas);
        Assert.Same(rodada, fase.Rodadas[0]);
    }

    // --- Rodada --------------------------------------------------------

    [Fact]
    public void Rodada_AceitaConfrontos_SemClubeDuplicado()
    {
        var config = CriarConfig();
        var faseId = FaseId.New();
        var a = ClubeParticipanteId.New();
        var b = ClubeParticipanteId.New();
        var c = ClubeParticipanteId.New();
        var d = ClubeParticipanteId.New();

        var confrontos = new List<Confronto>
        {
            new(ConfrontoId.New(), a, b, config.Nome, faseId, 0),
            new(ConfrontoId.New(), c, d, config.Nome, faseId, 0)
        };

        var rodada = new Rodada(RodadaId.New(), 0, confrontos);

        Assert.Equal(2, rodada.Confrontos.Count);
    }

    [Fact]
    public void Rodada_RecusaClubeDuplicado_ComoMandanteEmDoisConfrontos()
    {
        var config = CriarConfig();
        var faseId = FaseId.New();
        var a = ClubeParticipanteId.New();
        var b = ClubeParticipanteId.New();
        var c = ClubeParticipanteId.New();

        var confrontos = new List<Confronto>
        {
            new(ConfrontoId.New(), a, b, config.Nome, faseId, 0),
            new(ConfrontoId.New(), a, c, config.Nome, faseId, 0)
        };

        Assert.Throws<InvalidOperationException>(() => new Rodada(RodadaId.New(), 0, confrontos));
    }

    [Fact]
    public void Rodada_RecusaClubeDuplicado_ComoMandanteEVisitanteEmConfrontosDiferentes()
    {
        var config = CriarConfig();
        var faseId = FaseId.New();
        var a = ClubeParticipanteId.New();
        var b = ClubeParticipanteId.New();
        var c = ClubeParticipanteId.New();

        var confrontos = new List<Confronto>
        {
            new(ConfrontoId.New(), a, b, config.Nome, faseId, 0),
            new(ConfrontoId.New(), c, a, config.Nome, faseId, 0)
        };

        Assert.Throws<InvalidOperationException>(() => new Rodada(RodadaId.New(), 0, confrontos));
    }

    [Fact]
    public void Rodada_RecusaIndiceNegativo()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Rodada(RodadaId.New(), -1, new List<Confronto>()));
    }

    // --- Confronto --------------------------------------------------------

    [Fact]
    public void Confronto_IniciaAgendado_SemPlacar()
    {
        var config = CriarConfig();
        var confronto = new Confronto(
            ConfrontoId.New(), ClubeParticipanteId.New(), ClubeParticipanteId.New(),
            config.Nome, FaseId.New(), 0);

        Assert.Equal(StatusConfronto.Agendado, confronto.Status);
        Assert.Null(confronto.Placar);
    }

    [Fact]
    public void Confronto_RecusaMandanteIgualVisitante()
    {
        var config = CriarConfig();
        var clube = ClubeParticipanteId.New();

        Assert.Throws<ArgumentException>(() =>
            new Confronto(ConfrontoId.New(), clube, clube, config.Nome, FaseId.New(), 0));
    }

    [Fact]
    public void Confronto_RegistrarResultado_AtualizaPlacarEStatus_ApartirDeMatchResult()
    {
        var config = CriarConfig();
        var mandanteId = ClubeParticipanteId.New();
        var visitanteId = ClubeParticipanteId.New();
        var confronto = new Confronto(ConfrontoId.New(), mandanteId, visitanteId, config.Nome, FaseId.New(), 0);
        var resultado = CriarMatchResult(golsMandante: 2, golsVisitante: 1);

        confronto.RegistrarResultado(resultado);

        Assert.Equal(StatusConfronto.Encerrado, confronto.Status);
        Assert.NotNull(confronto.Placar);
        Assert.Equal(2, confronto.Placar!.Value.Mandante);
        Assert.Equal(1, confronto.Placar!.Value.Visitante);
        // Identidade preservada após a atualização de resultado.
        Assert.Equal(mandanteId, confronto.MandanteId);
        Assert.Equal(visitanteId, confronto.VisitanteId);
    }

    [Fact]
    public void Confronto_RecusaMutacaoDeIdentidade_AposCriacao()
    {
        // A identidade (MandanteId, VisitanteId, CompeticaoNome, FaseId, RodadaIndice)
        // é exposta apenas via propriedades get-only, sem nenhum método/setter
        // público que permita alterá-la após a construção — comprovado por
        // reflexão: nenhuma propriedade de identidade possui setter público.
        var tipo = typeof(Confronto);
        var propriedadesDeIdentidade = new[] { "MandanteId", "VisitanteId", "CompeticaoNome", "FaseId", "RodadaIndice", "Id" };

        foreach (var nomePropriedade in propriedadesDeIdentidade)
        {
            var propriedade = tipo.GetProperty(nomePropriedade);
            Assert.NotNull(propriedade);
            Assert.False(propriedade!.CanWrite && propriedade.SetMethod!.IsPublic,
                $"Propriedade de identidade '{nomePropriedade}' não deve ter setter público.");
        }
    }

    [Fact]
    public void Confronto_RecusaRegistrarResultado_QuandoJaEncerrado()
    {
        var config = CriarConfig();
        var confronto = new Confronto(
            ConfrontoId.New(), ClubeParticipanteId.New(), ClubeParticipanteId.New(),
            config.Nome, FaseId.New(), 0);
        confronto.RegistrarResultado(CriarMatchResult(1, 0));

        Assert.Throws<InvalidOperationException>(() => confronto.RegistrarResultado(CriarMatchResult(2, 2)));
    }

    [Fact]
    public void Confronto_IniciarPartida_TransicionaParaEmAndamento()
    {
        var config = CriarConfig();
        var confronto = new Confronto(
            ConfrontoId.New(), ClubeParticipanteId.New(), ClubeParticipanteId.New(),
            config.Nome, FaseId.New(), 0);

        confronto.IniciarPartida();

        Assert.Equal(StatusConfronto.EmAndamento, confronto.Status);
    }

    [Fact]
    public void Confronto_RecusaIniciarPartida_QuandoNaoAgendado()
    {
        var config = CriarConfig();
        var confronto = new Confronto(
            ConfrontoId.New(), ClubeParticipanteId.New(), ClubeParticipanteId.New(),
            config.Nome, FaseId.New(), 0);
        confronto.IniciarPartida();

        Assert.Throws<InvalidOperationException>(() => confronto.IniciarPartida());
    }
}
