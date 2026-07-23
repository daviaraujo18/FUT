using FutSimulator.DataLoader;

namespace FutSimulator.Tests.DataLoader;

public class CompetitionConfigLoaderTests
{
    private readonly string _fixturesDir = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "Fixtures");

    [Fact]
    public void Load_JsonValido_RetornaConfigs()
    {
        var path = Path.Combine(_fixturesDir, "competition_configs.json");
        var result = CompetitionConfigLoader.Load(path);

        Assert.True(result.IsSuccess);
        Assert.Equal(3, result.Value.Count);
    }

    [Fact]
    public void Load_FormatoInvalido_RetornaErro()
    {
        var dir = Path.GetTempPath();
        var path = Path.Combine(dir, "config_invalid_fmt.json");
        File.WriteAllText(path, """[{"nome":"Teste","formato":"Inexistente","numeroRodadas":10,"numeroParticipantes":10,"criteriosDesempate":[],"knockoutRules":{"temProrrogacao":false,"temPenaltis":false,"golForaDesempata":false},"classificadosPorFase":0}]""");

        var result = CompetitionConfigLoader.Load(path);

        Assert.True(result.IsFailure);
        Assert.Contains("formato", result.Error.Message);

        File.Delete(path);
    }

    [Fact]
    public void Load_GolForaDesempataTrue_RetornaErro()
    {
        var dir = Path.GetTempPath();
        var path = Path.Combine(dir, "config_gol_fora.json");
        File.WriteAllText(path, """[{"nome":"Teste","formato":"MataMataPuro","numeroRodadas":5,"numeroParticipantes":8,"criteriosDesempate":["agregado"],"knockoutRules":{"temProrrogacao":true,"temPenaltis":true,"golForaDesempata":true},"classificadosPorFase":0}]""");

        var result = CompetitionConfigLoader.Load(path);

        Assert.True(result.IsFailure);
        Assert.Contains("golForaDesempata", result.Error.Message);

        File.Delete(path);
    }

    [Fact]
    public void Load_NumeroParticipantesZero_RetornaErro()
    {
        var dir = Path.GetTempPath();
        var path = Path.Combine(dir, "config_part_zero.json");
        File.WriteAllText(path, """[{"nome":"Teste","formato":"PontosCorridos","numeroRodadas":10,"numeroParticipantes":0,"criteriosDesempate":[],"knockoutRules":{"temProrrogacao":false,"temPenaltis":false,"golForaDesempata":false},"classificadosPorFase":0}]""");

        var result = CompetitionConfigLoader.Load(path);

        Assert.True(result.IsFailure);
        Assert.Contains("numeroParticipantes", result.Error.Message);

        File.Delete(path);
    }

    [Fact]
    public void Load_NumeroParticipantesNegativo_RetornaErro()
    {
        var dir = Path.GetTempPath();
        var path = Path.Combine(dir, "config_part_neg.json");
        File.WriteAllText(path, """[{"nome":"Teste","formato":"PontosCorridos","numeroRodadas":10,"numeroParticipantes":-5,"criteriosDesempate":[],"knockoutRules":{"temProrrogacao":false,"temPenaltis":false,"golForaDesempata":false},"classificadosPorFase":0}]""");

        var result = CompetitionConfigLoader.Load(path);

        Assert.True(result.IsFailure);
        Assert.Contains("numeroParticipantes", result.Error.Message);

        File.Delete(path);
    }

    // ═══════════════════════════════════════════════════════════════
    // Bug 8: CompetitionConfig aceita knockoutRules ausente para formato mata-mata
    // ═══════════════════════════════════════════════════════════════

    [Fact]
    public void Load_MataMataSemKnockoutRules_RetornaErro()
    {
        var dir = Path.GetTempPath();
        var path = Path.Combine(dir, "config_mm_no_kr.json");
        File.WriteAllText(path, """[{"nome":"Copa","formato":"MataMataPuro","numeroRodadas":5,"numeroParticipantes":8,"criteriosDesempate":["agregado"],"classificadosPorFase":0}]""");

        var result = CompetitionConfigLoader.Load(path);

        Assert.True(result.IsFailure);
        Assert.Contains("knockoutRules", result.Error.Message);

        File.Delete(path);
    }

    [Fact]
    public void Load_GruposMaisMataMataSemKnockoutRules_RetornaErro()
    {
        var dir = Path.GetTempPath();
        var path = Path.Combine(dir, "config_gmm_no_kr.json");
        File.WriteAllText(path, """[{"nome":"Liberta","formato":"GruposMaisMatamate","numeroRodadas":6,"numeroParticipantes":32,"criteriosDesempate":["vitorias"],"classificadosPorFase":2}]""");

        var result = CompetitionConfigLoader.Load(path);

        Assert.True(result.IsFailure);
        Assert.Contains("knockoutRules", result.Error.Message);

        File.Delete(path);
    }

    [Fact]
    public void Load_MataMataKnockoutRulesSemProrrogacaoNemPenaltis_RetornaErro()
    {
        var dir = Path.GetTempPath();
        var path = Path.Combine(dir, "config_kr_no_tiebreak.json");
        File.WriteAllText(path, """[{"nome":"Copa","formato":"MataMataPuro","numeroRodadas":5,"numeroParticipantes":8,"criteriosDesempate":["agregado"],"knockoutRules":{"temProrrogacao":false,"temPenaltis":false,"golForaDesempata":false},"classificadosPorFase":0}]""");

        var result = CompetitionConfigLoader.Load(path);

        Assert.True(result.IsFailure);
        Assert.Contains("temProrrogacao", result.Error.Message);

        File.Delete(path);
    }

    // ═══════════════════════════════════════════════════════════════
    // Bug 12: Edge cases
    // ═══════════════════════════════════════════════════════════════

    [Fact]
    public void Load_NumeroParticipantesAusente_RetornaErro()
    {
        var dir = Path.GetTempPath();
        var path = Path.Combine(dir, "config_no_part.json");
        File.WriteAllText(path, """[{"nome":"Teste","formato":"PontosCorridos","numeroRodadas":10,"criteriosDesempate":[],"knockoutRules":{"temProrrogacao":false,"temPenaltis":false,"golForaDesempata":false},"classificadosPorFase":0}]""");

        var result = CompetitionConfigLoader.Load(path);

        Assert.True(result.IsFailure);
        Assert.Contains("numeroParticipantes", result.Error.Message);

        File.Delete(path);
    }

    [Fact]
    public void Load_PontosCorridosSemKnockoutRules_Ok()
    {
        var dir = Path.GetTempPath();
        var path = Path.Combine(dir, "config_pc_no_kr.json");
        File.WriteAllText(path, """[{"nome":"Liga","formato":"PontosCorridos","numeroRodadas":10,"numeroParticipantes":10,"criteriosDesempate":[],"classificadosPorFase":0}]""");

        var result = CompetitionConfigLoader.Load(path);

        // PontosCorridos nao exige knockoutRules
        Assert.True(result.IsSuccess);

        File.Delete(path);
    }

    // ═══════════════════════════════════════════════════════════════
    // Bug 24: TryGetInt32 crasha com números decimais
    // ═══════════════════════════════════════════════════════════════

    [Fact]
    public void Load_NumeroRodadasDecimal_RetornaErro()
    {
        var dir = Path.GetTempPath();
        var path = Path.Combine(dir, "config_rod_dec.json");
        File.WriteAllText(path, """[{"nome":"Teste","formato":"PontosCorridos","numeroRodadas":10.5,"numeroParticipantes":10,"criteriosDesempate":[],"knockoutRules":{"temProrrogacao":false,"temPenaltis":false,"golForaDesempata":false},"classificadosPorFase":0}]""");

        var result = CompetitionConfigLoader.Load(path);

        Assert.True(result.IsFailure);
        Assert.Contains("numeroRodadas", result.Error.Message);

        File.Delete(path);
    }

    // ═══════════════════════════════════════════════════════════════
    // Bug 25: Loaders crasham se raiz do JSON não for array
    // ═══════════════════════════════════════════════════════════════

    [Fact]
    public void Load_RootObjeto_RetornaErro()
    {
        var dir = Path.GetTempPath();
        var path = Path.Combine(dir, "config_root_obj.json");
        File.WriteAllText(path, """{"msg":"objeto invalido"}""");

        var result = CompetitionConfigLoader.Load(path);

        Assert.True(result.IsFailure);
        Assert.Contains("Raiz do JSON deve ser um array", result.Error.Message);

        File.Delete(path);
    }

    // ═══════════════════════════════════════════════════════════════
    // Bug 26: Propriedades-array malformadas crasham via EnumerateArray()
    // ═══════════════════════════════════════════════════════════════

    [Fact]
    public void Load_CriteriosDesempateString_RetornaErro()
    {
        var dir = Path.GetTempPath();
        var path = Path.Combine(dir, "config_crit_str.json");
        File.WriteAllText(path, """[{"nome":"Teste","formato":"PontosCorridos","numeroRodadas":10,"numeroParticipantes":10,"criteriosDesempate":"invalido","knockoutRules":{"temProrrogacao":false,"temPenaltis":false,"golForaDesempata":false},"classificadosPorFase":0}]""");

        var result = CompetitionConfigLoader.Load(path);

        Assert.True(result.IsFailure);
        Assert.Contains("criteriosDesempate", result.Error.Message);

        File.Delete(path);
    }

    // ═══════════════════════════════════════════════════════════════
    // Bug 28: Loaders ignoram itens não-string em arrays silenciosamente (fail-fast RF-27)
    // ═══════════════════════════════════════════════════════════════

    [Fact]
    public void Load_CriteriosDesempateComNumero_RetornaErro()
    {
        var dir = Path.GetTempPath();
        var path = Path.Combine(dir, "config_crit_num.json");
        File.WriteAllText(path, """[{"nome":"Teste","formato":"PontosCorridos","numeroRodadas":10,"numeroParticipantes":10,"criteriosDesempate":["vitorias",123],"knockoutRules":{"temProrrogacao":false,"temPenaltis":false,"golForaDesempata":false},"classificadosPorFase":0}]""");

        var result = CompetitionConfigLoader.Load(path);

        Assert.True(result.IsFailure);
        Assert.Contains("criteriosDesempate", result.Error.Message);
        Assert.Contains("deve ser uma string", result.Error.Message);

        File.Delete(path);
    }

    // ═══════════════════════════════════════════════════════════════
    // Bug 28: Loader sem teste de JSON malformado
    // ═══════════════════════════════════════════════════════════════

    [Fact]
    public void Load_JsonMalformado_RetornaErro()
    {
        var dir = Path.GetTempPath();
        var path = Path.Combine(dir, "config_malformed.json");
        File.WriteAllText(path, """{"quebrado""");

        var result = CompetitionConfigLoader.Load(path);

        Assert.True(result.IsFailure);
        Assert.Contains("Erro ao ler arquivo", result.Error.Message);

        File.Delete(path);
    }

    // ═══════════════════════════════════════════════════════════════
    // Bug 2: CompetitionConfigLoader.GetInt32()/GetBoolean() crash em tipos invalidos
    // ═══════════════════════════════════════════════════════════════

    [Fact]
    public void Load_NumeroRodadasString_RetornaErro()
    {
        var dir = Path.GetTempPath();
        var path = Path.Combine(dir, "config_rod_str.json");
        File.WriteAllText(path, """[{"nome":"Teste","formato":"PontosCorridos","numeroRodadas":"dez","numeroParticipantes":10,"criteriosDesempate":[],"knockoutRules":{"temProrrogacao":false,"temPenaltis":false,"golForaDesempata":false},"classificadosPorFase":0}]""");

        var result = CompetitionConfigLoader.Load(path);

        Assert.True(result.IsFailure);
        Assert.Contains("numeroRodadas", result.Error.Message);

        File.Delete(path);
    }

    [Fact]
    public void Load_GolForaString_RetornaErro()
    {
        var dir = Path.GetTempPath();
        var path = Path.Combine(dir, "config_gf_str.json");
        File.WriteAllText(path, """[{"nome":"Teste","formato":"MataMataPuro","numeroRodadas":5,"numeroParticipantes":8,"criteriosDesempate":["agregado"],"knockoutRules":{"temProrrogacao":true,"temPenaltis":true,"golForaDesempata":"sim"},"classificadosPorFase":0}]""");

        var result = CompetitionConfigLoader.Load(path);

        // "sim" como string nao e boolean valido — deve retornar erro
        Assert.True(result.IsFailure);
        Assert.Contains("golForaDesempata", result.Error.Message);

        File.Delete(path);
    }

    [Fact]
    public void Load_NumeroParticipantesString_RetornaErro()
    {
        var dir = Path.GetTempPath();
        var path = Path.Combine(dir, "config_part_str.json");
        File.WriteAllText(path, """[{"nome":"Teste","formato":"PontosCorridos","numeroRodadas":10,"numeroParticipantes":"vinte","criteriosDesempate":[],"knockoutRules":{"temProrrogacao":false,"temPenaltis":false,"golForaDesempata":false},"classificadosPorFase":0}]""");

        var result = CompetitionConfigLoader.Load(path);

        Assert.True(result.IsFailure);
        Assert.Contains("numeroParticipantes", result.Error.Message);

        File.Delete(path);
    }

    // ═══════════════════════════════════════════════════════════════
    // Bug 30: GetString() crash em campos string com tipo inválido (ex: número)
    // ═══════════════════════════════════════════════════════════════

    [Fact]
    public void Load_NomeNumero_RetornaErro()
    {
        var dir = Path.GetTempPath();
        var path = Path.Combine(dir, "config_nome_num.json");
        File.WriteAllText(path, """[{"nome":999,"formato":"PontosCorridos","numeroRodadas":10,"numeroParticipantes":10,"criteriosDesempate":[],"knockoutRules":{"temProrrogacao":false,"temPenaltis":false,"golForaDesempata":false},"classificadosPorFase":0}]""");

        var result = CompetitionConfigLoader.Load(path);

        Assert.True(result.IsFailure);
        Assert.Contains("nome", result.Error.Message);

        File.Delete(path);
    }

    // ═══════════════════════════════════════════════════════════════
    // Bug 34: Enum.TryParse aceita string numérica em formato
    // ═══════════════════════════════════════════════════════════════

    [Fact]
    public void Load_FormatoNumeroInvalido_RetornaErro()
    {
        var dir = Path.GetTempPath();
        var path = Path.Combine(dir, "config_fmt_num_invalido.json");
        File.WriteAllText(path, """[{"nome":"Teste","formato":"999","numeroRodadas":10,"numeroParticipantes":10,"criteriosDesempate":[],"knockoutRules":{"temProrrogacao":false,"temPenaltis":false,"golForaDesempata":false},"classificadosPorFase":0}]""");

        var result = CompetitionConfigLoader.Load(path);

        Assert.True(result.IsFailure);
        Assert.Contains("formato", result.Error.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("999", result.Error.Message);

        File.Delete(path);
    }

    // ═══════════════════════════════════════════════════════════════
    // Bug 6: CompetitionConfigLoader nao valida classificadosPorFase para GruposMaisMatamate
    // ═══════════════════════════════════════════════════════════════

    [Fact]
    public void Load_GruposMaisMataMataClassificadosZero_RetornaErro()
    {
        var dir = Path.GetTempPath();
        var path = Path.Combine(dir, "config_gmm_class_zero.json");
        File.WriteAllText(path, """[{"nome":"Liberta","formato":"GruposMaisMatamate","numeroRodadas":6,"numeroParticipantes":32,"criteriosDesempate":["vitorias"],"knockoutRules":{"temProrrogacao":true,"temPenaltis":true,"golForaDesempata":false},"classificadosPorFase":0}]""");

        var result = CompetitionConfigLoader.Load(path);

        Assert.True(result.IsFailure);
        Assert.Contains("classificadosPorFase", result.Error.Message);

        File.Delete(path);
    }

    [Fact]
    public void Load_GruposMaisMataMataClassificadosAusente_RetornaErro()
    {
        var dir = Path.GetTempPath();
        var path = Path.Combine(dir, "config_gmm_no_class.json");
        File.WriteAllText(path, """[{"nome":"Liberta","formato":"GruposMaisMatamate","numeroRodadas":6,"numeroParticipantes":32,"criteriosDesempate":["vitorias"],"knockoutRules":{"temProrrogacao":true,"temPenaltis":true,"golForaDesempata":false}}]""");

        var result = CompetitionConfigLoader.Load(path);

        Assert.True(result.IsFailure);
        Assert.Contains("classificadosPorFase", result.Error.Message);

        File.Delete(path);
    }
}
