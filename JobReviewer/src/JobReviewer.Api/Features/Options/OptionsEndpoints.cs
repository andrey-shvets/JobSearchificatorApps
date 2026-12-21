using System.Text.Json;
using JobReviewer.Api.Features.Jobs;
using JobReviewer.Api.Features.Review;
using Microsoft.Extensions.Options;

namespace JobReviewer.Api.Features.Options;

internal static class OptionsEndpoints
{
    private static IReadOnlyList<string> ReviewStatuses { get; } = NamesOf<ReviewStatus>();

    private static IReadOnlyList<string> Verdicts { get; } = NamesOf<Verdict>();

    public static IEndpointRouteBuilder MapOptionsEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/options", GetOptions);

        return app;
    }

    private static OptionsResponse GetOptions(IOptions<ReviewOptions> reviewOptions) =>
        new(ReviewStatuses, Verdicts, reviewOptions.Value.SkipReasons);

    // Enum.GetNames returns names ordered by value, which is the declared order for these enums.
    private static string[] NamesOf<TEnum>()
        where TEnum : struct, Enum => [.. Enum.GetNames<TEnum>().Select(JsonNamingPolicy.CamelCase.ConvertName)];
}
