using System.Text.Json;
using RestEase;
using ServicesTestFramework.WebAppTools.Serialization;

namespace ServicesTestFramework.WebAppTools.Extensions;

public static class WebApplicationFactoryExtensions
{
    /// <summary>
    /// Create RestEase client for specified interface that serializes request bodies and deserializes responses
    /// with System.Text.Json and <paramref name="jsonOptions"/>.
    /// </summary>
    /// <typeparam name="TController">RestEase controller interface.</typeparam>
    /// <param name="client">Http client for service under test.</param>
    /// <param name="jsonOptions">JSON options describing the service's wire format.</param>
    public static TController ClientFor<TController>(this HttpClient client, JsonSerializerOptions? jsonOptions = null) where TController : class
    {
        var restClient = new RestClient(client)
        {
            RequestBodySerializer = new TextJsonRequestBodySerializer(jsonOptions),
            ResponseDeserializer = new TextJsonResponseDeserializer(jsonOptions),
        };

        return restClient.For<TController>();
    }
}
