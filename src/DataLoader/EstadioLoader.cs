using System.Text.Json;
using FutSimulator.Core;
using FutSimulator.World;
using static FutSimulator.DataLoader.JsonHelpers;

namespace FutSimulator.DataLoader;

public static class EstadioLoader
{
    public static Result<IReadOnlyList<Estadio>> Load(string filePath)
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

        var estadios = new List<Estadio>();
        var ids = new HashSet<string>();

        int index = 0;
        foreach (var element in doc.RootElement.EnumerateArray())
        {
            if (!element.TryGetProperty("id", out var idProp) || !TryGetString(idProp, out var idStr) || string.IsNullOrWhiteSpace(idStr))
                return Error.From("MISSING_FIELD", $"Estadio[{index}]: campo 'id' e obrigatorio");

            if (!ids.Add(idStr))
                return Error.From("DUPLICATE_ID", $"Estadio[{index}]: id '{idStr}' duplicado");

            if (!element.TryGetProperty("nome", out var nomeProp) || !TryGetString(nomeProp, out var nome) || string.IsNullOrWhiteSpace(nome))
                return Error.From("MISSING_FIELD", $"Estadio[{index}]: campo 'nome' e obrigatorio");

            if (!element.TryGetProperty("capacidade", out var capProp) || !TryGetInt32(capProp, out var capacidade) || capacidade <= 0)
                return Error.From("MISSING_FIELD", $"Estadio[{index}]: campo 'capacidade' deve ser um numero maior que zero");

            if (!element.TryGetProperty("dimensoes", out var dimProp))
                return Error.From("MISSING_FIELD", $"Estadio[{index}]: campo 'dimensoes' e obrigatorio");

            int comprimento = dimProp.TryGetProperty("comprimentoLogico", out var comp) && TryGetInt32(comp, out var c) ? c : 0;
            int largura = dimProp.TryGetProperty("larguraLogica", out var larg) && TryGetInt32(larg, out var l) ? l : 0;

            if (comprimento <= 0 || largura <= 0)
                return Error.From("INVALID_DIMENSION", $"Estadio[{index}]: 'dimensoes' devem ter valores maiores que zero");

            string cidade = "";
            if (element.TryGetProperty("cidade", out var cidProp))
            {
                if (!TryGetString(cidProp, out var cidStr) || string.IsNullOrWhiteSpace(cidStr))
                    return Error.From("MISSING_FIELD", $"Estadio[{index}]: campo 'cidade' e obrigatorio");
                cidade = cidStr;
            }

            estadios.Add(new Estadio(
                EstadioId.From(idStr),
                nome,
                cidade,
                capacidade,
                new DimensoesLogicas(comprimento, largura)
            ));

            index++;
        }

        return Result<IReadOnlyList<Estadio>>.Success(estadios);
    }
}
