using JobReviewer.Api.Data;
using JobReviewer.Api.Features.Review;
using JobReviewer.Api.Features.TitleType;
using Microsoft.Extensions.Options;

namespace JobReviewer.Api.Features.Options;

internal static class OptionsEndpoints
{
    public static IEndpointRouteBuilder MapOptionsEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/options", GetOptions).WithName("getOptions");

        return app;
    }

    private static async Task<OptionsResponse> GetOptions(
        IOptions<ReviewOptions> reviewOptions,
        IOptions<TitleTypeOptions> titleTypeOptions,
        IJobsRepository jobsRepository,
        CancellationToken cancellationToken)
    {
        var titleTypeChoices = titleTypeOptions.Value.Choices;
        var storedTitleTypes = await jobsRepository.GetTitleTypesAsync(cancellationToken);
        var configuredTitleTypes = titleTypeChoices.Intersect(storedTitleTypes, StringComparer.OrdinalIgnoreCase);
        var otherTitleTypes = storedTitleTypes.Except(titleTypeChoices, StringComparer.OrdinalIgnoreCase);
        var workplaceTypes = await jobsRepository.GetWorkplaceTypesAsync(cancellationToken);

        return new OptionsResponse(
            FilterChoices.ReviewStatuses,
            FilterChoices.Verdicts,
            reviewOptions.Value.SkipReasons,
            titleTypeChoices,
            [.. configuredTitleTypes, .. otherTitleTypes],
            workplaceTypes);
    }
}
