using FutSimulator.DataLoader;

namespace FutSimulator.Tests.DataLoader;

public class EstadioLoaderTests
{
    private readonly string _fixturesDir = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "Fixtures");

    [Fact]
    public void Load_JsonValido_RetornaEstadios()
    {
        var path = Path.Combine(_fixturesDir, "estadios.json");
        var result = EstadioLoader.Load(path);

        Assert.True(result.IsSuccess);
        Assert.True(result.Value.Count >= 20);
    }

    [Fact]
    public void Load_CapacidadeZero_RetornaErro()
    {
        var dir = Path.GetTempPath();
        var path = Path.Combine(dir, "estadios_invalid.json");
        File.WriteAllText(path, """[{"id":"e1","nome":"Teste","capacidade":0,"dimensoes":{"comprimentoLogico":105,"larguraLogica":68}}]""");

        var result = EstadioLoader.Load(path);

        Assert.True(result.IsFailure);
        Assert.Contains("capacidade", result.Error.Message);

        File.Delete(path);
    }

    [Fact]
    public void Load_IdAusente_RetornaErro()
    {
        var dir = Path.GetTempPath();
        var path = Path.Combine(dir, "estadios_no_id.json");
        File.WriteAllText(path, """[{"nome":"Teste","capacidade":100,"dimensoes":{"comprimentoLogico":105,"larguraLogica":68}}]""");

        var result = EstadioLoader.Load(path);

        Assert.True(result.IsFailure);
        Assert.Contains("campo 'id' e obrigatorio", result.Error.Message);

        File.Delete(path);
    }

    // ═══════════════════════════════════════════════════════════════
    // Bug 1: EstadioLoader.GetInt32() crash em campo nao numerico
    // ═══════════════════════════════════════════════════════════════

    [Fact]
    public void Load_CapacidadeString_RetornaErro()
    {
        var dir = Path.GetTempPath();
        var path = Path.Combine(dir, "estadios_cap_str.json");
        File.WriteAllText(path, """[{"id":"e1","nome":"Teste","capacidade":"grande","dimensoes":{"comprimentoLogico":105,"larguraLogica":68}}]""");

        var result = EstadioLoader.Load(path);

        Assert.True(result.IsFailure);
        Assert.Contains("capacidade", result.Error.Message);

        File.Delete(path);
    }

    [Fact]
    public void Load_ComprimentoLogicoString_RetornaErro()
    {
        var dir = Path.GetTempPath();
        var path = Path.Combine(dir, "estadios_comp_str.json");
        File.WriteAllText(path, """[{"id":"e1","nome":"Teste","capacidade":100,"dimensoes":{"comprimentoLogico":"cento","larguraLogica":68}}]""");

        var result = EstadioLoader.Load(path);

        Assert.True(result.IsFailure);
        Assert.Contains("dimensoes", result.Error.Message);

        File.Delete(path);
    }

    [Fact]
    public void Load_LarguraLogicaString_RetornaErro()
    {
        var dir = Path.GetTempPath();
        var path = Path.Combine(dir, "estadios_larg_str.json");
        File.WriteAllText(path, """[{"id":"e1","nome":"Teste","capacidade":100,"dimensoes":{"comprimentoLogico":105,"larguraLogica":"sessenta"}}]""");

        var result = EstadioLoader.Load(path);

        Assert.True(result.IsFailure);
        Assert.Contains("dimensoes", result.Error.Message);

        File.Delete(path);
    }

    // ═══════════════════════════════════════════════════════════════
    // Bug 28: Loader sem teste de JSON malformado
    // ═══════════════════════════════════════════════════════════════

    [Fact]
    public void Load_JsonMalformado_RetornaErro()
    {
        var dir = Path.GetTempPath();
        var path = Path.Combine(dir, "estadios_malformed.json");
        File.WriteAllText(path, """{"quebrado""");

        var result = EstadioLoader.Load(path);

        Assert.True(result.IsFailure);
        Assert.Contains("Erro ao ler arquivo", result.Error.Message);

        File.Delete(path);
    }

    // ═══════════════════════════════════════════════════════════════
    // Bug 24: TryGetInt32 crasha com números decimais
    // ═══════════════════════════════════════════════════════════════

    [Fact]
    public void Load_CapacidadeDecimal_RetornaErro()
    {
        var dir = Path.GetTempPath();
        var path = Path.Combine(dir, "estadios_cap_dec.json");
        File.WriteAllText(path, """[{"id":"e1","nome":"Teste","capacidade":100.5,"dimensoes":{"comprimentoLogico":105,"larguraLogica":68}}]""");

        var result = EstadioLoader.Load(path);

        Assert.True(result.IsFailure);
        Assert.Contains("capacidade", result.Error.Message);

        File.Delete(path);
    }

    // ═══════════════════════════════════════════════════════════════
    // Bug 25: Loaders crasham se raiz do JSON não for array
    // ═══════════════════════════════════════════════════════════════

    [Fact]
    public void Load_RootObjeto_RetornaErro()
    {
        var dir = Path.GetTempPath();
        var path = Path.Combine(dir, "estadios_root_obj.json");
        File.WriteAllText(path, """{"msg":"objeto invalido"}""");

        var result = EstadioLoader.Load(path);

        Assert.True(result.IsFailure);
        Assert.Contains("Raiz do JSON deve ser um array", result.Error.Message);

        File.Delete(path);
    }

    // ═══════════════════════════════════════════════════════════════
    // Bug 30: GetString() crash em campos string com tipo inválido (ex: número)
    // ═══════════════════════════════════════════════════════════════

    [Fact]
    public void Load_NomeNumero_RetornaErro()
    {
        var dir = Path.GetTempPath();
        var path = Path.Combine(dir, "estadios_nome_num.json");
        File.WriteAllText(path, """[{"id":"e1","nome":456,"capacidade":100,"dimensoes":{"comprimentoLogico":105,"larguraLogica":68}}]""");

        var result = EstadioLoader.Load(path);

        Assert.True(result.IsFailure);
        Assert.Contains("nome", result.Error.Message);

        File.Delete(path);
    }

    // ═══════════════════════════════════════════════════════════════
    // Bug 31: cidade aceita null e tipo inválido silenciosamente
    // ═══════════════════════════════════════════════════════════════

    [Fact]
    public void Load_CidadeNull_RetornaErro()
    {
        var dir = Path.GetTempPath();
        var path = Path.Combine(dir, "estadios_cid_null.json");
        File.WriteAllText(path, """[{"id":"e1","nome":"Teste","cidade":null,"capacidade":100,"dimensoes":{"comprimentoLogico":105,"larguraLogica":68}}]""");

        var result = EstadioLoader.Load(path);

        Assert.True(result.IsFailure);
        Assert.Contains("cidade", result.Error.Message);

        File.Delete(path);
    }

    [Fact]
    public void Load_CidadeNumero_RetornaErro()
    {
        var dir = Path.GetTempPath();
        var path = Path.Combine(dir, "estadios_cid_num.json");
        File.WriteAllText(path, """[{"id":"e1","nome":"Teste","cidade":123,"capacidade":100,"dimensoes":{"comprimentoLogico":105,"larguraLogica":68}}]""");

        var result = EstadioLoader.Load(path);

        Assert.True(result.IsFailure);
        Assert.Contains("cidade", result.Error.Message);

        File.Delete(path);
    }

    // ═══════════════════════════════════════════════════════════════
    // Bug 4: EstadioLoader nao valida IDs duplicados
    // ═══════════════════════════════════════════════════════════════

    [Fact]
    public void Load_IdDuplicado_RetornaErro()
    {
        var dir = Path.GetTempPath();
        var path = Path.Combine(dir, "estadios_dup_id.json");
        File.WriteAllText(path, """[{"id":"e1","nome":"Maracana","capacidade":78838,"dimensoes":{"comprimentoLogico":105,"larguraLogica":68}},{"id":"e1","nome":"Outro","capacidade":100,"dimensoes":{"comprimentoLogico":105,"larguraLogica":68}}]""");

        var result = EstadioLoader.Load(path);

        Assert.True(result.IsFailure);
        Assert.Contains("duplicado", result.Error.Message);

        File.Delete(path);
    }
}
