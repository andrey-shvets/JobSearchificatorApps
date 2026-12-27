using JobReviewer.Api.Features.Review;

namespace JobReviewer.Api.Data;

internal interface IReviewRepository
{
    /// <summary>
    /// Inserts or changes the review of the job with <paramref name="jobId"/>; <see langword="false"/> when the job does not exist.
    /// </summary>
    /// <param name="jobId">ID of the job.</param>
    /// <param name="status">New status; <see langword="null"/> keeps the saved status and reason.</param>
    /// <param name="reason">Skip reason that belongs to <paramref name="status"/>.</param>
    /// <param name="note">New note; <see langword="null"/> keeps the saved one, an empty string removes it.</param>
    /// <param name="updatedAt">Time of the change.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    Task<bool> UpsertAsync(long jobId, ReviewStatus? status, string? reason, string? note, DateTimeOffset updatedAt, CancellationToken cancellationToken);
}
