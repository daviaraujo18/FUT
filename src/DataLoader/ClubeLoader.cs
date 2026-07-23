using System.Text.Json;
using FutSimulator.Core;
using FutSimulator.World;
using static FutSimulator.DataLoader.JsonHelpers;

namespace FutSimulator.DataLoader;

public static class ClubeLoader
{
    public static Result<IReadOnlyList<Clube>> Load(string filePath)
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

        var clubes = new List<Clube>();
        var ids = new HashSet<string>();

        int index = 0;
        foreach (var element in doc.RootElement.EnumerateArray())
        {
            if (!element.TryGetProperty("id", out var idProp) || !TryGetString(idProp, out var idStr) || string.IsNullOrWhiteSpace(idStr))
                return Error.From("MISSING_FIELD", $"Clube[{index}]: campo 'id' e obrigatorio");

            if (!ids.Add(idStr))
                return Error.From("DUPLICATE_ID", $"Clube[{index}]: id '{idStr}' duplicado");

            if (!element.TryGetProperty("nome", out var nomeProp) || !TryGetString(nomeProp, out var nome) || string.IsNullOrWhiteSpace(nome))
                return Error.From("MISSING_FIELD", $"Clube[{index}]: campo 'nome' e obrigatorio");

            if (!element.TryGetProperty("pais", out var paisProp) || !TryGetString(paisProp, out var pais) || string.IsNullOrWhiteSpace(pais))
                return Error.From("MISSING_FIELD", $"Clube[{index}]: campo 'pais' e obrigatorio");

            if (!element.TryGetProperty("sigla", out var siglaProp) || !TryGetString(siglaProp, out var sigla) || sigla.Length < 2 || sigla.Length > 4)
                return Error.From("MISSING_FIELD", $"Clube[{index}]: campo 'sigla' e obrigatorio (2-4 caracteres)");

            if (!element.TryGetProperty("estadioId", out var estadioProp) || !TryGetString(estadioProp, out var estadioId) || string.IsNullOrWhiteSpace(estadioId))
                return Error.From("MISSING_FIELD", $"Clube[{index}]: campo 'estadioId' e obrigatorio");

            if (!element.TryGetProperty("cores", out var coresProp) || !TryGetString(coresProp, out var cores) || string.IsNullOrWhiteSpace(cores))
                return Error.From("MISSING_FIELD", $"Clube[{index}]: campo 'cores' e obrigatorio");

            var competicoes = new List<string>();
            if (element.TryGetProperty("competicoes", out var compProp))
            {
                if (compProp.ValueKind != JsonValueKind.Array)
                    return Error.From("INVALID_FIELD", $"Clube[{index}]: campo 'competicoes' deve ser um array");

                int compIdx = 0;
                foreach (var c in compProp.EnumerateArray())
                {
                    if (c.ValueKind != JsonValueKind.String)
                        return Error.From("INVALID_FIELD", $"Clube[{index}]: 'competicoes[{compIdx}]' deve ser uma string");
                    competicoes.Add(c.GetString()!);
                    compIdx++;
                }
            }

            clubes.Add(new Clube(
                ClubeId.From(idStr),
                nome,
                pais,
                sigla,
                cores,
                EstadioId.From(estadioId),
                competicoes
            ));

            index++;
        }

        return Result<IReadOnlyList<Clube>>.Success(clubes);
    }
}
