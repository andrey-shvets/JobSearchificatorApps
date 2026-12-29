namespace JobSearch.Data.Evaluations;

/// <summary>
/// Result of evaluating one job: a <see cref="CompletedEvaluation"/> or a <see cref="FailedEvaluation"/>.
/// </summary>
public abstract record Evaluation
{
    public required long JobId { get; init; }

    /// <summary>
    /// What ran the model, for example <c>mock</c>.
    /// </summary>
    public required string Backend { get; init; }

    public required string Model { get; init; }

    /// <summary>
    /// Identifies the Evaluation Context that was used.
    /// </summary>
    public required string InputHash { get; init; }

    /// <summary>
    /// Time of the evaluation. Saved in UTC with a precision of one second.
    /// </summary>
    public required DateTimeOffset EvaluatedAt { get; init; }
}
