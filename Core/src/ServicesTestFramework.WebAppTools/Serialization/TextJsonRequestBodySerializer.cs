using System.Text.Json;
using RestEase;

namespace ServicesTestFramework.WebAppTools.Serialization;

/// <summary>
/// RestEase request body serializer that uses System.Text.Json instead of RestEase's default Newtonsoft.Json.
/// </summary>
public sealed class TextJsonRequestBodySerializer(JsonSerializerOptions? options) : RequestBodySerializer
{
    public override HttpContent? SerializeBody<T>(T body, RequestBodySerializerInfo info)
    {
        if (body is null)
            return null;

        return JsonContent.Create(body, options: options);
    }
}
