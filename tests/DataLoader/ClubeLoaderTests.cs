using FutSimulator.DataLoader;

namespace FutSimulator.Tests.DataLoader;

public class ClubeLoaderTests
{
    private readonly string _fixturesDir = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "Fixtures");

    [Fact]
    public void Load_JsonValido_RetornaClubes()
    {
        var path = Path.Combine(_fixturesDir, "clubes.json");
        var result = ClubeLoader.Load(path);

        Assert.True(result.IsSuccess);
        Assert.True(result.Value.Count >= 20);
    }

    [Fact]
    public void Load_NomeAusente_RetornaErro()
    {
        var path = Path.Combine(_fixturesDir, "clubes_invalidos.json");
        var result = ClubeLoader.Load(path);

        Assert.True(result.IsFailure);
        Assert.Contains("campo 'nome' e obrigatorio", result.Error.Message);
    }

    [Fact]
    public void Load_IdDuplicado_RetornaErro()
    {
        var dir = Path.GetTempPath();
        var path = Path.Combine(dir, "clubes_dup.json");
        File.WriteAllText(path, """[{"id":"x","nome":"A","pais":"BR","sigla":"AAAA","cores":"Azul","estadioId":"e1"},{"id":"x","nome":"B","pais":"BR","sigla":"BBBB","cores":"Vermelho","estadioId":"e2"}]""");

        var result = ClubeLoader.Load(path);

        Assert.True(result.IsFailure);
        Assert.Contains("duplicado", result.Error.Message);

        File.Delete(path);
    }

    [Fact]
    public void Load_ArquivoNaoExiste_RetornaErro()
    {
        var result = ClubeLoader.Load("/caminho/inexistente.json");

        Assert.True(result.IsFailure);
        Assert.Contains("Arquivo nao encontrado", result.Error.Message);
    }

    // ═══════════════════════════════════════════════════════════════
    // Bug 7: ClubeLoader nao valida Cores como obrigatorio
    // ═══════════════════════════════════════════════════════════════

    [Fact]
    public void Load_CoresAusente_RetornaErro()
    {
        var dir = Path.GetTempPath();
        var path = Path.Combine(dir, "clubes_no_cores.json");
        File.WriteAllText(path, """[{"id":"c1","nome":"Clube X","pais":"BR","sigla":"XXXX","estadioId":"e1","competicoes":[]}]""");

        var result = ClubeLoader.Load(path);

        Assert.True(result.IsFailure);
        Assert.Contains("cores", result.Error.Message);

        File.Delete(path);
    }

    [Fact]
    public void Load_CoresVazio_RetornaErro()
    {
        var dir = Path.GetTempPath();
        var path = Path.Combine(dir, "clubes_empty_cores.json");
        File.WriteAllText(path, """[{"id":"c1","nome":"Clube X","pais":"BR","sigla":"XXXX","cores":"","estadioId":"e1","competicoes":[]}]""");

        var result = ClubeLoader.Load(path);

        Assert.True(result.IsFailure);
        Assert.Contains("cores", result.Error.Message);

        File.Delete(path);
    }

    // ═══════════════════════════════════════════════════════════════
    // Bug 28: Loader sem teste de JSON malformado
    // ═══════════════════════════════════════════════════════════════

    [Fact]
    public void Load_JsonMalformado_RetornaErro()
    {
        var dir = Path.GetTempPath();
        var path = Path.Combine(dir, "clubes_malformed.json");
        File.WriteAllText(path, """{"quebrado""");

        var result = ClubeLoader.Load(path);

        Assert.True(result.IsFailure);
        Assert.Contains("Erro ao ler arquivo", result.Error.Message);

        File.Delete(path);
    }

    // ═══════════════════════════════════════════════════════════════
    // Bug 25: Loaders crasham se raiz do JSON não for array
    // ═══════════════════════════════════════════════════════════════

    [Fact]
    public void Load_RootObjeto_RetornaErro()
    {
        var dir = Path.GetTempPath();
        var path = Path.Combine(dir, "clubes_root_obj.json");
        File.WriteAllText(path, """{"msg":"objeto invalido"}""");

        var result = ClubeLoader.Load(path);

        Assert.True(result.IsFailure);
        Assert.Contains("Raiz do JSON deve ser um array", result.Error.Message);

        File.Delete(path);
    }

    // ═══════════════════════════════════════════════════════════════
    // Bug 26: Propriedades-array malformadas crasham via EnumerateArray()
    // ═══════════════════════════════════════════════════════════════

    [Fact]
    public void Load_CompeticoesString_RetornaErro()
    {
        var dir = Path.GetTempPath();
        var path = Path.Combine(dir, "clubes_comp_str.json");
        File.WriteAllText(path, """[{"id":"c1","nome":"Clube X","pais":"BR","sigla":"XXXX","cores":"Azul","estadioId":"e1","competicoes":"invalido"}]""");

        var result = ClubeLoader.Load(path);

        Assert.True(result.IsFailure);
        Assert.Contains("competicoes", result.Error.Message);

        File.Delete(path);
    }

    // ═══════════════════════════════════════════════════════════════
    // Bug 30: GetString() crash em campos string com tipo inválido (ex: número, booleano, objeto)
    // ═══════════════════════════════════════════════════════════════

    [Fact]
    public void Load_NomeNumero_RetornaErro()
    {
        var dir = Path.GetTempPath();
        var path = Path.Combine(dir, "clubes_nome_num.json");
        File.WriteAllText(path, """[{"id":"c1","nome":123,"pais":"BR","sigla":"XXXX","cores":"Azul","estadioId":"e1","competicoes":[]}]""");

        var result = ClubeLoader.Load(path);

        Assert.True(result.IsFailure);
        Assert.Contains("nome", result.Error.Message);

        File.Delete(path);
    }

    [Fact]
    public void Load_PaisBooleano_RetornaErro()
    {
        var dir = Path.GetTempPath();
        var path = Path.Combine(dir, "clubes_pais_bool.json");
        File.WriteAllText(path, """[{"id":"c1","nome":"Clube X","pais":true,"sigla":"XXXX","cores":"Azul","estadioId":"e1","competicoes":[]}]""");

        var result = ClubeLoader.Load(path);

        Assert.True(result.IsFailure);
        Assert.Contains("pais", result.Error.Message);

        File.Delete(path);
    }

    [Fact]
    public void Load_SiglaObjeto_RetornaErro()
    {
        var dir = Path.GetTempPath();
        var path = Path.Combine(dir, "clubes_sigla_obj.json");
        File.WriteAllText(path, """[{"id":"c1","nome":"Clube X","pais":"BR","sigla":{},"cores":"Azul","estadioId":"e1","competicoes":[]}]""");

        var result = ClubeLoader.Load(path);

        Assert.True(result.IsFailure);
        Assert.Contains("sigla", result.Error.Message);

        File.Delete(path);
    }

    // ═══════════════════════════════════════════════════════════════
    // Bug 28: Loaders ignoram itens não-string em arrays silenciosamente (fail-fast RF-27)
    // ═══════════════════════════════════════════════════════════════

    [Fact]
    public void Load_CompeticoesComNumero_RetornaErro()
    {
        var dir = Path.GetTempPath();
        var path = Path.Combine(dir, "clubes_comp_num.json");
        File.WriteAllText(path, """[{"id":"c1","nome":"Clube X","pais":"BR","sigla":"XXXX","cores":"Azul","estadioId":"e1","competicoes":["Brasileirao",123]}]""");

        var result = ClubeLoader.Load(path);

        // Bug 28: RF-27 exige fail-fast — item nao-string no array agora retorna erro
        Assert.True(result.IsFailure);
        Assert.Contains("competicoes", result.Error.Message);
        Assert.Contains("deve ser uma string", result.Error.Message);

        File.Delete(path);
    }
}
