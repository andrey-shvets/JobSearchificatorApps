using System.Text.Json;
using RestEase;

namespace ServicesTestFramework.WebAppTools.Serialization;

/// <summary>
/// RestEase response deserializer that uses System.Text.Json instead of RestEase's default Newtonsoft.Json.
/// </summary>
public sealed class TextJsonResponseDeserializer(JsonSerializerOptions? options) : ResponseDeserializer
{
    public override T Deserialize<T>(string? content, HttpResponseMessage response, ResponseDeserializerInfo info) =>
        JsonSerializer.Deserialize<T>(content ?? string.Empty, options)!;
}
