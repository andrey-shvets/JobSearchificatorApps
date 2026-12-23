using JobReviewer.Api.Features.Review;

namespace JobReviewer.Api.Data;

internal interface IReviewRepository
{
    /// <summary>
    /// Inserts or replaces the review of the job with <paramref name="jobId"/>; <see langword="false"/> when the job does not exist.
    /// </summary>
    Task<bool> UpsertAsync(long jobId, ReviewStatus status, string? reason, string? note, DateTimeOffset updatedAt, CancellationToken cancellationToken);
}
