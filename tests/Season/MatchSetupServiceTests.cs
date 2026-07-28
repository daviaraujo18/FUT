using FutSimulator.Core;
using FutSimulator.Season;
using FutSimulator.World;

namespace FutSimulator.Tests.Season;

public class MatchSetupServiceTests
{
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

    private static List<Jogador> CriarElenco(string formacaoNome)
    {
        var slots = FormacaoHelper.ObterSlots(formacaoNome).Value;
        return slots.Select((s, i) => CriarJogador($"j{i:D2}", s.Posicao)).ToList();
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
        var elenco = CriarElenco(formacaoNome);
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

    private static MatchSetupService CriarService()
    {
        return new MatchSetupService(
            new PreMatchValidator(new EscalacaoValidator()),
            new IAEscalacaoGenerator(),
            new IATeamIdentityGenerator());
    }

    [Fact]
    public void PrepararPartida_AmbosConfigurados_RetornaSuccess()
    {
        var mandante = CriarParticipanteConfigurado("cA", "Mandante", "4-4-2");
        var visitante = CriarParticipanteConfigurado("cB", "Visitante", "4-3-3");

        var service = CriarService();
        var result = service.PrepararPartida(mandante, visitante, 1, new RandomEngine(12345));

        Assert.True(result.IsSuccess);
        var request = result.Value;
        Assert.Equal(mandante.Id, request.MandanteId);
        Assert.Equal(visitante.Id, request.VisitanteId);
        Assert.Equal(1, request.PartidaIndex);
    }

    [Fact]
    public void PrepararPartida_MandanteSemEscalacao_RetornaFailure()
    {
        var mandante = CriarParticipanteConfigurado("cA", "Mandante", "4-4-2");
        mandante.Escalacao = null;
        var visitante = CriarParticipanteConfigurado("cB", "Visitante", "4-3-3");

        var service = CriarService();
        var result = service.PrepararPartida(mandante, visitante, 1, new RandomEngine(12345));

        Assert.True(result.IsFailure);
        Assert.Equal("PRE_MATCH_VALIDATION_FAILED", result.Error.Code);
        Assert.Contains("mandante", result.Error.Message);
        Assert.Contains("escalação", result.Error.Message);
    }

    [Fact]
    public void PrepararPartida_VisitanteSemEscalacao_RetornaFailure()
    {
        var mandante = CriarParticipanteConfigurado("cA", "Mandante", "4-4-2");
        var visitante = CriarParticipanteConfigurado("cB", "Visitante", "4-3-3");
        visitante.Escalacao = null;

        var service = CriarService();
        var result = service.PrepararPartida(mandante, visitante, 1, new RandomEngine(12345));

        Assert.True(result.IsFailure);
        Assert.Equal("PRE_MATCH_VALIDATION_FAILED", result.Error.Code);
        Assert.Contains("visitante", result.Error.Message);
        Assert.Contains("escalação", result.Error.Message);
    }

    [Fact]
    public void PrepararPartida_MandanteSemTeamIdentity_RetornaFailure()
    {
        var mandante = CriarParticipanteConfigurado("cA", "Mandante", "4-4-2");
        mandante.TeamIdentity = null;
        var visitante = CriarParticipanteConfigurado("cB", "Visitante", "4-3-3");

        var service = CriarService();
        var result = service.PrepararPartida(mandante, visitante, 1, new RandomEngine(12345));

        Assert.True(result.IsFailure);
        Assert.Equal("PRE_MATCH_VALIDATION_FAILED", result.Error.Code);
        Assert.Contains("mandante", result.Error.Message);
        Assert.Contains("TeamIdentity", result.Error.Message);
    }

    [Fact]
    public void PrepararPartida_VisitanteSemTeamIdentity_RetornaFailure()
    {
        var mandante = CriarParticipanteConfigurado("cA", "Mandante", "4-4-2");
        var visitante = CriarParticipanteConfigurado("cB", "Visitante", "4-3-3");
        visitante.TeamIdentity = null;

        var service = CriarService();
        var result = service.PrepararPartida(mandante, visitante, 1, new RandomEngine(12345));

        Assert.True(result.IsFailure);
        Assert.Equal("PRE_MATCH_VALIDATION_FAILED", result.Error.Code);
        Assert.Contains("visitante", result.Error.Message);
        Assert.Contains("TeamIdentity", result.Error.Message);
    }

    [Fact]
    public void PrepararPartida_EscalacaoInvalida_RetornaFailure()
    {
        var visitante = CriarParticipanteConfigurado("cB", "Visitante", "4-3-3");

        // Cria participante com jogador fora de posicao no slot 0
        var clube = CriarClube("cA", "Mandante");
        var formacao = Formacao.Criar("4-4-2").Value;
        var mandante = new ClubeParticipante(clube, formacao);
        var slots = FormacaoHelper.ObterSlots(formacao).Value;
        var elenco = slots.Select((s, i) => CriarJogador($"j{i:D2}", s.Posicao)).ToList();
        // Troca goleiro (slot 0) por CentroAvante
        elenco[0] = CriarJogador("fora_pos", Posicao.CentroAvante);
        mandante.PreencherElenco(elenco);
        var ids = elenco.Select(j => j.Id).ToArray();
        mandante.Escalacao = Escalacao.Criar(
            ids.Take(11).ToArray(),
            ids.Skip(11).Take(9).ToArray(),
            ids[0]).Value;
        mandante.TeamIdentity = TeamIdentity.Default;

        var service = CriarService();
        var result = service.PrepararPartida(mandante, visitante, 1, new RandomEngine(12345));

        Assert.True(result.IsFailure);
        Assert.Equal("PRE_MATCH_VALIDATION_FAILED", result.Error.Code);
    }

    [Fact]
    public void PrepararPartida_MandanteNulo_RetornaFailure()
    {
        var visitante = CriarParticipanteConfigurado("cB", "Visitante", "4-3-3");
        var service = CriarService();

        var result = service.PrepararPartida(null!, visitante, 1, new RandomEngine(12345));

        Assert.True(result.IsFailure);
        Assert.Equal("MANDANTE_NULO", result.Error.Code);
    }

    [Fact]
    public void PrepararPartida_VisitanteNulo_RetornaFailure()
    {
        var mandante = CriarParticipanteConfigurado("cA", "Mandante", "4-4-2");
        var service = CriarService();

        var result = service.PrepararPartida(mandante, null!, 1, new RandomEngine(12345));

        Assert.True(result.IsFailure);
        Assert.Equal("VISITANTE_NULO", result.Error.Code);
    }

    [Fact]
    public void PrepararPartida_SeasonEngineNulo_RetornaFailure()
    {
        var mandante = CriarParticipanteConfigurado("cA", "Mandante", "4-4-2");
        var visitante = CriarParticipanteConfigurado("cB", "Visitante", "4-3-3");
        var service = CriarService();

        var result = service.PrepararPartida(mandante, visitante, 1, null!);

        Assert.True(result.IsFailure);
        Assert.Equal("SEASON_ENGINE_NULO", result.Error.Code);
    }

    [Fact]
    public void PrepararPartida_Determinismo_MesmaSeedProduzMesmoResultado()
    {
        var mandante = CriarParticipanteConfigurado("cA", "Mandante", "4-4-2");
        var visitante = CriarParticipanteConfigurado("cB", "Visitante", "4-3-3");
        var service = CriarService();

        var result1 = service.PrepararPartida(mandante, visitante, 1, new RandomEngine(99999));
        var result2 = service.PrepararPartida(mandante, visitante, 1, new RandomEngine(99999));

        Assert.True(result1.IsSuccess);
        Assert.True(result2.IsSuccess);
        Assert.Equal(result1.Value.MatchSeed, result2.Value.MatchSeed);
    }

    [Fact]
    public void PrepararPartida_Determinismo_PartidaDiferenteSeedDiferente()
    {
        var mandante = CriarParticipanteConfigurado("cA", "Mandante", "4-4-2");
        var visitante = CriarParticipanteConfigurado("cB", "Visitante", "4-3-3");
        var service = CriarService();

        var result1 = service.PrepararPartida(mandante, visitante, 1, new RandomEngine(99999));
        var result2 = service.PrepararPartida(mandante, visitante, 2, new RandomEngine(99999));

        Assert.True(result1.IsSuccess);
        Assert.True(result2.IsSuccess);
        Assert.NotEqual(result1.Value.MatchSeed, result2.Value.MatchSeed);
    }

    // ── Bug 11: MatchSeed não deve ter bits estruturalmente zerados ──

    [Fact]
    public void PrepararPartida_MatchSeed_NuncaTemBits31E63Zerados_AposMuitasExecucoes()
    {
        var mandante = CriarParticipanteConfigurado("cA", "Mandante", "4-4-2");
        var visitante = CriarParticipanteConfigurado("cB", "Visitante", "4-3-3");
        var service = CriarService();

        var bit31AssumiuUm = false;
        var bit63AssumiuUm = false;

        for (int seed = 0; seed < 500 && !(bit31AssumiuUm && bit63AssumiuUm); seed++)
        {
            var result = service.PrepararPartida(mandante, visitante, seed, new RandomEngine(seed));
            Assert.True(result.IsSuccess);

            var matchSeed = result.Value.MatchSeed;
            if ((matchSeed & (1UL << 31)) != 0) bit31AssumiuUm = true;
            if ((matchSeed & (1UL << 63)) != 0) bit63AssumiuUm = true;
        }

        Assert.True(bit31AssumiuUm,
            "Bit 31 do MatchSeed nunca assumiu 1 em 500 execuções — indica bit estruturalmente zerado.");
        Assert.True(bit63AssumiuUm,
            "Bit 63 do MatchSeed nunca assumiu 1 em 500 execuções — indica bit estruturalmente zerado.");
    }

    // ── IA auto-setup tests ──

    [Fact]
    public void PrepararPartida_IAMandanteSemEscalacao_GeraAutomaticamente()
    {
        var mandante = CriarParticipanteConfigurado("cA", "Mandante IA", "4-4-2");
        mandante.Escalacao = null;
        mandante.TeamIdentity = null;
        var visitante = CriarParticipanteConfigurado("cB", "Visitante", "4-3-3");

        var service = CriarService();
        var result = service.PrepararPartida(mandante, visitante, 1, new RandomEngine(12345),
            mandanteEhIA: true);

        Assert.True(result.IsSuccess, "Deveria gerar automaticamente para IA.");
        Assert.NotNull(result.Value.EscalacaoMandante);
        Assert.NotNull(result.Value.TeamIdentityMandante);
    }

    [Fact]
    public void PrepararPartida_IAVisitanteSemEscalacao_GeraAutomaticamente()
    {
        var mandante = CriarParticipanteConfigurado("cA", "Mandante", "4-4-2");
        var visitante = CriarParticipanteConfigurado("cB", "Visitante IA", "4-3-3");
        visitante.Escalacao = null;
        visitante.TeamIdentity = null;

        var service = CriarService();
        var result = service.PrepararPartida(mandante, visitante, 1, new RandomEngine(12345),
            visitanteEhIA: true);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value.EscalacaoVisitante);
        Assert.NotNull(result.Value.TeamIdentityVisitante);
    }

    [Fact]
    public void PrepararPartida_UsuarioSemEscalacaoNaoGera_RetornaFailure()
    {
        var mandante = CriarParticipanteConfigurado("cA", "Usuario", "4-4-2");
        mandante.Escalacao = null;
        mandante.TeamIdentity = null;
        var visitante = CriarParticipanteConfigurado("cB", "Visitante IA", "4-3-3");

        var service = CriarService();
        var result = service.PrepararPartida(mandante, visitante, 1, new RandomEngine(12345),
            visitanteEhIA: true);

        Assert.True(result.IsFailure);
        Assert.Equal("PRE_MATCH_VALIDATION_FAILED", result.Error.Code);
    }

    [Fact]
    public void PrepararPartida_AmbosIA_AmbosSemConfig_GeraAutomaticamente()
    {
        var mandante = CriarParticipanteConfigurado("cA", "Mandante IA", "4-4-2");
        mandante.Escalacao = null;
        mandante.TeamIdentity = null;
        var visitante = CriarParticipanteConfigurado("cB", "Visitante IA", "4-3-3");
        visitante.Escalacao = null;
        visitante.TeamIdentity = null;

        var service = CriarService();
        var result = service.PrepararPartida(mandante, visitante, 5, new RandomEngine(99999),
            mandanteEhIA: true, visitanteEhIA: true);

        Assert.True(result.IsSuccess);
        Assert.Equal(5, result.Value.PartidaIndex);
        Assert.NotNull(result.Value.EscalacaoMandante);
        Assert.NotNull(result.Value.EscalacaoVisitante);
        Assert.NotNull(result.Value.TeamIdentityMandante);
        Assert.NotNull(result.Value.TeamIdentityVisitante);
    }

    [Fact]
    public void PrepararPartida_AmbosConfigurados_RequestComTodosCampos()
    {
        var mandante = CriarParticipanteConfigurado("cA", "Casa", "4-4-2");
        var visitante = CriarParticipanteConfigurado("cB", "Fora", "4-3-3");

        var service = CriarService();
        var result = service.PrepararPartida(mandante, visitante, 3, new RandomEngine(77777));

        Assert.True(result.IsSuccess);
        var req = result.Value;
        Assert.Equal(mandante.Id, req.MandanteId);
        Assert.Equal(visitante.Id, req.VisitanteId);
        Assert.Equal(mandante.Escalacao, req.EscalacaoMandante);
        Assert.Equal(visitante.Escalacao, req.EscalacaoVisitante);
        Assert.Equal(mandante.TeamIdentity, req.TeamIdentityMandante);
        Assert.Equal(visitante.TeamIdentity, req.TeamIdentityVisitante);
        Assert.Equal(3, req.PartidaIndex);
        Assert.NotEqual(0ul, req.MatchSeed);
    }
}
