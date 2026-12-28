using JobSearch.Data.Review;

namespace JobSearch.Data.Jobs;

/// <summary>
/// A saved job with its metadata, evaluation and review.
/// </summary>
public sealed record JobDetail : Job
{
    /// <summary>
    /// Job ID.
    /// </summary>
    public required long Id { get; init; }

    /// <summary>
    /// Fields that can change after the job was added.
    /// </summary>
    public required JobMetadata Metadata { get; init; }

    /// <summary>
    /// Evaluation; <see langword="null"/> when the job has not been evaluated.
    /// </summary>
    public required EvaluationDetail? Evaluation { get; init; }

    /// <summary>
    /// Review; its status is <see cref="ReviewStatus.New"/> when none was saved.
    /// </summary>
    public required ReviewDetail Review { get; init; }
}
