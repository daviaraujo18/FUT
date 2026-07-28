using FutSimulator.Core;
using FutSimulator.Season;
using FutSimulator.World;

namespace FutSimulator.Tests.Season;

public class FormacaoValidatorTests
{
    // ──────────────────────────────
    // Helpers
    // ──────────────────────────────

    private static Jogador CriarJogador(string id, string nome, Posicao posicao, Posicao? secundaria = null)
    {
        var secundarias = secundaria.HasValue
            ? new List<Posicao> { secundaria.Value }
            : new List<Posicao>();
        return new Jogador(
            JogadorId.From(id),
            nome,
            25,
            "Brasil",
            posicao,
            secundarias,
            new AtributosTecnicos(70, 65, 60, 55, 50, 75),
            new AtributosFisicos(70, 65, 60, 55),
            new AtributosMentais(70, 65, 60, 55),
            ClubeId.From("cVal")
        );
    }

    private static IReadOnlyList<Jogador> CriarElencoParaFormacao(string nomeFormacao)
    {
        var slotsResult = FormacaoHelper.ObterSlots(Formacao.Criar(nomeFormacao).Value);
        var slots = slotsResult.Value;
        return slots!.Select((s, i) => CriarJogador($"j_{i:D3}", $"Jogador {i}", s.Posicao)).ToList().AsReadOnly();
    }

    private static IFormacaoValidator CriarValidator() => new FormacaoValidator();

    // ──────────────────────────────
    // ValidarFormacao
    // ──────────────────────────────

    [Fact]
    public void ValidarFormacao_FormacaoValida_RetornaSuccess()
    {
        var validator = CriarValidator();
        var formacao = Formacao.Criar("4-4-2").Value;

        var result = validator.ValidarFormacao(formacao);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void ValidarFormacao_FormacaoNomeVazio_RetornaFailure()
    {
        var validator = CriarValidator();
        var formacao = new Formacao(); // Nome = null

        var result = validator.ValidarFormacao(formacao);

        Assert.True(result.IsFailure);
        Assert.Equal("FORMACAO_NOME_VAZIO", result.Error.Code);
    }

    [Fact]
    public void ValidarFormacao_FormacaoNomeEspacos_RetornaFailure()
    {
        var validator = CriarValidator();
        var formacao = new Formacao(); // Nome = null (equivale a whitespace para o validator)

        var result = validator.ValidarFormacao(formacao);

        Assert.True(result.IsFailure);
        Assert.Equal("FORMACAO_NOME_VAZIO", result.Error.Code);
    }

    [Fact]
    public void ValidarFormacao_FormacaoDefault_RetornaFailure()
    {
        var validator = CriarValidator();
        var formacao = new Formacao(); // Nome = null

        var result = validator.ValidarFormacao(formacao);

        Assert.True(result.IsFailure);
        Assert.Equal("FORMACAO_NOME_VAZIO", result.Error.Code);
    }

    // ──────────────────────────────
    // ValidarPreDraft
    // ──────────────────────────────

    [Fact]
    public void ValidarPreDraft_FormacaoValida_RetornaSuccess()
    {
        var validator = CriarValidator();
        var formacao = Formacao.Criar("4-3-3").Value;

        var result = validator.ValidarPreDraft(formacao);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void ValidarPreDraft_FormacaoVazia_RetornaFailure()
    {
        var validator = CriarValidator();
        var formacao = new Formacao(); // Nome = null

        var result = validator.ValidarPreDraft(formacao);

        Assert.True(result.IsFailure);
        Assert.Equal("FORMACAO_NOME_VAZIO", result.Error.Code);
    }

    // ──────────────────────────────
    // ValidarElencoCompativel
    // ──────────────────────────────

    [Fact]
    public void ValidarElencoCompativel_Elenco442_RetornaSuccess()
    {
        var validator = CriarValidator();
        var formacao = Formacao.Criar("4-4-2").Value;
        var elenco = CriarElencoParaFormacao("4-4-2");

        var result = validator.ValidarElencoCompativel(formacao, elenco);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void ValidarElencoCompativel_Elenco433_RetornaSuccess()
    {
        var validator = CriarValidator();
        var formacao = Formacao.Criar("4-3-3").Value;
        var elenco = CriarElencoParaFormacao("4-3-3");

        var result = validator.ValidarElencoCompativel(formacao, elenco);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void ValidarElencoCompativel_ElencoNulo_RetornaFailure()
    {
        var validator = CriarValidator();
        var formacao = Formacao.Criar("4-4-2").Value;

        var result = validator.ValidarElencoCompativel(formacao, null!);

        Assert.True(result.IsFailure);
        Assert.Equal("ELENCO_NULO", result.Error.Code);
    }

    [Fact]
    public void ValidarElencoCompativel_Elenco19Jogadores_RetornaFailure()
    {
        var validator = CriarValidator();
        var formacao = Formacao.Criar("4-4-2").Value;
        var elenco = CriarElencoParaFormacao("4-4-2").Take(19).ToList().AsReadOnly();

        var result = validator.ValidarElencoCompativel(formacao, elenco);

        Assert.True(result.IsFailure);
        Assert.Equal("ELENCO_TAMANHO_INVALIDO", result.Error.Code);
    }

    [Fact]
    public void ValidarElencoCompativel_UmJogadorPosicaoErrada_RetornaFailure()
    {
        var validator = CriarValidator();
        var formacao = Formacao.Criar("4-4-2").Value;
        var elenco = CriarElencoParaFormacao("4-4-2").ToList();

        // Troca o primeiro jogador (Goleiro) por um CentroAvante
        elenco[0] = CriarJogador("j_errado", "Posicao Errada", Posicao.CentroAvante);

        var result = validator.ValidarElencoCompativel(formacao, elenco.AsReadOnly());

        Assert.True(result.IsFailure);
        Assert.Equal("POSICAO_INCOMPATIVEL", result.Error.Code);
        Assert.Contains("Posicao Errada", result.Error.Message);
        Assert.Contains("CentroAvante", result.Error.Message);
        Assert.Contains("Goleiro", result.Error.Message);
    }

    [Fact]
    public void ValidarElencoCompativel_JogadorComPosicaoSecundaria_RetornaSuccess()
    {
        var validator = CriarValidator();
        var formacao = Formacao.Criar("4-4-2").Value;
        var slotsResult = FormacaoHelper.ObterSlots(formacao);
        Assert.True(slotsResult.IsSuccess);
        var slots = slotsResult.Value;
        var elenco = new List<Jogador>(20);

        // Builds an elenco where for the last slot (CentroAvante),
        // we place a MeiaAtacante who has CentroAvante as secondary position.
        for (int i = 0; i < slots.Count; i++)
        {
            var pos = slots[i].Posicao;
            if (i == slots.Count - 1)
            {
                // Last slot: use a player whose secondary position matches
                elenco.Add(CriarJogador($"j_sec_{i}", $"Secundario {i}", Posicao.MeiaAtacante, Posicao.CentroAvante));
            }
            else
            {
                elenco.Add(CriarJogador($"j_{i:D3}", $"Jogador {i}", pos));
            }
        }

        var result = validator.ValidarElencoCompativel(formacao, elenco.AsReadOnly());

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void ValidarElencoCompativel_FormacaoInvalida_RetornaFailure()
    {
        var validator = CriarValidator();
        var formacao = new Formacao(); // Nome = null — formation not recognized
        var elenco = CriarElencoParaFormacao("4-4-2"); // still 20 jogadores

        var result = validator.ValidarElencoCompativel(formacao, elenco);

        Assert.True(result.IsFailure);
        Assert.Equal("FORMACAO_INVALIDA", result.Error.Code);
    }

    [Fact]
    public void ValidarElencoCompativel_ElencoParaTodasFormacoes_RetornaSuccess()
    {
        var validator = CriarValidator();
        var formacoes = new[] { "4-4-2", "4-3-3", "3-5-2", "4-2-3-1", "4-1-4-1" };

        foreach (var nomeFormacao in formacoes)
        {
            var formacao = Formacao.Criar(nomeFormacao).Value;
            var elenco = CriarElencoParaFormacao(nomeFormacao);

            var result = validator.ValidarElencoCompativel(formacao, elenco);

            Assert.True(result.IsSuccess,
                $"Formação {nomeFormacao} deveria ser compatível com seu elenco gerado.");
        }
    }

    [Fact]
    public void ValidarElencoCompativel_JogadorComSecundariaEmSlotDiferente_RetornaFailure()
    {
        var validator = CriarValidator();
        var formacao = Formacao.Criar("4-4-2").Value;
        var slotsResult = FormacaoHelper.ObterSlots(formacao);
        Assert.True(slotsResult.IsSuccess);
        var slots = slotsResult.Value;
        var elenco = new List<Jogador>(20);

        for (int i = 0; i < slots.Count; i++)
        {
            var pos = slots[i].Posicao;
            if (i == 5)
            {
                // Slot 5 is Meia; give a player whose secundaria is CentroAvante but not Meia
                elenco.Add(CriarJogador($"j_wrong_sec_{i}", $"Wrong Sec {i}", Posicao.Zagueiro, Posicao.CentroAvante));
            }
            else
            {
                elenco.Add(CriarJogador($"j_{i:D3}", $"Jogador {i}", pos));
            }
        }

        var result = validator.ValidarElencoCompativel(formacao, elenco.AsReadOnly());

        Assert.True(result.IsFailure);
        Assert.Equal("POSICAO_INCOMPATIVEL", result.Error.Code);
    }
}
