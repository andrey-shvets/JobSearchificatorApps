using JobReviewer.Api.Data;
using JobReviewer.Api.Features.Options;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Options;

namespace JobReviewer.Api.Features.TitleType;

internal static class TitleTypeEndpoints
{
    public static IServiceCollection AddTitleTypeFeature(this IServiceCollection services)
    {
        services.AddOptions<TitleTypeOptions>()
            .Configure<IConfiguration>((options, configuration) =>
            {
                var configuredChoices = configuration.GetSection(TitleTypeOptions.SectionKey).Get<string[]>() ?? [];
                options.Choices = ChoiceList.Clean(configuredChoices);
            });

        return services;
    }

    public static IEndpointRouteBuilder MapTitleTypeEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPut("/api/jobs/{id:long}/title-type", UpdateTitleType).WithName("updateTitleType");

        return app;
    }

    private static async Task<Results<NoContent, ValidationProblem, ProblemHttpResult>> UpdateTitleType(
        long id,
        UpdateTitleTypeRequest request,
        IOptions<TitleTypeOptions> titleTypeOptions,
        IJobsRepository jobsRepository,
        CancellationToken cancellationToken)
    {
        var requestedTitleType = request.TitleType?.Trim();

        if (string.IsNullOrEmpty(requestedTitleType))
            return InvalidTitleType("Must not be blank.");

        var choices = titleTypeOptions.Value.Choices;
        var titleType = ChoiceList.Find(choices, requestedTitleType);

        if (titleType is null)
            return InvalidTitleType(ChoiceList.MustBeOneOf(choices));

        var updated = await jobsRepository.UpdateTitleTypeAsync(id, titleType, cancellationToken);

        if (!updated)
            return TypedResults.Problem($"Job {id} not found.", statusCode: StatusCodes.Status404NotFound);

        return TypedResults.NoContent();
    }

    private static ValidationProblem InvalidTitleType(string error) =>
        TypedResults.ValidationProblem(new Dictionary<string, string[]> { ["titleType"] = [error] });
}
