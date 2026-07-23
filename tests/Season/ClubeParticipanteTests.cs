using FutSimulator.Core;
using FutSimulator.Season;
using FutSimulator.World;

namespace FutSimulator.Tests.Season;

public class ClubeParticipanteTests
{
    private static Clube CriarClube(string nome = "Teste FC")
    {
        var clubeId = ClubeId.From(nome);
        var estadioId = EstadioId.From("Teste Estádio");
        return new Clube(
            clubeId,
            nome,
            "Brasil",
            "TFC",
            "#FFF",
            estadioId,
            new List<string> { "Série A" }
        );
    }

    private static Jogador CriarJogador(string nome, Posicao posicao)
    {
        var jogadorId = JogadorId.From(nome);
        return new Jogador(
            jogadorId,
            nome,
            25,
            "Brasileira",
            posicao,
            new List<Posicao>(),
            new AtributosTecnicos(70, 65, 60, 55, 50, 75),
            new AtributosFisicos(70, 65, 60, 55),
            new AtributosMentais(70, 65, 60, 55),
            ClubeId.From("Origem")
        );
    }

    [Fact]
    public void CriarClubeParticipante_ReferenciaClubeCorreto()
    {
        var clube = CriarClube("Flamengo");
        var formacao = new Formacao("4-4-2");
        var participante = new ClubeParticipante(clube, formacao);

        Assert.Same(clube, participante.Clube);
        Assert.Equal(clube.Id, participante.Clube.Id);
        Assert.Equal("Flamengo", participante.Clube.Nome);
    }

    [Fact]
    public void CriarClubeParticipante_ElencoInicialmenteVazio()
    {
        var clube = CriarClube();
        var formacao = new Formacao("4-3-3");
        var participante = new ClubeParticipante(clube, formacao);

        Assert.NotNull(participante.Elenco);
        Assert.Empty(participante.Elenco);
    }

    [Fact]
    public void PreencherElenco_AdicionaJogadoresCorretamente()
    {
        var clube = CriarClube();
        var formacao = new Formacao("4-3-3");
        var participante = new ClubeParticipante(clube, formacao);

        var jogadores = new List<Jogador>
        {
            CriarJogador("Jogador 1", Posicao.Goleiro),
            CriarJogador("Jogador 2", Posicao.Zagueiro),
        };

        var result = participante.PreencherElenco(jogadores);

        Assert.True(result.IsSuccess);
        Assert.Equal(2, participante.Elenco.Count);
        Assert.Contains(participante.Elenco, j => j.Nome == "Jogador 1");
        Assert.Contains(participante.Elenco, j => j.Nome == "Jogador 2");
    }

    [Fact]
    public void PreencherElenco_QuandoJaPreenchido_RetornaFailure()
    {
        var clube = CriarClube();
        var formacao = new Formacao("4-3-3");
        var participante = new ClubeParticipante(clube, formacao);

        var jogadores1 = new List<Jogador>
        {
            CriarJogador("Jogador 1", Posicao.Goleiro),
        };

        var jogadores2 = new List<Jogador>
        {
            CriarJogador("Jogador 2", Posicao.Zagueiro),
        };

        participante.PreencherElenco(jogadores1);
        var result = participante.PreencherElenco(jogadores2);

        Assert.True(result.IsFailure);
        Assert.Equal("ELENCO_ALREADY_FILLED", result.Error.Code);
        Assert.Single(participante.Elenco); // mantém os originais
    }

    [Fact]
    public void CriarClubeParticipante_ArmazenaFormacaoCorretamente()
    {
        var clube = CriarClube();
        var formacao = new Formacao("3-5-2");
        var participante = new ClubeParticipante(clube, formacao);

        Assert.Equal("3-5-2", participante.Formacao.Nome);
    }

    [Fact]
    public void CriarClubeParticipante_TeamIdentityInicialmenteNull()
    {
        var clube = CriarClube();
        var formacao = new Formacao("4-4-2");
        var participante = new ClubeParticipante(clube, formacao);

        Assert.Null(participante.TeamIdentity);
    }

    [Fact]
    public void CriarClubeParticipante_EscalacaoInicialmenteNull()
    {
        var clube = CriarClube();
        var formacao = new Formacao("4-4-2");
        var participante = new ClubeParticipante(clube, formacao);

        Assert.Null(participante.Escalacao);
    }

    [Fact]
    public void ClubeParticipanteId_DoisParticipantesDiferentes_SaoDiferentes()
    {
        var clube1 = CriarClube("Clube A");
        var clube2 = CriarClube("Clube B");
        var formacao = new Formacao("4-4-2");

        var p1 = new ClubeParticipante(clube1, formacao);
        var p2 = new ClubeParticipante(clube2, formacao);

        Assert.NotEqual(p1.Id, p2.Id);
    }

    [Fact]
    public void ClubeParticipanteId_PropriedadeValue_RetornaGuid()
    {
        var clube = CriarClube();
        var formacao = new Formacao("4-4-2");
        var participante = new ClubeParticipante(clube, formacao);

        Assert.NotEqual(default, participante.Id.Value);
    }

    [Fact]
    public void PreencherElenco_RetornaProprioParticipante_EmCasoDeSucesso()
    {
        var clube = CriarClube();
        var formacao = new Formacao("4-3-3");
        var participante = new ClubeParticipante(clube, formacao);

        var jogadores = new List<Jogador>
        {
            CriarJogador("Jogador 1", Posicao.Goleiro),
        };

        var result = participante.PreencherElenco(jogadores);

        Assert.True(result.IsSuccess);
        Assert.Same(participante, result.Value);
    }
}
