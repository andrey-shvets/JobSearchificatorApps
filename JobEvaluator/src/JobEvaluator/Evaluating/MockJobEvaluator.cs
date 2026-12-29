using System.Text.Json;
using System.Text.Json.Serialization;
using JobEvaluator.Context;
using JobSearch.Data.Jobs;

namespace JobEvaluator.Evaluating;

/// <summary>
/// Returns fake evaluations without calling a model: a random score, the verdict that follows from it, and fixed texts.
/// </summary>
public sealed class MockJobEvaluator(Random random) : IJobEvaluator
{
    private const int MaxScore = 10;

    private static string[] Reasons { get; } = ["Fake reason: the mock did not read the job.", "Fake reason: the score is random."];

    private static string[] MissingRequirements { get; } = ["Fake requirement: the mock did not compare the job with your files."];

    private static JsonSerializerOptions ResponseOptions { get; } = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    public string Backend => "mock";

    public string Model => "mock";

    public Task<EvaluationResult> EvaluateAsync(Job job, EvaluationContext context, CancellationToken cancellationToken)
    {
        var score = random.Next(0, MaxScore + 1);
        var verdict = VerdictFor(score);

        var result = new EvaluationResult
        {
            Score = score,
            Verdict = verdict,
            Reasons = Reasons,
            MissingRequirements = MissingRequirements,
            RawResponse = JsonSerializer.Serialize(new { score, verdict, Reasons, MissingRequirements }, ResponseOptions),
        };

        return Task.FromResult(result);
    }

    private static Verdict VerdictFor(int score) => score switch
    {
        >= 8 => Verdict.Strong,
        >= 5 => Verdict.Stretch,
        >= 2 => Verdict.Weak,
        _ => Verdict.Skip,
    };
}
