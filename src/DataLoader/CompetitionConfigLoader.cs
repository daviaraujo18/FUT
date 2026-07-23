using System.Text.Json;
using FutSimulator.Core;
using FutSimulator.World;
using static FutSimulator.DataLoader.JsonHelpers;

namespace FutSimulator.DataLoader;

public static class CompetitionConfigLoader
{
    public static Result<IReadOnlyList<CompetitionConfig>> Load(string filePath)
    {
        if (!File.Exists(filePath))
            return Error.From("FILE_NOT_FOUND", $"Arquivo nao encontrado: {filePath}");

        JsonDocument doc;
        try
        {
            var json = File.ReadAllText(filePath);
            doc = JsonDocument.Parse(json);
        }
        catch (Exception ex)
        {
            return Error.From("LOAD_ERROR", $"Erro ao ler arquivo: {ex.Message}");
        }

        if (doc.RootElement.ValueKind != JsonValueKind.Array)
            return Error.From("INVALID_JSON", "Raiz do JSON deve ser um array");

        var configs = new List<CompetitionConfig>();

        int index = 0;
        foreach (var element in doc.RootElement.EnumerateArray())
        {
            if (!element.TryGetProperty("nome", out var nomeProp) || !TryGetString(nomeProp, out var nome) || string.IsNullOrWhiteSpace(nome))
                return Error.From("MISSING_FIELD", $"CompetitionConfig[{index}]: campo 'nome' e obrigatorio");

            if (!element.TryGetProperty("formato", out var fmtProp) || !TryGetString(fmtProp, out var fmtStr))
                return Error.From("MISSING_FIELD", $"CompetitionConfig[{index}]: campo 'formato' e obrigatorio");

            if (!Enum.TryParse<FormatoCompeticao>(fmtStr, true, out var formato) || !Enum.IsDefined(typeof(FormatoCompeticao), formato))
                return Error.From("INVALID_FORMAT", $"CompetitionConfig[{index}]: formato '{fmtStr}' invalido");

            if (!element.TryGetProperty("numeroRodadas", out var rodProp) || !TryGetInt32(rodProp, out var numRodadas) || numRodadas <= 0)
                return Error.From("MISSING_FIELD", $"CompetitionConfig[{index}]: 'numeroRodadas' deve ser um numero maior que zero");

            if (!element.TryGetProperty("numeroParticipantes", out var partProp) || !TryGetInt32(partProp, out var numParticipantes) || numParticipantes <= 0)
                return Error.From("MISSING_FIELD", $"CompetitionConfig[{index}]: 'numeroParticipantes' deve ser um numero maior que zero");

            int classificados = 0;
            if (element.TryGetProperty("classificadosPorFase", out var classProp))
            {
                if (!TryGetInt32(classProp, out classificados))
                    return Error.From("CLASSIFICADOS_INVALIDO", $"CompetitionConfig[{index}]: 'classificadosPorFase' deve ser um numero");
            }

            // Bug 6: Validar que GruposMaisMatamate exige classificadosPorFase > 0
            if (formato == FormatoCompeticao.GruposMaisMatamate && classificados <= 0)
                return Error.From("CLASSIFICADOS_INVALIDO",
                    $"CompetitionConfig[{index}]: formato 'GruposMaisMatamate' exige 'classificadosPorFase' maior que zero");

            var criterios = new List<string>();
            if (element.TryGetProperty("criteriosDesempate", out var critProp))
            {
                if (critProp.ValueKind != JsonValueKind.Array)
                    return Error.From("INVALID_FIELD", $"CompetitionConfig[{index}]: campo 'criteriosDesempate' deve ser um array");

                int critIdx = 0;
                foreach (var c in critProp.EnumerateArray())
                {
                    if (c.ValueKind != JsonValueKind.String)
                        return Error.From("INVALID_FIELD", $"CompetitionConfig[{index}]: 'criteriosDesempate[{critIdx}]' deve ser uma string");
                    criterios.Add(c.GetString()!);
                    critIdx++;
                }
            }

            // Bug 8: MataMataPuro e GruposMaisMatamate exigem knockoutRules com prorrogacao ou penaltis
            bool precisaKnockout = formato == FormatoCompeticao.MataMataPuro || formato == FormatoCompeticao.GruposMaisMatamate;
            bool temKnockoutRules = element.TryGetProperty("knockoutRules", out var krProp);

            if (precisaKnockout && !temKnockoutRules)
                return Error.From("MISSING_KNOCKOUT_RULES",
                    $"CompetitionConfig[{index}]: formato '{fmtStr}' exige 'knockoutRules'");

            var knockoutRules = KnockoutRulesPadrao;
            if (temKnockoutRules)
            {
                var tpResult = TryGetBoolean(krProp, "temProrrogacao", index);
                if (tpResult.IsFailure) return Result<IReadOnlyList<CompetitionConfig>>.Failure(tpResult.Error);
                bool temProrrogacao = tpResult.Value;

                var tpnResult = TryGetBoolean(krProp, "temPenaltis", index);
                if (tpnResult.IsFailure) return Result<IReadOnlyList<CompetitionConfig>>.Failure(tpnResult.Error);
                bool temPenaltis = tpnResult.Value;

                var gfResult = TryGetBoolean(krProp, "golForaDesempata", index);
                if (gfResult.IsFailure) return Result<IReadOnlyList<CompetitionConfig>>.Failure(gfResult.Error);
                bool golFora = gfResult.Value;

                if (golFora)
                    return Error.From("GOL_FORA_BLOQUEADO",
                        $"CompetitionConfig[{index}]: 'golForaDesempata' deve ser false (RN-22)");

                if (precisaKnockout && !temProrrogacao && !temPenaltis)
                    return Error.From("KNOCKOUT_RULES_INVALIDAS",
                        $"CompetitionConfig[{index}]: formato '{fmtStr}' exige 'temProrrogacao' ou 'temPenaltis' true");

                knockoutRules = new KnockoutRules(temProrrogacao, temPenaltis, false);
            }

            configs.Add(new CompetitionConfig(
                nome,
                formato,
                numRodadas,
                numParticipantes,
                criterios,
                knockoutRules,
                classificados
            ));

            index++;
        }

        return Result<IReadOnlyList<CompetitionConfig>>.Success(configs);
    }

    private static readonly KnockoutRules KnockoutRulesPadrao = new(false, false, false);
}
