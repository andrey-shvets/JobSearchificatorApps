namespace JobSearch.Data.Review;

/// <summary>
/// Review of a job (<c>review</c>).
/// </summary>
public sealed record ReviewDetail
{
    /// <summary>
    /// Review status; <see cref="ReviewStatus.New"/> when no review was saved.
    /// </summary>
    public required ReviewStatus Status { get; init; }

    /// <summary>
    /// Skip reason; <see langword="null"/> unless the job is skipped.
    /// </summary>
    public required string? Reason { get; init; }

    /// <summary>
    /// Free-text note.
    /// </summary>
    public required string? Note { get; init; }

    /// <summary>
    /// When the review was last saved; <see langword="null"/> when no review was saved.
    /// </summary>
    public required DateTimeOffset? UpdatedAt { get; init; }
}
