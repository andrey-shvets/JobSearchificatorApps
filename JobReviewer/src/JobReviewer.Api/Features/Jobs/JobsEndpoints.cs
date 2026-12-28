using JobReviewer.Api.Features.TitleType;
using JobSearch.Data.Jobs;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Options;

namespace JobReviewer.Api.Features.Jobs;

internal static class JobsEndpoints
{
    public static IEndpointRouteBuilder MapJobsEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/jobs", GetJobs).WithName("getJobs");
        app.MapGet("/api/jobs/{id:long}", GetJob).WithName("getJob");

        return app;
    }

    private static async Task<Results<Ok<PagedResponse<JobListItem>>, ValidationProblem>> GetJobs(
        [AsParameters] JobsQuery query,
        IOptions<TitleTypeOptions> titleTypeOptions,
        IJobsRepository jobsRepository,
        CancellationToken cancellationToken)
    {
        var errors = new Dictionary<string, string[]>();
        var filter = query.ToFilter(errors);
        var order = query.ToOrder(errors);

        if (query.Page < 1)
            errors.Add("page", ["Must be 1 or greater."]);

        if (query.PageSize is < 1 or > JobsPaging.MaxPageSize)
            errors.Add("pageSize", [$"Must be between 1 and {JobsPaging.MaxPageSize}."]);

        if (errors.Count > 0)
            return TypedResults.ValidationProblem(errors);

        var titleTypeOrder = titleTypeOptions.Value.Choices;
        var jobList = await jobsRepository.GetPageAsync(filter, order, titleTypeOrder, query.Page, query.PageSize, cancellationToken);

        return TypedResults.Ok(jobList);
    }

    private static async Task<Results<Ok<JobDetail>, ProblemHttpResult>> GetJob(
        long id,
        IJobsRepository jobsRepository,
        CancellationToken cancellationToken)
    {
        var job = await jobsRepository.GetByIdAsync(id, cancellationToken);

        if (job is null)
            return TypedResults.Problem($"Job {id} not found.", statusCode: StatusCodes.Status404NotFound);

        return TypedResults.Ok(job);
    }
}
