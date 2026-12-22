using System.Text.Json;
using System.Text.Json.Serialization;

namespace JobReviewer.Api.Tests.Infrastructure;

/// <summary>
/// The API's JSON wire format as the frontend expects it. Kept separate from the API's own setup on purpose:
/// a change on the API side fails the tests instead of changing both sides.
/// </summary>
public static class ApiJson
{
    public static JsonSerializerOptions Options { get; } = new(JsonSerializerDefaults.Web)
    {
        // Enums only as camelCase strings; a number from the API fails deserialization.
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false) },
    };
}
