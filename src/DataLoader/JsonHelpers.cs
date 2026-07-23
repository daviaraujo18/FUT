using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using FutSimulator.Core;

namespace FutSimulator.DataLoader;

/// <summary>
/// Métodos auxiliares para parsing seguro de JSON com System.Text.Json.
/// Evita exceções ao acessar propriedades com tipos inesperados.
/// </summary>
internal static class JsonHelpers
{
    /// <summary>Tenta ler um Int32 de um JsonElement. Usa TryGetInt32 nativo do .NET 6+.</summary>
    public static bool TryGetInt32(JsonElement element, out int value)
    {
        if (element.ValueKind == JsonValueKind.Number)
            return element.TryGetInt32(out value);

        value = 0;
        return false;
    }

    /// <summary>Tenta ler uma string de um JsonElement. Retorna false se o elemento não for uma string.</summary>
    public static bool TryGetString(JsonElement element, [NotNullWhen(true)] out string? value)
    {
        if (element.ValueKind == JsonValueKind.String)
        {
            value = element.GetString();
            return true;
        }

        value = null;
        return false;
    }

    /// <summary>
    /// Tenta ler um Boolean de um JsonElement.
    /// Se a propriedade existir e não for booleano, retorna erro.
    /// Se a propriedade não existir, retorna false (padrão seguro).
    /// </summary>
    public static Result<bool> TryGetBoolean(JsonElement parent, string propertyName, int index)
    {
        if (!parent.TryGetProperty(propertyName, out var element))
            return Result<bool>.Success(false); // propriedade opcional, default false

        if (element.ValueKind == JsonValueKind.True || element.ValueKind == JsonValueKind.False)
            return Result<bool>.Success(element.GetBoolean());

        return Error.From("INVALID_BOOLEAN",
            $"CompetitionConfig[{index}]: campo '{propertyName}' deve ser true ou false");
    }
}
