using FutSimulator.Core;
using FutSimulator.Season;
using FutSimulator.World;

namespace FutSimulator.Tests.Season;

public class IAEscalacaoGeneratorTests
{
    private static Jogador CriarJogador(string id, Posicao posicao,
        int passe = 50, int finalizacao = 50, int cruzamento = 50, int lideranca = 50)
    {
        return new Jogador(
            JogadorId.From(id), $"Jog {id}", 25, "Brasil", posicao,
            new List<Posicao>(),
            new AtributosTecnicos(finalizacao, passe, 50, 50, cruzamento, 50),
            new AtributosFisicos(50, 50, 50, 50),
            new AtributosMentais(50, lideranca, 50, 50),
            ClubeId.From("cIA"));
    }

    private static List<Jogador> CriarElencoParaFormacao(string formacaoNome)
    {
        var slots = FormacaoHelper.ObterSlots(formacaoNome).Value;
        return slots.Select((s, i) => CriarJogador($"j{i:D2}", s.Posicao)).ToList();
    }

    [Fact]
    public void GerarEscalacao_ElencoCompativel_RetornaSuccess()
    {
        var elenco = CriarElencoParaFormacao("4-4-2");
        var formacao = new Formacao("4-4-2");

        var generator = new IAEscalacaoGenerator();
        var result = generator.GerarEscalacao(elenco, formacao);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void GerarEscalacao_Resultado_Tem11Titulares()
    {
        var elenco = CriarElencoParaFormacao("4-4-2");
        var formacao = new Formacao("4-4-2");

        var generator = new IAEscalacaoGenerator();
        var result = generator.GerarEscalacao(elenco, formacao);

        Assert.True(result.IsSuccess);
        Assert.Equal(11, result.Value.Titulares.Length);
        Assert.Equal(9, result.Value.Reservas.Length);
    }

    [Fact]
    public void GerarEscalacao_Capitao_EhOTitularComMaiorLideranca()
    {
        var elenco = CriarElencoParaFormacao("4-4-2");
        // Make Jogador 0 (Goleiro) have high leadership
        var lider = CriarJogador("lider", Posicao.Goleiro, lideranca: 99);
        elenco[0] = lider;

        var formacao = new Formacao("4-4-2");
        var generator = new IAEscalacaoGenerator();
        var result = generator.GerarEscalacao(elenco, formacao);

        Assert.True(result.IsSuccess);
        Assert.Equal(lider.Id, result.Value.Capitao);
    }

    [Fact]
    public void GerarEscalacao_CobradorPenalti_EhOMelhorFinalizador()
    {
        var elenco = CriarElencoParaFormacao("4-4-2");
        var artilheiro = CriarJogador("artilheiro", Posicao.CentroAvante, finalizacao: 99);
        // Put the CA in the right slot
        var caSlot = elenco.FindIndex(j => j.PosicaoPrincipal == Posicao.CentroAvante);
        elenco[caSlot] = artilheiro;

        var formacao = new Formacao("4-4-2");
        var generator = new IAEscalacaoGenerator();
        var result = generator.GerarEscalacao(elenco, formacao);

        Assert.True(result.IsSuccess);
        Assert.Equal(artilheiro.Id, result.Value.CobradorPenalti);
    }

    [Fact]
    public void GerarEscalacao_ValidaPeloEscalacaoValidator()
    {
        var elenco = CriarElencoParaFormacao("4-3-3");
        var formacao = new Formacao("4-3-3");

        var generator = new IAEscalacaoGenerator();
        var result = generator.GerarEscalacao(elenco, formacao);

        Assert.True(result.IsSuccess);

        var validator = new EscalacaoValidator();
        var validacao = validator.ValidarEscalacao(result.Value, formacao, elenco);

        Assert.True(validacao.IsSuccess,
            $"Escalação gerada pela IA deveria passar na validação. Erro: {validacao.Error.Message}");
    }

    [Fact]
    public void GerarEscalacao_ElencoNulo_RetornaFailure()
    {
        var formacao = new Formacao("4-4-2");
        var generator = new IAEscalacaoGenerator();

        var result = generator.GerarEscalacao(null!, formacao);

        Assert.True(result.IsFailure);
        Assert.Equal("ELENCO_INVALIDO", result.Error.Code);
    }

    [Fact]
    public void GerarEscalacao_Elenco19Jogadores_RetornaFailure()
    {
        var elenco = CriarElencoParaFormacao("4-4-2").Take(19).ToList();
        var formacao = new Formacao("4-4-2");
        var generator = new IAEscalacaoGenerator();

        var result = generator.GerarEscalacao(elenco, formacao);

        Assert.True(result.IsFailure);
        Assert.Equal("ELENCO_INVALIDO", result.Error.Code);
    }
}
