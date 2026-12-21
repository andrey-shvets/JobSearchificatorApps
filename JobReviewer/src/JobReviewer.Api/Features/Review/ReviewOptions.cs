namespace JobReviewer.Api.Features.Review;

/// <summary>
/// Configuration of the review feature, section <c>Review</c>.
/// </summary>
public sealed class ReviewOptions
{
    public const string SectionKey = "Review";

    /// <summary>
    /// Reasons offered when a job is skipped. After binding, blank entries are dropped, the rest are trimmed,
    /// and case-insensitive duplicates are dropped, keeping the first occurrence.
    /// </summary>
    public IReadOnlyList<string> SkipReasons { get; set; } = [];
}
