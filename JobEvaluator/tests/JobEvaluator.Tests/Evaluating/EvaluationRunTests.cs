using JobEvaluator.Context;
using JobEvaluator.Tests.Infrastructure;
using JobSearch.Data.Evaluations;
using JobSearch.Data.Jobs;

namespace JobEvaluator.Tests.Evaluating;

public class EvaluationRunTests
{
    private FakeJobEvaluator JobEvaluator { get; } = new();

    [Test]
    public async Task Run_NewJob_SavesCompletedEvaluation()
    {
        await using var evaluator = new TestEvaluator(JobEvaluator);
        var jobIds = await evaluator.CreateDatabaseAsync(TestJobs.First);

        await evaluator.RunAsync();

        await ShouldBeAsync(await evaluator.GetEvaluationAsync(jobIds[0]), CompletedFor(jobIds[0], evaluator));
    }

    [Test]
    public async Task Run_NewFailedAndCompletedJobs_EvaluatesNewAndFailed()
    {
        await using var evaluator = new TestEvaluator(JobEvaluator);
        var jobIds = await evaluator.CreateDatabaseAsync(TestJobs.First, TestJobs.Second, TestJobs.Third);
        var earlierCompleted = CompletedFor(jobIds[1], evaluator) with { Score = 9, Verdict = Verdict.Strong, InputHash = "earlier hash" };
        await evaluator.SaveEvaluationAsync(FailedFor(jobIds[0], evaluator, "An earlier error."));
        await evaluator.SaveEvaluationAsync(earlierCompleted);

        await evaluator.RunAsync();

        await ShouldBeAsync(await evaluator.GetEvaluationAsync(jobIds[0]), CompletedFor(jobIds[0], evaluator));
        await ShouldBeAsync(await evaluator.GetEvaluationAsync(jobIds[1]), earlierCompleted);
        await ShouldBeAsync(await evaluator.GetEvaluationAsync(jobIds[2]), CompletedFor(jobIds[2], evaluator));
        await Assert.That(JobEvaluator.Calls).Count().IsEqualTo(2);
    }

    [Test]
    public async Task Run_NewJob_PassesJobWithDescriptionAndContext()
    {
        await using var evaluator = new TestEvaluator(JobEvaluator);
        var jobIds = await evaluator.CreateDatabaseAsync(TestJobs.First);
        var savedJob = await evaluator.GetJobAsync(jobIds[0]);

        await evaluator.RunAsync();

        await Assert.That(JobEvaluator.Calls).Count().IsEqualTo(1);
        var (job, context) = JobEvaluator.Calls[0];
        await Assert.That(job.Description).IsEqualTo(TestJobs.First.Description);
        await Assert.That(job as JobDetail).IsEquivalentTo(savedJob);
        await Assert.That(context.Files).IsEquivalentTo([TestEvaluator.ContextFile]);
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Run_OneJobFails_SavesFailureAndContinues(bool isTimeout)
    {
        const string Error = "No answer from the model.";
        await using var evaluator = new TestEvaluator(JobEvaluator);
        var jobIds = await evaluator.CreateDatabaseAsync(TestJobs.First, TestJobs.Second);
        JobEvaluator.Fail(TestJobs.First, isTimeout ? new TaskCanceledException(Error) : new InvalidOperationException(Error));

        await evaluator.RunAsync();

        await Assert.That(await evaluator.GetEvaluationAsync(jobIds[0])).IsEqualTo(FailedFor(jobIds[0], evaluator, Error));
        await ShouldBeAsync(await evaluator.GetEvaluationAsync(jobIds[1]), CompletedFor(jobIds[1], evaluator));
    }

    [Test]
    public async Task Run_CanceledDuringSecondJob_KeepsFirstEvaluation()
    {
        using var cancellation = new CancellationTokenSource();
        await using var evaluator = new TestEvaluator(JobEvaluator);
        var jobIds = await evaluator.CreateDatabaseAsync(TestJobs.First, TestJobs.Second);
        Evaluation? firstAtStartOfSecond = null;

        JobEvaluator.Before(TestJobs.Second, async () =>
        {
            firstAtStartOfSecond = await evaluator.GetEvaluationAsync(jobIds[0]);
            await cancellation.CancelAsync();
        });

        await Assert.That(() => evaluator.RunAsync(cancellation.Token)).Throws<OperationCanceledException>();

        await ShouldBeAsync(firstAtStartOfSecond, CompletedFor(jobIds[0], evaluator));
        await ShouldBeAsync(await evaluator.GetEvaluationAsync(jobIds[0]), CompletedFor(jobIds[0], evaluator));
        await Assert.That(await evaluator.GetEvaluationAsync(jobIds[1])).IsNull();
    }

    [Test]
    public async Task Run_DatabaseWithoutTables_MigratesAndFinishes()
    {
        await using var evaluator = new TestEvaluator(JobEvaluator);
        await evaluator.CreateDatabaseFileAsync(string.Empty);

        await evaluator.RunAsync();

        await Assert.That(evaluator.Log.LatestRecord.Message).IsEqualTo("The run finished: 0 evaluations completed, 0 failed.");
    }

    private static CompletedEvaluation CompletedFor(long jobId, TestEvaluator evaluator) => new()
    {
        JobId = jobId,
        Backend = "test backend",
        Model = "test model",
        InputHash = new EvaluationContext([TestEvaluator.ContextFile]).InputHash,
        EvaluatedAt = evaluator.Time.GetUtcNow(),
        Score = TestResults.Result.Score,
        Verdict = TestResults.Result.Verdict,
        Reasons = TestResults.Result.Reasons,
        MissingRequirements = TestResults.Result.MissingRequirements,
        RawResponse = TestResults.Result.RawResponse,
    };

    private static FailedEvaluation FailedFor(long jobId, TestEvaluator evaluator, string error) => new()
    {
        JobId = jobId,
        Backend = "test backend",
        Model = "test model",
        InputHash = new EvaluationContext([TestEvaluator.ContextFile]).InputHash,
        EvaluatedAt = evaluator.Time.GetUtcNow(),
        Error = error,
    };

    // Records compare their lists by reference, so the values are compared one by one.
    private static async Task ShouldBeAsync(Evaluation? savedEvaluation, CompletedEvaluation expectedEvaluation)
    {
        var completedEvaluation = await Assert.That(savedEvaluation).IsTypeOf<CompletedEvaluation>();
        await Assert.That(completedEvaluation).IsEquivalentTo(expectedEvaluation);
    }
}
