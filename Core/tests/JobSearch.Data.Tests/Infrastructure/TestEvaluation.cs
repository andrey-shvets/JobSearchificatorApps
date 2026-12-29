using JobSearch.Data.Evaluations;
using JobSearch.Data.Jobs;

namespace JobSearch.Data.Tests.Infrastructure;

/// <summary>
/// Evaluations with a value in every field.
/// </summary>
public static class TestEvaluation
{
    private static DateTimeOffset EvaluatedAt { get; } = new(2026, 12, 11, 9, 30, 15, TimeSpan.Zero);

    public static CompletedEvaluation CompletedFor(long jobId) => new()
    {
        JobId = jobId,
        Backend = "test backend",
        Model = "test model",
        InputHash = "hash of completed",
        EvaluatedAt = EvaluatedAt,
        Score = 6,
        Verdict = Verdict.Stretch,
        Reasons = ["Knows .NET", "Has \"payment\" experience"],
        MissingRequirements = ["Kubernetes", "German"],
        RawResponse = """{ "score": 6 }""",
    };

    public static FailedEvaluation FailedFor(long jobId) => new()
    {
        JobId = jobId,
        Backend = "failing backend",
        Model = "failing model",
        InputHash = "hash of failed",
        EvaluatedAt = EvaluatedAt.AddDays(-1),
        Error = "No answer from the model.",
    };
}
