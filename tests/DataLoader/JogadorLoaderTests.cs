using FutSimulator.DataLoader;

namespace FutSimulator.Tests.DataLoader;

public class JogadorLoaderTests
{
    private readonly string _fixturesDir = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "Fixtures");

    [Fact]
    public void Load_JsonValido_RetornaJogadores()
    {
        var path = Path.Combine(_fixturesDir, "jogadores.json");
        var result = JogadorLoader.Load(path);

        Assert.True(result.IsSuccess);
        Assert.True(result.Value.Count >= 400); // Bug 6: alinhado com WorldLoader (min 400 = 20 clubes x 20 jogadores)
    }

    [Fact]
    public void Load_AtributoForaDoIntervalo_RetornaErro()
    {
        var dir = Path.GetTempPath();
        var path = Path.Combine(dir, "jogadores_invalid_attr.json");
        File.WriteAllText(path, """[{"id":"j1","nome":"Teste","posicaoPrincipal":"CentroAvante","tecnicos":{"passe":999,"finalizacao":50,"drible":50,"cruzamento":50,"chuteDeLonge":50,"cabeceio":50},"fisicos":{"velocidade":50,"forca":50,"resistencia":50,"agilidade":50},"mentais":{"decisao":50,"posicionamento":50,"lideranca":50,"agressividade":50}}]""");

        var result = JogadorLoader.Load(path);

        Assert.True(result.IsFailure);
        Assert.Contains("deve estar entre 1 e 99", result.Error.Message);

        File.Delete(path);
    }

    [Fact]
    public void Load_PosicaoInvalida_RetornaErro()
    {
        var dir = Path.GetTempPath();
        var path = Path.Combine(dir, "jogadores_invalid_pos.json");
        File.WriteAllText(path, """[{"id":"j1","nome":"Teste","posicaoPrincipal":"Invalida","tecnicos":{"passe":50,"finalizacao":50,"drible":50,"cruzamento":50,"chuteDeLonge":50,"cabeceio":50},"fisicos":{"velocidade":50,"forca":50,"resistencia":50,"agilidade":50},"mentais":{"decisao":50,"posicionamento":50,"lideranca":50,"agressividade":50}}]""");

        var result = JogadorLoader.Load(path);

        Assert.True(result.IsFailure);
        Assert.Contains("invalida", result.Error.Message);

        File.Delete(path);
    }

    [Fact]
    public void Load_NomeAusente_RetornaErro()
    {
        var dir = Path.GetTempPath();
        var path = Path.Combine(dir, "jogadores_no_name.json");
        File.WriteAllText(path, """[{"id":"j1","posicaoPrincipal":"Goleiro","tecnicos":{"passe":50,"finalizacao":50,"drible":50,"cruzamento":50,"chuteDeLonge":50,"cabeceio":50},"fisicos":{"velocidade":50,"forca":50,"resistencia":50,"agilidade":50},"mentais":{"decisao":50,"posicionamento":50,"lideranca":50,"agressividade":50}}]""");

        var result = JogadorLoader.Load(path);

        Assert.True(result.IsFailure);
        Assert.Contains("campo 'nome' e obrigatorio", result.Error.Message);

        File.Delete(path);
    }

    [Fact]
    public void Load_NomeNumero_RetornaErro()
    {
        var dir = Path.GetTempPath();
        var path = Path.Combine(dir, "jogadores_nome_num.json");
        File.WriteAllText(path, """[{"id":"j1","nome":789,"idade":25,"nacionalidade":"Brasil","clubeOrigem":"c1","posicaoPrincipal":"CentroAvante","tecnicos":{"passe":50,"finalizacao":50,"drible":50,"cruzamento":50,"chuteDeLonge":50,"cabeceio":50},"fisicos":{"velocidade":50,"forca":50,"resistencia":50,"agilidade":50},"mentais":{"decisao":50,"posicionamento":50,"lideranca":50,"agressividade":50}}]""");

        var result = JogadorLoader.Load(path);

        Assert.True(result.IsFailure);
        Assert.Contains("nome", result.Error.Message);

        File.Delete(path);
    }

    [Fact]
    public void Load_IdDuplicado_RetornaErro()
    {
        var dir = Path.GetTempPath();
        var path = Path.Combine(dir, "jogadores_dup_id.json");
        File.WriteAllText(path, """[{"id":"j1","nome":"Jogador A","idade":25,"nacionalidade":"Brasil","clubeOrigem":"c1","posicaoPrincipal":"Goleiro","tecnicos":{"passe":50,"finalizacao":50,"drible":50,"cruzamento":50,"chuteDeLonge":50,"cabeceio":50},"fisicos":{"velocidade":50,"forca":50,"resistencia":50,"agilidade":50},"mentais":{"decisao":50,"posicionamento":50,"lideranca":50,"agressividade":50}},{"id":"j1","nome":"Jogador B","idade":30,"nacionalidade":"Brasil","clubeOrigem":"c1","posicaoPrincipal":"CentroAvante","tecnicos":{"passe":50,"finalizacao":50,"drible":50,"cruzamento":50,"chuteDeLonge":50,"cabeceio":50},"fisicos":{"velocidade":50,"forca":50,"resistencia":50,"agilidade":50},"mentais":{"decisao":50,"posicionamento":50,"lideranca":50,"agressividade":50}}]""");

        var result = JogadorLoader.Load(path);

        Assert.True(result.IsFailure);
        Assert.Contains("duplicado", result.Error.Message);

        File.Delete(path);
    }

    // ═══════════════════════════════════════════════════════════════
    // Bug 2: GetInt32() sem catch causa crash em JSON malformado
    // ═══════════════════════════════════════════════════════════════

    [Fact]
    public void Load_AtributoComString_RetornaErro()
    {
        var dir = Path.GetTempPath();
        var path = Path.Combine(dir, "jogadores_str_attr.json");
        File.WriteAllText(path, """[{"id":"j1","nome":"Teste","posicaoPrincipal":"CentroAvante","tecnicos":{"passe":"oitenta","finalizacao":50,"drible":50,"cruzamento":50,"chuteDeLonge":50,"cabeceio":50},"fisicos":{"velocidade":50,"forca":50,"resistencia":50,"agilidade":50},"mentais":{"decisao":50,"posicionamento":50,"lideranca":50,"agressividade":50}}]""");

        var result = JogadorLoader.Load(path);

        Assert.True(result.IsFailure);
        Assert.Contains("deve ser um numero", result.Error.Message);

        File.Delete(path);
    }

    // ═══════════════════════════════════════════════════════════════
    // Bug 3: Idade com JSON null causa crash
    // ═══════════════════════════════════════════════════════════════

    [Fact]
    public void Load_IdadeNull_RetornaErro()
    {
        var dir = Path.GetTempPath();
        var path = Path.Combine(dir, "jogadores_idade_null.json");
        File.WriteAllText(path, """[{"id":"j1","nome":"Teste","idade":null,"posicaoPrincipal":"CentroAvante","tecnicos":{"passe":50,"finalizacao":50,"drible":50,"cruzamento":50,"chuteDeLonge":50,"cabeceio":50},"fisicos":{"velocidade":50,"forca":50,"resistencia":50,"agilidade":50},"mentais":{"decisao":50,"posicionamento":50,"lideranca":50,"agressividade":50}}]""");

        var result = JogadorLoader.Load(path);

        Assert.True(result.IsFailure);
        Assert.Contains("idade", result.Error.Message);

        File.Delete(path);
    }

    // ═══════════════════════════════════════════════════════════════
    // Bug 4: Atributos ausentes silenciosamente default para 50 (violacao RN-23)
    // ═══════════════════════════════════════════════════════════════

    [Fact]
    public void Load_TecnicosIncompleto_RetornaErro()
    {
        var dir = Path.GetTempPath();
        var path = Path.Combine(dir, "jogadores_tec_incomplete.json");
        // "passe" ausente dentro de "tecnicos"
        File.WriteAllText(path, """[{"id":"j1","nome":"Teste","posicaoPrincipal":"CentroAvante","tecnicos":{"finalizacao":50,"drible":50,"cruzamento":50,"chuteDeLonge":50,"cabeceio":50},"fisicos":{"velocidade":50,"forca":50,"resistencia":50,"agilidade":50},"mentais":{"decisao":50,"posicionamento":50,"lideranca":50,"agressividade":50}}]""");

        var result = JogadorLoader.Load(path);

        Assert.True(result.IsFailure);
        Assert.Contains("tecnicos.passe", result.Error.Message);

        File.Delete(path);
    }

    [Fact]
    public void Load_FisicosIncompleto_RetornaErro()
    {
        var dir = Path.GetTempPath();
        var path = Path.Combine(dir, "jogadores_fis_incomplete.json");
        // "velocidade" ausente dentro de "fisicos"
        File.WriteAllText(path, """[{"id":"j1","nome":"Teste","posicaoPrincipal":"CentroAvante","tecnicos":{"passe":50,"finalizacao":50,"drible":50,"cruzamento":50,"chuteDeLonge":50,"cabeceio":50},"fisicos":{"forca":50,"resistencia":50,"agilidade":50},"mentais":{"decisao":50,"posicionamento":50,"lideranca":50,"agressividade":50}}]""");

        var result = JogadorLoader.Load(path);

        Assert.True(result.IsFailure);
        Assert.Contains("fisicos.velocidade", result.Error.Message);

        File.Delete(path);
    }

    [Fact]
    public void Load_MentaisIncompleto_RetornaErro()
    {
        var dir = Path.GetTempPath();
        var path = Path.Combine(dir, "jogadores_men_incomplete.json");
        // "decisao" ausente dentro de "mentais"
        File.WriteAllText(path, """[{"id":"j1","nome":"Teste","posicaoPrincipal":"CentroAvante","tecnicos":{"passe":50,"finalizacao":50,"drible":50,"cruzamento":50,"chuteDeLonge":50,"cabeceio":50},"fisicos":{"velocidade":50,"forca":50,"resistencia":50,"agilidade":50},"mentais":{"posicionamento":50,"lideranca":50,"agressividade":50}}]""");

        var result = JogadorLoader.Load(path);

        Assert.True(result.IsFailure);
        Assert.Contains("mentais.decisao", result.Error.Message);

        File.Delete(path);
    }

    // ═══════════════════════════════════════════════════════════════
    // Bug 28: Loader sem teste de JSON malformado
    // ═══════════════════════════════════════════════════════════════

    [Fact]
    public void Load_JsonMalformado_RetornaErro()
    {
        var dir = Path.GetTempPath();
        var path = Path.Combine(dir, "jogadores_malformed.json");
        File.WriteAllText(path, """{"quebrado""");

        var result = JogadorLoader.Load(path);

        Assert.True(result.IsFailure);
        Assert.Contains("Erro ao ler arquivo", result.Error.Message);

        File.Delete(path);
    }

    // ═══════════════════════════════════════════════════════════════
    // Bug 5: Validacao de Overall e case-sensitive
    // ═══════════════════════════════════════════════════════════════

    [Fact]
    public void Load_OverallMaiusculo_RetornaErro()
    {
        var dir = Path.GetTempPath();
        var path = Path.Combine(dir, "jogadores_overall_upper.json");
        File.WriteAllText(path, """[{"id":"j1","nome":"Teste","posicaoPrincipal":"CentroAvante","Overall":99,"tecnicos":{"passe":50,"finalizacao":50,"drible":50,"cruzamento":50,"chuteDeLonge":50,"cabeceio":50},"fisicos":{"velocidade":50,"forca":50,"resistencia":50,"agilidade":50},"mentais":{"decisao":50,"posicionamento":50,"lideranca":50,"agressividade":50}}]""");

        var result = JogadorLoader.Load(path);

        Assert.True(result.IsFailure);
        Assert.Contains("overall", result.Error.Message);

        File.Delete(path);
    }

    [Fact]
    public void Load_OverallMisturado_RetornaErro()
    {
        var dir = Path.GetTempPath();
        var path = Path.Combine(dir, "jogadores_overall_mixed.json");
        File.WriteAllText(path, """[{"id":"j1","nome":"Teste","posicaoPrincipal":"CentroAvante","OVERALL":85,"tecnicos":{"passe":50,"finalizacao":50,"drible":50,"cruzamento":50,"chuteDeLonge":50,"cabeceio":50},"fisicos":{"velocidade":50,"forca":50,"resistencia":50,"agilidade":50},"mentais":{"decisao":50,"posicionamento":50,"lideranca":50,"agressividade":50}}]""");

        var result = JogadorLoader.Load(path);

        Assert.True(result.IsFailure);
        Assert.Contains("overall", result.Error.Message);

        File.Delete(path);
    }

    // ═══════════════════════════════════════════════════════════════
    // Bug 10: Idade sem validacao de range
    // ═══════════════════════════════════════════════════════════════

    [Fact]
    public void Load_IdadeNegativa_RetornaErro()
    {
        var dir = Path.GetTempPath();
        var path = Path.Combine(dir, "jogadores_idade_neg.json");
        File.WriteAllText(path, """[{"id":"j1","nome":"Teste","idade":-5,"posicaoPrincipal":"CentroAvante","tecnicos":{"passe":50,"finalizacao":50,"drible":50,"cruzamento":50,"chuteDeLonge":50,"cabeceio":50},"fisicos":{"velocidade":50,"forca":50,"resistencia":50,"agilidade":50},"mentais":{"decisao":50,"posicionamento":50,"lideranca":50,"agressividade":50}}]""");

        var result = JogadorLoader.Load(path);

        Assert.True(result.IsFailure);
        Assert.Contains("idade", result.Error.Message);

        File.Delete(path);
    }

    [Fact]
    public void Load_IdadeAcimaMaximo_RetornaErro()
    {
        var dir = Path.GetTempPath();
        var path = Path.Combine(dir, "jogadores_idade_max.json");
        File.WriteAllText(path, """[{"id":"j1","nome":"Teste","idade":999,"posicaoPrincipal":"CentroAvante","tecnicos":{"passe":50,"finalizacao":50,"drible":50,"cruzamento":50,"chuteDeLonge":50,"cabeceio":50},"fisicos":{"velocidade":50,"forca":50,"resistencia":50,"agilidade":50},"mentais":{"decisao":50,"posicionamento":50,"lideranca":50,"agressividade":50}}]""");

        var result = JogadorLoader.Load(path);

        Assert.True(result.IsFailure);
        Assert.Contains("idade", result.Error.Message);

        File.Delete(path);
    }

    // ═══════════════════════════════════════════════════════════════
    // Bug 12: Edge cases — secoes completamente ausentes
    // ═══════════════════════════════════════════════════════════════

    [Fact]
    public void Load_TecnicosAusente_RetornaErro()
    {
        var dir = Path.GetTempPath();
        var path = Path.Combine(dir, "jogadores_no_tec.json");
        File.WriteAllText(path, """[{"id":"j1","nome":"Teste","posicaoPrincipal":"CentroAvante","fisicos":{"velocidade":50,"forca":50,"resistencia":50,"agilidade":50},"mentais":{"decisao":50,"posicionamento":50,"lideranca":50,"agressividade":50}}]""");

        var result = JogadorLoader.Load(path);

        Assert.True(result.IsFailure);
        Assert.Contains("tecnicos", result.Error.Message);

        File.Delete(path);
    }

    [Fact]
    public void Load_FisicosAusente_RetornaErro()
    {
        var dir = Path.GetTempPath();
        var path = Path.Combine(dir, "jogadores_no_fis.json");
        File.WriteAllText(path, """[{"id":"j1","nome":"Teste","posicaoPrincipal":"CentroAvante","tecnicos":{"passe":50,"finalizacao":50,"drible":50,"cruzamento":50,"chuteDeLonge":50,"cabeceio":50},"mentais":{"decisao":50,"posicionamento":50,"lideranca":50,"agressividade":50}}]""");

        var result = JogadorLoader.Load(path);

        Assert.True(result.IsFailure);
        Assert.Contains("fisicos", result.Error.Message);

        File.Delete(path);
    }

    [Fact]
    public void Load_MentaisAusente_RetornaErro()
    {
        var dir = Path.GetTempPath();
        var path = Path.Combine(dir, "jogadores_no_men.json");
        File.WriteAllText(path, """[{"id":"j1","nome":"Teste","posicaoPrincipal":"CentroAvante","tecnicos":{"passe":50,"finalizacao":50,"drible":50,"cruzamento":50,"chuteDeLonge":50,"cabeceio":50},"fisicos":{"velocidade":50,"forca":50,"resistencia":50,"agilidade":50}}]""");

        var result = JogadorLoader.Load(path);

        Assert.True(result.IsFailure);
        Assert.Contains("mentais", result.Error.Message);

        File.Delete(path);
    }

    // ═══════════════════════════════════════════════════════════════
    // Bug 3: Idade ausente default 25 (viola RN-23)
    // ═══════════════════════════════════════════════════════════════

    [Fact]
    public void Load_IdadeAusente_RetornaErro()
    {
        var dir = Path.GetTempPath();
        var path = Path.Combine(dir, "jogadores_no_idade.json");
        File.WriteAllText(path, """[{"id":"j1","nome":"Teste","posicaoPrincipal":"CentroAvante","tecnicos":{"passe":50,"finalizacao":50,"drible":50,"cruzamento":50,"chuteDeLonge":50,"cabeceio":50},"fisicos":{"velocidade":50,"forca":50,"resistencia":50,"agilidade":50},"mentais":{"decisao":50,"posicionamento":50,"lideranca":50,"agressividade":50}}]""");

        var result = JogadorLoader.Load(path);

        Assert.True(result.IsFailure);
        Assert.Contains("idade", result.Error.Message);
        Assert.Contains("obrigatorio", result.Error.Message);

        File.Delete(path);
    }

    // ═══════════════════════════════════════════════════════════════
    // Bug 7: posicoesSecundarias invalidas agora geram erro (RF-27)
    // ═══════════════════════════════════════════════════════════════

    [Fact]
    public void Load_PosicoesSecundariasInvalida_RetornaErro()
    {
        var dir = Path.GetTempPath();
        var path = Path.Combine(dir, "jogadores_possec_invalid.json");
        File.WriteAllText(path, """[{"id":"j1","nome":"Teste","idade":25,"nacionalidade":"Brasil","clubeOrigem":"c1","posicaoPrincipal":"CentroAvante","posicoesSecundarias":["PosicaoInexistente","Goleiro"],"tecnicos":{"passe":50,"finalizacao":50,"drible":50,"cruzamento":50,"chuteDeLonge":50,"cabeceio":50},"fisicos":{"velocidade":50,"forca":50,"resistencia":50,"agilidade":50},"mentais":{"decisao":50,"posicionamento":50,"lideranca":50,"agressividade":50}}]""");

        var result = JogadorLoader.Load(path);

        Assert.True(result.IsFailure);
        Assert.Contains("posicao secundaria", result.Error.Message);
        Assert.Contains("PosicaoInexistente", result.Error.Message);

        File.Delete(path);
    }

    [Fact]
    public void Load_PosicoesSecundariasValida_CarregaNormalmente()
    {
        var dir = Path.GetTempPath();
        var path = Path.Combine(dir, "jogadores_possec_valid.json");
        File.WriteAllText(path, """[{"id":"j1","nome":"Teste","idade":25,"nacionalidade":"Brasil","clubeOrigem":"c1","posicaoPrincipal":"CentroAvante","posicoesSecundarias":["Goleiro","PontaDireita"],"tecnicos":{"passe":50,"finalizacao":50,"drible":50,"cruzamento":50,"chuteDeLonge":50,"cabeceio":50},"fisicos":{"velocidade":50,"forca":50,"resistencia":50,"agilidade":50},"mentais":{"decisao":50,"posicionamento":50,"lideranca":50,"agressividade":50}}]""");

        var result = JogadorLoader.Load(path);

        Assert.True(result.IsSuccess);
        Assert.Equal(2, result.Value[0].PosicoesSecundarias.Count);

        File.Delete(path);
    }

    // ═══════════════════════════════════════════════════════════════
    // Bug 24: TryGetInt32 crasha com números decimais
    // ═══════════════════════════════════════════════════════════════

    [Fact]
    public void Load_AtributoDecimal_RetornaErro()
    {
        var dir = Path.GetTempPath();
        var path = Path.Combine(dir, "jogadores_attr_dec.json");
        File.WriteAllText(path, """[{"id":"j1","nome":"Teste","idade":25,"nacionalidade":"Brasil","clubeOrigem":"c1","posicaoPrincipal":"CentroAvante","tecnicos":{"passe":50.5,"finalizacao":50,"drible":50,"cruzamento":50,"chuteDeLonge":50,"cabeceio":50},"fisicos":{"velocidade":50,"forca":50,"resistencia":50,"agilidade":50},"mentais":{"decisao":50,"posicionamento":50,"lideranca":50,"agressividade":50}}]""");

        var result = JogadorLoader.Load(path);

        Assert.True(result.IsFailure);
        Assert.Contains("passe", result.Error.Message);

        File.Delete(path);
    }

    [Fact]
    public void Load_IdadeDecimal_RetornaErro()
    {
        var dir = Path.GetTempPath();
        var path = Path.Combine(dir, "jogadores_idade_dec.json");
        File.WriteAllText(path, """[{"id":"j1","nome":"Teste","idade":25.5,"nacionalidade":"Brasil","clubeOrigem":"c1","posicaoPrincipal":"CentroAvante","tecnicos":{"passe":50,"finalizacao":50,"drible":50,"cruzamento":50,"chuteDeLonge":50,"cabeceio":50},"fisicos":{"velocidade":50,"forca":50,"resistencia":50,"agilidade":50},"mentais":{"decisao":50,"posicionamento":50,"lideranca":50,"agressividade":50}}]""");

        var result = JogadorLoader.Load(path);

        Assert.True(result.IsFailure);
        Assert.Contains("idade", result.Error.Message);

        File.Delete(path);
    }

    // ═══════════════════════════════════════════════════════════════
    // Bug 25: Loaders crasham se raiz do JSON não for array
    // ═══════════════════════════════════════════════════════════════

    [Fact]
    public void Load_RootObjeto_RetornaErro()
    {
        var dir = Path.GetTempPath();
        var path = Path.Combine(dir, "jogadores_root_obj.json");
        File.WriteAllText(path, """{"msg":"objeto invalido"}""");

        var result = JogadorLoader.Load(path);

        Assert.True(result.IsFailure);
        Assert.Contains("Raiz do JSON deve ser um array", result.Error.Message);

        File.Delete(path);
    }

    // ═══════════════════════════════════════════════════════════════
    // Bug 26: Propriedades-array malformadas crasham via EnumerateArray()
    // ═══════════════════════════════════════════════════════════════

    [Fact]
    public void Load_PosicoesSecundariasString_RetornaErro()
    {
        var dir = Path.GetTempPath();
        var path = Path.Combine(dir, "jogadores_possec_str.json");
        File.WriteAllText(path, """[{"id":"j1","nome":"Teste","idade":25,"nacionalidade":"Brasil","clubeOrigem":"c1","posicaoPrincipal":"CentroAvante","posicoesSecundarias":"invalido","tecnicos":{"passe":50,"finalizacao":50,"drible":50,"cruzamento":50,"chuteDeLonge":50,"cabeceio":50},"fisicos":{"velocidade":50,"forca":50,"resistencia":50,"agilidade":50},"mentais":{"decisao":50,"posicionamento":50,"lideranca":50,"agressividade":50}}]""");

        var result = JogadorLoader.Load(path);

        Assert.True(result.IsFailure);
        Assert.Contains("posicoesSecundarias", result.Error.Message);

        File.Delete(path);
    }

    // ═══════════════════════════════════════════════════════════════
    // Bug 27: JogadorLoader aceita clubeOrigem vazio como válido
    // ═══════════════════════════════════════════════════════════════

    [Fact]
    public void Load_ClubeOrigemVazio_RetornaErro()
    {
        var dir = Path.GetTempPath();
        var path = Path.Combine(dir, "jogadores_co_vazio.json");
        File.WriteAllText(path, """[{"id":"j1","nome":"Teste","idade":25,"nacionalidade":"Brasil","clubeOrigem":"","posicaoPrincipal":"CentroAvante","tecnicos":{"passe":50,"finalizacao":50,"drible":50,"cruzamento":50,"chuteDeLonge":50,"cabeceio":50},"fisicos":{"velocidade":50,"forca":50,"resistencia":50,"agilidade":50},"mentais":{"decisao":50,"posicionamento":50,"lideranca":50,"agressividade":50}}]""");

        var result = JogadorLoader.Load(path);

        Assert.True(result.IsFailure);
        Assert.Contains("clubeOrigem", result.Error.Message);

        File.Delete(path);
    }

    // ═══════════════════════════════════════════════════════════════
    // Bug 32: Enum.TryParse aceita string numérica em posicaoPrincipal
    // ═══════════════════════════════════════════════════════════════

    [Fact]
    public void Load_PosicaoNumeroInvalido_RetornaErro()
    {
        var dir = Path.GetTempPath();
        var path = Path.Combine(dir, "jogadores_pos_num_invalido.json");
        File.WriteAllText(path, """[{"id":"j1","nome":"Teste","posicaoPrincipal":"999","tecnicos":{"passe":50,"finalizacao":50,"drible":50,"cruzamento":50,"chuteDeLonge":50,"cabeceio":50},"fisicos":{"velocidade":50,"forca":50,"resistencia":50,"agilidade":50},"mentais":{"decisao":50,"posicionamento":50,"lideranca":50,"agressividade":50}}]""");

        var result = JogadorLoader.Load(path);

        Assert.True(result.IsFailure);
        Assert.Contains("posicao", result.Error.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("999", result.Error.Message);

        File.Delete(path);
    }

    // ═══════════════════════════════════════════════════════════════
    // Bug 33: Enum.TryParse aceita string numérica em posicoesSecundarias
    // ═══════════════════════════════════════════════════════════════

    [Fact]
    public void Load_PosicoesSecundariasNumeroInvalido_RetornaErro()
    {
        var dir = Path.GetTempPath();
        var path = Path.Combine(dir, "jogadores_possec_num_invalido.json");
        File.WriteAllText(path, """[{"id":"j1","nome":"Teste","idade":25,"nacionalidade":"Brasil","clubeOrigem":"c1","posicaoPrincipal":"Goleiro","posicoesSecundarias":["Goleiro","999"],"tecnicos":{"passe":50,"finalizacao":50,"drible":50,"cruzamento":50,"chuteDeLonge":50,"cabeceio":50},"fisicos":{"velocidade":50,"forca":50,"resistencia":50,"agilidade":50},"mentais":{"decisao":50,"posicionamento":50,"lideranca":50,"agressividade":50}}]""");

        var result = JogadorLoader.Load(path);

        Assert.True(result.IsFailure);
        Assert.Contains("posicao secundaria", result.Error.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("999", result.Error.Message);

        File.Delete(path);
    }

    // ═══════════════════════════════════════════════════════════════
    // Bug 29: JogadorLoader aceita nacionalidade vazia sem validação
    // ═══════════════════════════════════════════════════════════════

    [Fact]
    public void Load_NacionalidadeAusente_RetornaErro()
    {
        var dir = Path.GetTempPath();
        var path = Path.Combine(dir, "jogadores_no_nac.json");
        File.WriteAllText(path, """[{"id":"j1","nome":"Teste","idade":25,"clubeOrigem":"c1","posicaoPrincipal":"CentroAvante","tecnicos":{"passe":50,"finalizacao":50,"drible":50,"cruzamento":50,"chuteDeLonge":50,"cabeceio":50},"fisicos":{"velocidade":50,"forca":50,"resistencia":50,"agilidade":50},"mentais":{"decisao":50,"posicionamento":50,"lideranca":50,"agressividade":50}}]""");

        var result = JogadorLoader.Load(path);

        Assert.True(result.IsFailure);
        Assert.Contains("nacionalidade", result.Error.Message);

        File.Delete(path);
    }

    [Fact]
    public void Load_NacionalidadeVazia_RetornaErro()
    {
        var dir = Path.GetTempPath();
        var path = Path.Combine(dir, "jogadores_nac_vazia.json");
        File.WriteAllText(path, """[{"id":"j1","nome":"Teste","idade":25,"nacionalidade":"","clubeOrigem":"c1","posicaoPrincipal":"CentroAvante","tecnicos":{"passe":50,"finalizacao":50,"drible":50,"cruzamento":50,"chuteDeLonge":50,"cabeceio":50},"fisicos":{"velocidade":50,"forca":50,"resistencia":50,"agilidade":50},"mentais":{"decisao":50,"posicionamento":50,"lideranca":50,"agressividade":50}}]""");

        var result = JogadorLoader.Load(path);

        Assert.True(result.IsFailure);
        Assert.Contains("nacionalidade", result.Error.Message);

        File.Delete(path);
    }
}
