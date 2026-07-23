using FutSimulator.DataLoader;

namespace FutSimulator.Tests.DataLoader;

public class WorldLoaderTests
{
    private readonly string _fixturesDir = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "Fixtures");

    private WorldDataPaths ValidPaths => new(
        Path.Combine(_fixturesDir, "clubes.json"),
        Path.Combine(_fixturesDir, "jogadores.json"),
        Path.Combine(_fixturesDir, "estadios.json"),
        Path.Combine(_fixturesDir, "competition_configs.json")
    );

    [Fact]
    public void Load_TodosArquivosValidos_RetornaWorldData()
    {
        var result = WorldLoader.Load(ValidPaths);

        Assert.True(result.IsSuccess);
        Assert.True(result.Value.Clubes.Count >= 20);
        Assert.True(result.Value.Jogadores.Count >= 400);
        Assert.True(result.Value.Estadios.Count >= 20);
        Assert.Equal(3, result.Value.CompetitionConfigs.Count);
    }

    [Fact]
    public void Load_ClubesAusente_RetornaErro()
    {
        var paths = ValidPaths with { Clubes = "/caminho/inexistente.json" };
        var result = WorldLoader.Load(paths);

        Assert.True(result.IsFailure);
        Assert.Contains("Arquivo nao encontrado", result.Error.Message);
    }

    [Fact]
    public void Load_EstadioInexistente_RetornaErro()
    {
        var dir = Path.GetTempPath();
        var clubesPath = Path.Combine(dir, "clubes_bad_ref.json");
        File.WriteAllText(clubesPath, """[{"id":"c1","nome":"Clube X","pais":"BR","sigla":"XXXX","cores":"Azul","estadioId":"e_inexistente","competicoes":[]}]""");
        var estadiosPath = Path.Combine(dir, "estadios_one.json");
        File.WriteAllText(estadiosPath, """[{"id":"e1","nome":"Estadio","cidade":"Cidade","capacidade":100,"dimensoes":{"comprimentoLogico":105,"larguraLogica":68}}]""");

        var paths = ValidPaths with
        {
            Clubes = clubesPath,
            Estadios = estadiosPath
        };

        var result = WorldLoader.Load(paths);

        Assert.True(result.IsFailure);
        Assert.Contains("referencia a estadio inexistente", result.Error.Message);

        File.Delete(clubesPath);
        File.Delete(estadiosPath);
    }

    [Fact]
    public void Load_JogadoresInsuficientes_RetornaErro()
    {
        var dir = Path.GetTempPath();
        var jogPath = Path.Combine(dir, "jogs_few.json");
        File.WriteAllText(jogPath, """[{"id":"j1","nome":"Jogador","idade":25,"nacionalidade":"BR","clubeOrigem":"c1","posicaoPrincipal":"Goleiro","tecnicos":{"passe":50,"finalizacao":50,"drible":50,"cruzamento":50,"chuteDeLonge":50,"cabeceio":50},"fisicos":{"velocidade":50,"forca":50,"resistencia":50,"agilidade":50},"mentais":{"decisao":50,"posicionamento":50,"lideranca":50,"agressividade":50}}]""");

        var paths = ValidPaths with { Jogadores = jogPath };
        var result = WorldLoader.Load(paths);

        Assert.True(result.IsFailure);
        Assert.Contains("Pool insuficiente de jogadores", result.Error.Message);

        File.Delete(jogPath);
    }

    [Fact]
    public void Load_JogadorClubeOrigemInexistente_RetornaErro()
    {
        var dir = Path.GetTempPath();
        var clubesPath = Path.Combine(dir, "clubes_min.json");

        var clubesJson = string.Join(",", Enumerable.Range(1, 20).Select(i =>
            $"{{\"id\":\"c{i:D3}\",\"nome\":\"Clube {i}\",\"pais\":\"BR\",\"sigla\":\"C{i:D2}\",\"cores\":\"Azul\",\"estadioId\":\"e{i:D3}\",\"competicoes\":[]}}"));
        File.WriteAllText(clubesPath, $"[{clubesJson}]");

        var jogPath = Path.Combine(dir, "jogs_bad_clube.json");
        var jogadores = Enumerable.Range(1, 400).Select(i =>
            $"{{\"id\":\"j{i:D4}\",\"nome\":\"Jogador {i}\",\"idade\":25,\"nacionalidade\":\"BR\",\"posicaoPrincipal\":\"Goleiro\",\"tecnicos\":{{\"passe\":50,\"finalizacao\":50,\"drible\":50,\"cruzamento\":50,\"chuteDeLonge\":50,\"cabeceio\":50}},\"fisicos\":{{\"velocidade\":50,\"forca\":50,\"resistencia\":50,\"agilidade\":50}},\"mentais\":{{\"decisao\":50,\"posicionamento\":50,\"lideranca\":50,\"agressividade\":50}},\"clubeOrigem\":\"c001\"}}").ToList();
        jogadores[0] = $"{{\"id\":\"j0001\",\"nome\":\"Jogador Ruim\",\"idade\":30,\"nacionalidade\":\"BR\",\"posicaoPrincipal\":\"Goleiro\",\"tecnicos\":{{\"passe\":50,\"finalizacao\":50,\"drible\":50,\"cruzamento\":50,\"chuteDeLonge\":50,\"cabeceio\":50}},\"fisicos\":{{\"velocidade\":50,\"forca\":50,\"resistencia\":50,\"agilidade\":50}},\"mentais\":{{\"decisao\":50,\"posicionamento\":50,\"lideranca\":50,\"agressividade\":50}},\"clubeOrigem\":\"clube_inexistente\"}}";
        File.WriteAllText(jogPath, $"[{string.Join(",", jogadores)}]");

        var estadiosPath = Path.Combine(dir, "estadios_min.json");
        var estadiosJson = string.Join(",", Enumerable.Range(1, 20).Select(i =>
            $"{{\"id\":\"e{i:D3}\",\"nome\":\"Estadio {i}\",\"cidade\":\"Cidade\",\"capacidade\":100,\"dimensoes\":{{\"comprimentoLogico\":105,\"larguraLogica\":68}}}}"));
        File.WriteAllText(estadiosPath, $"[{estadiosJson}]");

        var paths = ValidPaths with
        {
            Clubes = clubesPath,
            Jogadores = jogPath,
            Estadios = estadiosPath
        };

        var result = WorldLoader.Load(paths);

        Assert.True(result.IsFailure);
        Assert.Contains("referencia a clube inexistente", result.Error.Message);

        File.Delete(clubesPath);
        File.Delete(jogPath);
        File.Delete(estadiosPath);
    }

    // ═══════════════════════════════════════════════════════════════
    // Bug 12: Edge cases
    // ═══════════════════════════════════════════════════════════════

    [Fact]
    public void Load_CompetitionConfigsAusente_RetornaErro()
    {
        var paths = ValidPaths with { CompetitionConfigs = "/caminho/inexistente.json" };
        var result = WorldLoader.Load(paths);

        Assert.True(result.IsFailure);
        Assert.Contains("Arquivo nao encontrado", result.Error.Message);
    }

    [Fact]
    public void Load_ClubesInsuficientes_RetornaErro()
    {
        var dir = Path.GetTempPath();
        var clubesPath = Path.Combine(dir, "clubes_few.json");
        File.WriteAllText(clubesPath, """[{"id":"c1","nome":"Unico","pais":"BR","sigla":"UNI","cores":"Azul","estadioId":"e1","competicoes":[]}]""");
        var estadiosPath = Path.Combine(dir, "estadios_one.json");
        File.WriteAllText(estadiosPath, """[{"id":"e1","nome":"Estadio","cidade":"Cidade","capacidade":100,"dimensoes":{"comprimentoLogico":105,"larguraLogica":68}}]""");

        var paths = ValidPaths with
        {
            Clubes = clubesPath,
            Estadios = estadiosPath
        };

        var result = WorldLoader.Load(paths);

        Assert.True(result.IsFailure);
        Assert.Contains("Pool insuficiente de clubes", result.Error.Message);

        File.Delete(clubesPath);
        File.Delete(estadiosPath);
    }

    // ═══════════════════════════════════════════════════════════════
    // Bug 26: WorldLoader nao valida CompetitionConfigs vazio
    // ═══════════════════════════════════════════════════════════════

    [Fact]
    public void Load_CompetitionConfigsVazio_RetornaErro()
    {
        var dir = Path.GetTempPath();
        var configPath = Path.Combine(dir, "configs_empty.json");
        File.WriteAllText(configPath, "[]");

        var paths = ValidPaths with { CompetitionConfigs = configPath };
        var result = WorldLoader.Load(paths);

        Assert.True(result.IsFailure);
        Assert.Contains("Nenhuma configuracao de competicao", result.Error.Message);

        File.Delete(configPath);
    }
}
