using FutSimulator.Core;
using FutSimulator.Season;
using FutSimulator.World;

namespace FutSimulator.Tests.Season;

public class PreMatchValidatorTests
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

    private static ClubeParticipante CriarParticipanteCompleto(string clubeId, string nome, string formacaoNome)
    {
        var clube = CriarClube(clubeId, nome);
        var formacao = Formacao.Criar(formacaoNome).Value;
        var p = new ClubeParticipante(clube, formacao);
        var elenco = CriarElenco(formacaoNome);
        p.PreencherElenco(elenco);
        var ids = elenco.Select(j => j.Id).ToArray();
        p.Escalacao = Escalacao.Criar(ids.Take(11).ToArray(), ids.Skip(11).Take(9).ToArray(), ids[0]).Value;
        p.TeamIdentity = TeamIdentity.Default;
        return p;
    }

    private static PreMatchValidator CriarValidator()
    {
        return new PreMatchValidator(new EscalacaoValidator());
    }

    [Fact]
    public void ValidarPrePartida_AmbosCompletos_RetornaSuccess()
    {
        var mandante = CriarParticipanteCompleto("cA", "Mandante", "4-4-2");
        var visitante = CriarParticipanteCompleto("cB", "Visitante", "4-3-3");

        var validator = CriarValidator();
        var result = validator.ValidarPrePartida(mandante, visitante);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void ValidarPrePartida_MandanteSemTeamIdentity_RetornaFailure()
    {
        var mandante = CriarParticipanteCompleto("cA", "Mandante", "4-4-2");
        mandante.TeamIdentity = null;
        var visitante = CriarParticipanteCompleto("cB", "Visitante", "4-3-3");

        var validator = CriarValidator();
        var result = validator.ValidarPrePartida(mandante, visitante);

        Assert.True(result.IsFailure, "Deveria falhar sem TeamIdentity do mandante.");
        Assert.Contains("mandante", result.Error.Message);
        Assert.Contains("TeamIdentity", result.Error.Message);
    }

    [Fact]
    public void ValidarPrePartida_VisitanteSemTeamIdentity_RetornaFailure()
    {
        var mandante = CriarParticipanteCompleto("cA", "Mandante", "4-4-2");
        var visitante = CriarParticipanteCompleto("cB", "Visitante", "4-3-3");
        visitante.TeamIdentity = null;

        var validator = CriarValidator();
        var result = validator.ValidarPrePartida(mandante, visitante);

        Assert.True(result.IsFailure);
        Assert.Contains("visitante", result.Error.Message);
        Assert.Contains("TeamIdentity", result.Error.Message);
    }

    [Fact]
    public void ValidarPrePartida_AmbosSemTeamIdentity_RetornaFailureComAmbosErros()
    {
        var mandante = CriarParticipanteCompleto("cA", "Mandante", "4-4-2");
        mandante.TeamIdentity = null;
        var visitante = CriarParticipanteCompleto("cB", "Visitante", "4-3-3");
        visitante.TeamIdentity = null;

        var validator = CriarValidator();
        var result = validator.ValidarPrePartida(mandante, visitante);

        Assert.True(result.IsFailure);
        Assert.Contains("mandante", result.Error.Message);
        Assert.Contains("visitante", result.Error.Message);
        Assert.Contains("TeamIdentity", result.Error.Message);
    }

    [Fact]
    public void ValidarPrePartida_MandanteSemEscalacao_RetornaFailure()
    {
        var mandante = CriarParticipanteCompleto("cA", "Mandante", "4-4-2");
        mandante.Escalacao = null;
        var visitante = CriarParticipanteCompleto("cB", "Visitante", "4-3-3");

        var validator = CriarValidator();
        var result = validator.ValidarPrePartida(mandante, visitante);

        Assert.True(result.IsFailure);
        Assert.Contains("mandante", result.Error.Message);
        Assert.Contains("escalação", result.Error.Message);
    }

    [Fact]
    public void ValidarPrePartida_VisitanteSemEscalacao_RetornaFailure()
    {
        var mandante = CriarParticipanteCompleto("cA", "Mandante", "4-4-2");
        var visitante = CriarParticipanteCompleto("cB", "Visitante", "4-3-3");
        visitante.Escalacao = null;

        var validator = CriarValidator();
        var result = validator.ValidarPrePartida(mandante, visitante);

        Assert.True(result.IsFailure);
        Assert.Contains("visitante", result.Error.Message);
        Assert.Contains("escalação", result.Error.Message);
    }

    [Fact]
    public void ValidarPrePartida_EscalacaoComPosicaoIncompativel_RetornaFailure()
    {
        var visitante = CriarParticipanteCompleto("cB", "Visitante", "4-3-3");

        // Cria mandante com jogador fora de posicao no slot 0 (goleiro -> centroavante)
        var clube = CriarClube("cA", "Mandante");
        var formacao = Formacao.Criar("4-4-2").Value;
        var mandante = new ClubeParticipante(clube, formacao);
        var slots = FormacaoHelper.ObterSlots(formacao).Value;
        var elenco = slots.Select((s, i) => CriarJogador($"j{i:D2}", s.Posicao)).ToList();
        elenco[0] = CriarJogador("fora_pos", Posicao.CentroAvante);
        mandante.PreencherElenco(elenco);
        var ids = elenco.Select(j => j.Id).ToArray();
        mandante.Escalacao = Escalacao.Criar(
            ids.Take(11).ToArray(),
            ids.Skip(11).Take(9).ToArray(),
            ids[0]).Value;
        mandante.TeamIdentity = TeamIdentity.Default;

        var validator = CriarValidator();
        var result = validator.ValidarPrePartida(mandante, visitante);

        Assert.True(result.IsFailure);
        Assert.Contains("mandante", result.Error.Message);
    }

    [Fact]
    public void ValidarPrePartida_MesmoClubeEmAmbos_RetornaSuccess()
    {
        var mandante = CriarParticipanteCompleto("cA", "Mesmo", "4-4-2");
        var visitante = CriarParticipanteCompleto("cB", "Mesmo", "4-4-2");

        var validator = CriarValidator();
        var result = validator.ValidarPrePartida(mandante, visitante);

        Assert.True(result.IsSuccess);
    }
}
