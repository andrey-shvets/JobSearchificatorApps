namespace JobReviewer.Api.Features.Version;

internal static class VersionEndpoints
{
    // The build writes the version as "0.1.15+<commit>".
    private static VersionResponse VersionOfBuild { get; } = new(ThisAssembly.AssemblyInformationalVersion.Split('+')[0]);

    public static IEndpointRouteBuilder MapVersionEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/version", () => VersionOfBuild).WithName("getVersion");

        return app;
    }
}
