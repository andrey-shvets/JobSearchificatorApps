using JobReviewer.Api.Data;
using Microsoft.AspNetCore.Http.HttpResults;

namespace JobReviewer.Api.Features.Jobs;

internal static class JobsEndpoints
{
    public static IEndpointRouteBuilder MapJobsEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/jobs", GetJobs);

        return app;
    }

    private static async Task<Results<Ok<PagedResponse<JobListItem>>, ValidationProblem>> GetJobs(
        IJobsRepository jobsRepository,
        CancellationToken cancellationToken,
        int page = 1,
        int pageSize = JobsPaging.DefaultPageSize)
    {
        var errors = new Dictionary<string, string[]>();

        if (page < 1)
            errors[nameof(page)] = ["Must be 1 or greater."];

        if (pageSize is < 1 or > JobsPaging.MaxPageSize)
            errors[nameof(pageSize)] = [$"Must be between 1 and {JobsPaging.MaxPageSize}."];

        if (errors.Count > 0)
            return TypedResults.ValidationProblem(errors);

        var jobList = await jobsRepository.GetPageAsync(page, pageSize, cancellationToken);

        return TypedResults.Ok(jobList);
    }
}
