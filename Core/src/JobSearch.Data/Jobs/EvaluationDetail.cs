namespace JobSearch.Data.Jobs;

/// <summary>
/// Evaluation of a job, completed or failed (<c>evaluation</c>).
/// </summary>
public sealed record EvaluationDetail
{
    /// <summary>
    /// Evaluation status.
    /// </summary>
    public required EvaluationStatus Status { get; init; }

    /// <summary>
    /// Verdict; <see langword="null"/> unless the evaluation is completed.
    /// </summary>
    public required Verdict? Verdict { get; init; }

    /// <summary>
    /// Score, 0–10; <see langword="null"/> unless the evaluation is completed.
    /// </summary>
    public required int? Score { get; init; }

    /// <summary>
    /// Reasons for the verdict; <see langword="null"/> unless the evaluation is completed.
    /// </summary>
    public required IReadOnlyList<string>? Reasons { get; init; }

    /// <summary>
    /// Requirements the CV does not meet; <see langword="null"/> unless the evaluation is completed.
    /// </summary>
    public required IReadOnlyList<string>? MissingRequirements { get; init; }

    /// <summary>
    /// Model that evaluated the job.
    /// </summary>
    public required string Model { get; init; }

    /// <summary>
    /// When the job was evaluated.
    /// </summary>
    public required DateTimeOffset EvaluatedAt { get; init; }

    /// <summary>
    /// Error of a failed evaluation; <see langword="null"/> otherwise.
    /// </summary>
    public required string? Error { get; init; }
}
