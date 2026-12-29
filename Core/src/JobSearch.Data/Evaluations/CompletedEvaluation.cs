using JobSearch.Data.Jobs;

namespace JobSearch.Data.Evaluations;

public sealed record CompletedEvaluation : Evaluation
{
    /// <summary>
    /// From 0 to 10.
    /// </summary>
    public required int Score { get; init; }

    public required Verdict Verdict { get; init; }

    public required IReadOnlyList<string> Reasons { get; init; }

    public required IReadOnlyList<string> MissingRequirements { get; init; }

    /// <summary>
    /// Answer of the model as it was received.
    /// </summary>
    public required string RawResponse { get; init; }
}
