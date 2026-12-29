using System.Reflection;
using JobEvaluator.Evaluating;
using JobEvaluator.Tests.Infrastructure;
using Microsoft.Extensions.Logging;

namespace JobEvaluator.Tests.Evaluating;

public class EvaluationRunLogTests
{
    private const string EndOfRun = "The run finished";

    private FakeJobEvaluator JobEvaluator { get; } = new();

    [Test]
    public async Task Run_AnyJobs_LogsStartWithVersionFirst()
    {
        await using var evaluator = new TestEvaluator(JobEvaluator);
        await evaluator.CreateDatabaseAsync(TestJobs.First);
        var versionWithCommit = typeof(EvaluationRun).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion;
        var version = versionWithCommit.Split('+')[0];

        await evaluator.RunAsync();

        await Assert.That(evaluator.Log.GetSnapshot()[0].Message).IsEqualTo($"JobEvaluator {version} started.");
    }

    [Test]
    public async Task Run_CompletedAndFailedJobs_LogsCounts()
    {
        await using var evaluator = new TestEvaluator(JobEvaluator);
        await evaluator.CreateDatabaseAsync(TestJobs.First, TestJobs.Second, TestJobs.Third);
        JobEvaluator.Fail(TestJobs.Second, new InvalidOperationException("No answer from the model."));

        await evaluator.RunAsync();

        await Assert.That(evaluator.Log.LatestRecord.Message).IsEqualTo($"{EndOfRun}: 2 evaluations completed, 1 failed.");
        await Assert.That(evaluator.Log.LatestRecord.Level).IsEqualTo(LogLevel.Information);
        await Assert.That(evaluator.Log.GetSnapshot().Count(record => record.Level == LogLevel.Warning)).IsEqualTo(1);
    }

    [Test]
    public async Task Run_NoWaitingJobs_FinishesWithZeroCounts()
    {
        await using var evaluator = new TestEvaluator(JobEvaluator);
        await evaluator.CreateDatabaseAsync();

        await evaluator.RunAsync();

        await Assert.That(evaluator.Log.LatestRecord.Message).IsEqualTo($"{EndOfRun}: 0 evaluations completed, 0 failed.");
    }

    [Test]
    public async Task Run_ContextNotUsable_LogsReasonAsErrorAndNoEnd()
    {
        await using var evaluator = new TestEvaluator(JobEvaluator, ("EvaluationContext:Folder", string.Empty));

        var exception = await Assert.That(() => evaluator.RunAsync()).Throws<RunStoppedException>();

        var records = evaluator.Log.GetSnapshot();
        var errors = records.Where(record => record.Level == LogLevel.Error).ToArray();
        await Assert.That(errors).Count().IsEqualTo(1);
        await Assert.That(errors[0].Message).IsEqualTo($"The run stopped. {exception!.Message}");
        await Assert.That(records.Any(record => record.Message.StartsWith(EndOfRun, StringComparison.Ordinal))).IsFalse();
    }

    [Test]
    public async Task Run_NewJob_LogsNumberOfJobsAndResult()
    {
        await using var evaluator = new TestEvaluator(new FakeJobEvaluator());
        await evaluator.CreateDatabaseAsync(TestJobs.First);

        await evaluator.RunAsync();

        var messages = evaluator.Log.GetSnapshot().Select(record => record.Message).ToArray();
        await Assert.That(messages).Contains("1 jobs wait for an evaluation. Context files: 1.");
        await Assert.That(messages).Contains($"Evaluated: {TestJobs.First.Title}, {TestJobs.First.Company}. Score 6, Stretch.");
    }
}
