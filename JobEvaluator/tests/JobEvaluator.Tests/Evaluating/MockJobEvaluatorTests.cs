using System.Text.Json;
using JobEvaluator.Context;
using JobEvaluator.Evaluating;
using JobEvaluator.Tests.Infrastructure;
using JobSearch.Data.Jobs;
using NSubstitute;
using TUnit.Assertions.Enums;

namespace JobEvaluator.Tests.Evaluating;

public class MockJobEvaluatorTests
{
    [Test]
    [Arguments(0, Verdict.Skip)]
    [Arguments(1, Verdict.Skip)]
    [Arguments(2, Verdict.Weak)]
    [Arguments(4, Verdict.Weak)]
    [Arguments(5, Verdict.Stretch)]
    [Arguments(7, Verdict.Stretch)]
    [Arguments(8, Verdict.Strong)]
    [Arguments(10, Verdict.Strong)]
    public async Task Evaluate_Score_ReturnsMatchingVerdict(int score, Verdict expectedVerdict)
    {
        var random = Substitute.For<Random>();
        random.Next(Arg.Any<int>()).Returns(score);
        random.Next(Arg.Any<int>(), Arg.Any<int>()).Returns(score);

        var result = await EvaluateAsync(new MockJobEvaluator(random));

        await Assert.That(result.Score).IsEqualTo(score);
        await Assert.That(result.Verdict).IsEqualTo(expectedVerdict);
    }

    [Test]
    public async Task Evaluate_ManyTimes_ReturnsAllScoresFromZeroToTen()
    {
        var mockJobEvaluator = new MockJobEvaluator(new Random(Seed: 1));
        var scores = new SortedSet<int>();

        for (var attempt = 0; attempt < 1000; attempt++)
        {
            var result = await EvaluateAsync(mockJobEvaluator);
            scores.Add(result.Score);
        }

        await Assert.That(scores).IsEquivalentTo(Enumerable.Range(0, 11), CollectionOrdering.Matching);
    }

    [Test]
    public async Task Evaluate_AnyJob_ReturnsFakeTextsAndRawResponse()
    {
        var result = await EvaluateAsync(new MockJobEvaluator(new Random(Seed: 1)));

        await Assert.That(result.Reasons).IsNotEmpty();
        await Assert.That(result.Reasons.All(IsMarkedAsFake)).IsTrue();
        await Assert.That(result.MissingRequirements).IsNotEmpty();
        await Assert.That(result.MissingRequirements.All(IsMarkedAsFake)).IsTrue();

        using var rawResponse = JsonDocument.Parse(result.RawResponse);
        var root = rawResponse.RootElement;
        await Assert.That(root.GetProperty("score").GetInt32()).IsEqualTo(result.Score);
        await Assert.That(root.GetProperty("verdict").GetString()).IsEqualTo(result.Verdict.ToString(), StringComparison.OrdinalIgnoreCase);
        await Assert.That(TextsOf(root, "reasons")).IsEquivalentTo(result.Reasons, CollectionOrdering.Matching);
        await Assert.That(TextsOf(root, "missingRequirements")).IsEquivalentTo(result.MissingRequirements, CollectionOrdering.Matching);
    }

    private static Task<EvaluationResult> EvaluateAsync(MockJobEvaluator mockJobEvaluator) =>
        mockJobEvaluator.EvaluateAsync(TestJobs.First, new EvaluationContext([TestEvaluator.ContextFile]), CancellationToken.None);

    private static bool IsMarkedAsFake(string text) => text.Contains("fake", StringComparison.OrdinalIgnoreCase);

    private static string[] TextsOf(JsonElement root, string name) => [.. root.GetProperty(name).EnumerateArray().Select(text => text.GetString()!)];
}
