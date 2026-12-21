using JobReviewer.Api.Data;

namespace JobReviewer.Api.Features.Health;

internal static class HealthEndpoints
{
    public static IServiceCollection AddHealthFeature(this IServiceCollection services)
    {
        services.AddHealthChecks().AddCheck<DatabaseFileHealthCheck>("database");

        return services;
    }

    public static IEndpointRouteBuilder MapHealthEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapHealthChecks("/health");

        return app;
    }
}
