using JobEvaluator.Evaluating;
using JobSearch.Data.Jobs;

namespace JobEvaluator.Tests.Infrastructure;

/// <summary>
/// An evaluation result with a value in every field.
/// </summary>
public static class TestResults
{
    public static EvaluationResult Result { get; } = new()
    {
        Score = 6,
        Verdict = Verdict.Stretch,
        Reasons = ["Knows .NET", "Knows payment services"],
        MissingRequirements = ["Kubernetes"],
        RawResponse = """{ "score": 6 }""",
    };
}
