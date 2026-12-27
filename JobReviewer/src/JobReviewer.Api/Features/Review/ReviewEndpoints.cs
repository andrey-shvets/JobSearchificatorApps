using JobReviewer.Api.Data;
using JobReviewer.Api.Features.Options;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Options;

namespace JobReviewer.Api.Features.Review;

internal static class ReviewEndpoints
{
    public static IEndpointRouteBuilder MapReviewEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPut("/api/jobs/{id:long}/review", UpdateReview).WithName("updateReview");

        return app;
    }

    private static async Task<Results<NoContent, ValidationProblem, ProblemHttpResult>> UpdateReview(
        long id,
        UpdateReviewRequest request,
        IOptions<ReviewOptions> reviewOptions,
        IJobsRepository jobsRepository,
        IReviewRepository reviewRepository,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        if (request.Status is not { } status)
            return Invalid("status", "Required.");

        var requestedReason = request.Reason?.Trim();
        var hasReason = !string.IsNullOrEmpty(requestedReason);

        if (status != ReviewStatus.Skipped && hasReason)
            return Invalid("reason", "Allowed only when status is skipped.");

        string? reason = null;

        // Without a new reason a skipped job keeps its current one, even if it is no longer configured.
        if (status == ReviewStatus.Skipped && !hasReason)
        {
            var job = await jobsRepository.GetByIdAsync(id, cancellationToken);

            if (job is null)
                return JobNotFound(id);

            if (job.ReviewReason is null)
                return Invalid("reason", "Required to skip a job that is not skipped yet.");

            reason = job.ReviewReason;
        }

        if (!string.IsNullOrEmpty(requestedReason))
        {
            var skipReasons = reviewOptions.Value.SkipReasons;
            reason = ChoiceList.Find(skipReasons, requestedReason);

            if (reason is null)
                return Invalid("reason", ChoiceList.MustBeOneOf(skipReasons));
        }

        var note = request.Note?.Trim();

        if (string.IsNullOrEmpty(note))
            note = null;

        var updated = await reviewRepository.UpsertAsync(id, status, reason, note, timeProvider.GetUtcNow(), cancellationToken);

        if (!updated)
            return JobNotFound(id);

        return TypedResults.NoContent();
    }

    private static ProblemHttpResult JobNotFound(long id) =>
        TypedResults.Problem($"Job {id} not found.", statusCode: StatusCodes.Status404NotFound);

    private static ValidationProblem Invalid(string field, string error) =>
        TypedResults.ValidationProblem(new Dictionary<string, string[]> { [field] = [error] });
}
