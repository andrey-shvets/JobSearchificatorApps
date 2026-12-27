namespace JobReviewer.Api.Features.Review;

/// <summary>
/// Review status of a job (<c>review.status</c>).
/// </summary>
public enum ReviewStatus
{
    /// <summary>Not reviewed yet; also the status of a job without a review row.</summary>
    New,

    /// <summary>Selected to apply to, not applied yet.</summary>
    Shortlisted,

    /// <summary>Applied to the job.</summary>
    Applied,

    /// <summary>Decided not to apply; requires a skip reason.</summary>
    Skipped,
}
