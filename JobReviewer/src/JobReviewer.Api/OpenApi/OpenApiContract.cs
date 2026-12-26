using System.Reflection;
using System.Text.Json;
using Microsoft.OpenApi;

namespace JobReviewer.Api.OpenApi;

/// <summary>
/// The API contract, written to <c>openapi.json</c> by each build.
/// </summary>
internal static class OpenApiContract
{
    /// <summary>
    /// Whether the build started the API only to read its endpoints.
    /// </summary>
    public static bool IsBeingGenerated => Assembly.GetEntryAssembly()?.GetName().Name == "GetDocument.Insider";

    public static IServiceCollection AddOpenApiContract(this IServiceCollection services)
    {
        services.AddOpenApi(options => options.AddOperationTransformer((operation, _, _) =>
        {
            UseCamelCaseParameterNames(operation);

            return Task.CompletedTask;
        }));

        return services;
    }

    // Query parameters bound from a record get the names of its properties.
    private static void UseCamelCaseParameterNames(OpenApiOperation operation)
    {
        foreach (var parameter in operation.Parameters?.OfType<OpenApiParameter>() ?? [])
        {
            if (parameter.Name is { } name)
                parameter.Name = JsonNamingPolicy.CamelCase.ConvertName(name);
        }
    }
}
