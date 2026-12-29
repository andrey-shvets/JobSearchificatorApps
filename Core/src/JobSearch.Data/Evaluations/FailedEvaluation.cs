namespace JobSearch.Data.Evaluations;

public sealed record FailedEvaluation : Evaluation
{
    public required string Error { get; init; }
}
