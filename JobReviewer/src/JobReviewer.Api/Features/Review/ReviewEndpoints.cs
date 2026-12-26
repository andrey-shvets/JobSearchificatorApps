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

        if (status == ReviewStatus.Skipped && !hasReason)
            return Invalid("reason", "Required when status is skipped.");

        string? reason = null;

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
            return TypedResults.Problem($"Job {id} not found.", statusCode: StatusCodes.Status404NotFound);

        return TypedResults.NoContent();
    }

    private static ValidationProblem Invalid(string field, string error) =>
        TypedResults.ValidationProblem(new Dictionary<string, string[]> { [field] = [error] });
}
