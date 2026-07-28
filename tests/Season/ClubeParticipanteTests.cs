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

    private static List<Jogador> Criar20Jogadores()
    {
        var jogadores = new List<Jogador>(20);
        for (int i = 0; i < 20; i++)
            jogadores.Add(CriarJogador($"Jogador {i}", Posicao.Goleiro));
        return jogadores;
    }

    [Fact]
    public void CriarClubeParticipante_ReferenciaClubeCorreto()
    {
        var clube = CriarClube("Flamengo");
        var formacao = Formacao.Criar("4-4-2").Value;
        var participante = new ClubeParticipante(clube, formacao);

        Assert.Same(clube, participante.Clube);
        Assert.Equal(clube.Id, participante.Clube.Id);
        Assert.Equal("Flamengo", participante.Clube.Nome);
    }

    [Fact]
    public void CriarClubeParticipante_ElencoInicialmenteVazio()
    {
        var clube = CriarClube();
        var formacao = Formacao.Criar("4-3-3").Value;
        var participante = new ClubeParticipante(clube, formacao);

        Assert.NotNull(participante.Elenco);
        Assert.Empty(participante.Elenco);
    }

    [Fact]
    public void PreencherElenco_AdicionaJogadoresCorretamente()
    {
        var clube = CriarClube();
        var formacao = Formacao.Criar("4-3-3").Value;
        var participante = new ClubeParticipante(clube, formacao);

        var jogadores = Criar20Jogadores();

        var result = participante.PreencherElenco(jogadores);

        Assert.True(result.IsSuccess);
        Assert.Equal(20, participante.Elenco.Count);
        Assert.Contains(participante.Elenco, j => j.Nome == "Jogador 0");
        Assert.Contains(participante.Elenco, j => j.Nome == "Jogador 1");
    }

    [Fact]
    public void PreencherElenco_QuandoJaPreenchido_RetornaFailure()
    {
        var clube = CriarClube();
        var formacao = Formacao.Criar("4-3-3").Value;
        var participante = new ClubeParticipante(clube, formacao);

        var jogadores1 = Criar20Jogadores();

        var jogadores2 = Criar20Jogadores();

        participante.PreencherElenco(jogadores1);
        var result = participante.PreencherElenco(jogadores2);

        Assert.True(result.IsFailure);
        Assert.Equal("ELENCO_ALREADY_FILLED", result.Error.Code);
        Assert.Equal(20, participante.Elenco.Count); // mantém os originais
    }

    [Fact]
    public void CriarClubeParticipante_ArmazenaFormacaoCorretamente()
    {
        var clube = CriarClube();
        var formacao = Formacao.Criar("3-5-2").Value;
        var participante = new ClubeParticipante(clube, formacao);

        Assert.Equal("3-5-2", participante.Formacao.Nome);
    }

    [Fact]
    public void CriarClubeParticipante_TeamIdentityInicialmenteNull()
    {
        var clube = CriarClube();
        var formacao = Formacao.Criar("4-4-2").Value;
        var participante = new ClubeParticipante(clube, formacao);

        Assert.Null(participante.TeamIdentity);
    }

    [Fact]
    public void CriarClubeParticipante_EscalacaoInicialmenteNull()
    {
        var clube = CriarClube();
        var formacao = Formacao.Criar("4-4-2").Value;
        var participante = new ClubeParticipante(clube, formacao);

        Assert.Null(participante.Escalacao);
    }

    [Fact]
    public void ClubeParticipanteId_DoisParticipantesDiferentes_SaoDiferentes()
    {
        var clube1 = CriarClube("Clube A");
        var clube2 = CriarClube("Clube B");
        var formacao = Formacao.Criar("4-4-2").Value;

        var p1 = new ClubeParticipante(clube1, formacao);
        var p2 = new ClubeParticipante(clube2, formacao);

        Assert.NotEqual(p1.Id, p2.Id);
    }

    [Fact]
    public void ClubeParticipanteId_PropriedadeValue_RetornaGuid()
    {
        var clube = CriarClube();
        var formacao = Formacao.Criar("4-4-2").Value;
        var participante = new ClubeParticipante(clube, formacao);

        Assert.NotEqual(default, participante.Id.Value);
    }

    [Fact]
    public void PreencherElenco_RetornaProprioParticipante_EmCasoDeSucesso()
    {
        var clube = CriarClube();
        var formacao = Formacao.Criar("4-3-3").Value;
        var participante = new ClubeParticipante(clube, formacao);

        var jogadores = Criar20Jogadores();

        var result = participante.PreencherElenco(jogadores);

        Assert.True(result.IsSuccess);
        Assert.Same(participante, result.Value);
    }

    [Fact]
    public void PreencherElenco_ComMenosDe20Jogadores_RetornaFailure()
    {
        var clube = CriarClube();
        var formacao = Formacao.Criar("4-4-2").Value;
        var participante = new ClubeParticipante(clube, formacao);

        var jogadores = new List<Jogador>
            { CriarJogador("Unico", Posicao.Goleiro) };

        var result = participante.PreencherElenco(jogadores);

        Assert.True(result.IsFailure);
        Assert.Equal("INVALID_ELENCO_SIZE", result.Error.Code);
    }

    [Fact]
    public void PreencherElenco_ComJogadoresDuplicados_RetornaFailure()
    {
        var clube = CriarClube();
        var formacao = Formacao.Criar("4-4-2").Value;
        var participante = new ClubeParticipante(clube, formacao);

        var jogador = CriarJogador("Duplicado", Posicao.Goleiro);
        var jogadores = new List<Jogador>(20);
        for (int i = 0; i < 20; i++)
            jogadores.Add(jogador);

        var result = participante.PreencherElenco(jogadores);

        Assert.True(result.IsFailure);
        Assert.Equal("ELENCO_DUPLICATE_JOGADOR", result.Error.Code);
    }

    [Fact]
    public void AlterarEscalacao_EntrePartidas_Possivel()
    {
        var clube = CriarClube();
        var formacao = Formacao.Criar("4-4-2").Value;
        var participante = new ClubeParticipante(clube, formacao);

        var slots = FormacaoHelper.ObterSlots("4-4-2").Value;
        var elenco = slots.Select((s, i) => new Jogador(
            JogadorId.From($"j{i:D2}"), $"Jog {i}", 25, "Brasil", s.Posicao,
            new List<Posicao>(),
            new AtributosTecnicos(50, 50, 50, 50, 50, 50),
            new AtributosFisicos(50, 50, 50, 50),
            new AtributosMentais(50, 50, 50, 50),
            ClubeId.From("cTest"))).ToList();
        participante.PreencherElenco(elenco);

        var ids = elenco.Select(j => j.Id).ToArray();
        var escalacao1 = Escalacao.Criar(
            ids.Take(11).ToArray(), ids.Skip(11).Take(9).ToArray(), ids[0]).Value;
        participante.Escalacao = escalacao1;

        Assert.NotNull(participante.Escalacao);
        Assert.Equal(ids[0], participante.Escalacao.Value.Capitao);

        var escalacao2 = Escalacao.Criar(
            ids.Take(11).ToArray(), ids.Skip(11).Take(9).ToArray(), ids[1]).Value;
        participante.Escalacao = escalacao2;

        Assert.Equal(ids[1], participante.Escalacao.Value.Capitao);
    }

    [Fact]
    public void AlterarTeamIdentity_EntrePartidas_Possivel()
    {
        var clube = CriarClube();
        var formacao = Formacao.Criar("4-4-2").Value;
        var participante = new ClubeParticipante(clube, formacao);

        Assert.Null(participante.TeamIdentity);

        participante.TeamIdentity = TeamIdentity.Criar(VisaoTatica.Ofensiva, pressao: 80);
        Assert.Equal(VisaoTatica.Ofensiva, participante.TeamIdentity.Value.VisaoTatica);

        participante.TeamIdentity = TeamIdentity.Criar(VisaoTatica.Defensiva, pressao: 30);
        Assert.Equal(VisaoTatica.Defensiva, participante.TeamIdentity.Value.VisaoTatica);
    }
}
