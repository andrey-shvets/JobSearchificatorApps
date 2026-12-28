using JobReviewer.Api.Features.Options;
using JobSearch.Data.Review;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Options;

namespace JobReviewer.Api.Features.Review;

internal static class ReviewEndpoints
{
    public static IEndpointRouteBuilder MapReviewEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPatch("/api/jobs/{id:long}/review", UpdateReview).WithName("updateReview");

        return app;
    }

    private static async Task<Results<NoContent, ValidationProblem, ProblemHttpResult>> UpdateReview(
        long id,
        UpdateReviewRequest request,
        IOptions<ReviewOptions> reviewOptions,
        IReviewRepository reviewRepository,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        var status = request.Status;
        var note = request.Note?.Trim();

        if (status is null && note is null)
            return Invalid("status", "Required when no note is sent.");

        var requestedReason = request.Reason?.Trim() ?? string.Empty;

        if (status != ReviewStatus.Skipped && requestedReason.Length > 0)
            return Invalid("reason", "Allowed only when status is skipped.");

        string? reason = null;

        if (status == ReviewStatus.Skipped)
        {
            var skipReasons = reviewOptions.Value.SkipReasons;
            reason = ChoiceList.Find(skipReasons, requestedReason);

            if (reason is null)
                return Invalid("reason", ChoiceList.MustBeOneOf(skipReasons));
        }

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
