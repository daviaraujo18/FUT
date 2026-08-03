using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace FutSimulator.Persistence.JsonConverters;

/// <summary>
/// Converte, de forma genérica, qualquer identificador forte no padrão
/// já usado em todo o domínio — <c>readonly record struct XxxId(Guid Value)</c>
/// (ex.: <see cref="Season.ClubeParticipanteId"/>, <see cref="Season.TemporadaId"/>,
/// <see cref="CompetitionSystem.FaseId"/>, <see cref="CompetitionSystem.RodadaId"/>,
/// <see cref="CompetitionSystem.ConfrontoId"/>, <see cref="Core.JogadorId"/>,
/// <see cref="Core.ClubeId"/>) — de/para uma string JSON simples (o GUID),
/// em vez da serialização implícita padrão do <c>System.Text.Json</c>, que
/// produziria um objeto aninhado <c>{"Value":"..."}</c>. Evita ter que
/// escrever um conversor dedicado para cada um dos identificadores usados em
/// <see cref="SeasonSnapshot"/> (critério de aceite da Tarefa 8.7: "tipos
/// fortemente tipados como ClubeId/FaseId recebem JsonConverter explícito
/// quando necessário").
/// </summary>
public sealed class GuidIdJsonConverterFactory : JsonConverterFactory
{
    public override bool CanConvert(Type typeToConvert)
    {
        if (!typeToConvert.IsValueType)
        {
            return false;
        }

        var valueProperty = typeToConvert.GetProperty("Value", BindingFlags.Public | BindingFlags.Instance);
        if (valueProperty is null || valueProperty.PropertyType != typeof(Guid))
        {
            return false;
        }

        return typeToConvert.GetConstructor(new[] { typeof(Guid) }) is not null;
    }

    public override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options)
    {
        var converterType = typeof(GuidIdJsonConverter<>).MakeGenericType(typeToConvert);
        return (JsonConverter)Activator.CreateInstance(converterType)!;
    }
}

/// <summary>
/// Conversor concreto por tipo, criado pela <see cref="GuidIdJsonConverterFactory"/>.
/// </summary>
internal sealed class GuidIdJsonConverter<T> : JsonConverter<T> where T : struct
{
    private static readonly ConstructorInfo Constructor =
        typeof(T).GetConstructor(new[] { typeof(Guid) })
        ?? throw new InvalidOperationException($"O tipo '{typeof(T).Name}' não possui um construtor público que receba um único parâmetro Guid.");

    private static readonly PropertyInfo ValueProperty =
        typeof(T).GetProperty("Value", BindingFlags.Public | BindingFlags.Instance)
        ?? throw new InvalidOperationException($"O tipo '{typeof(T).Name}' não possui uma propriedade pública 'Value'.");

    public override T Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var texto = reader.GetString();
        if (texto is null)
        {
            throw new JsonException($"Valor nulo/ausente ao desserializar '{typeToConvert.Name}' — era esperada uma string com um Guid.");
        }

        var guid = Guid.Parse(texto);
        return (T)Constructor.Invoke(new object[] { guid });
    }

    public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options)
    {
        var guid = (Guid)ValueProperty.GetValue(value)!;
        writer.WriteStringValue(guid);
    }
}
