using System.Diagnostics;
using JobEvaluator.Evaluating;
using JobEvaluator.Tests.Infrastructure;

namespace JobEvaluator.Tests.Evaluating;

/// <summary>
/// The trace of a run. The trace file also has runs of tests that run at the same time, so each test finds its own trace by the ID.
/// </summary>
public class EvaluationRunTraceTests
{
    private const string Run = "Evaluation run";

    private const string JobPart = "Evaluate job";

    private string Folder { get; } = Path.Combine(AppContext.BaseDirectory, $"logs-{Guid.NewGuid():N}");

    private FakeJobEvaluator JobEvaluator { get; } = new();

    [After(Test)]
    public void DeleteFolder()
    {
        if (Directory.Exists(Folder))
            Directory.Delete(Folder, recursive: true);
    }

    [Test]
    public async Task RunAsync_WaitingJobs_WritesOneTraceWithPartForEachJob()
    {
        await using var evaluator = NewTracedEvaluator();
        var jobIds = await evaluator.CreateDatabaseAsync(TestJobs.First, TestJobs.Second);
        string? traceId = null;

        JobEvaluator.Before(TestJobs.First, () =>
        {
            traceId = CurrentTraceId();

            return Task.CompletedTask;
        });

        await evaluator.RunAsync();

        var trace = await StopAndReadTraceAsync(evaluator, traceId);
        var run = trace.Single(entry => entry.RenderedMessage == Run);
        var jobParts = trace.Where(entry => entry.RenderedMessage == JobPart).ToArray();
        await Assert.That(trace).Count().IsEqualTo(3);
        await Assert.That(run.ParentSpanId).IsNull();
        await Assert.That(jobParts.Select(part => part.Properties["JobId"].GetInt64())).IsEquivalentTo(jobIds);
        await Assert.That(jobParts.Select(part => part.ParentSpanId).Distinct()).IsEquivalentTo([run.SpanId]);
        await Assert.That(trace.Select(entry => entry.Level).Distinct()).IsEquivalentTo(["Information"]);
    }

    [Test]
    public async Task RunAsync_OneJobFails_MarksOnlyItsPartAsError()
    {
        await using var evaluator = NewTracedEvaluator();
        var jobIds = await evaluator.CreateDatabaseAsync(TestJobs.First, TestJobs.Second);
        string? traceId = null;

        JobEvaluator.Before(TestJobs.First, () =>
        {
            traceId = CurrentTraceId();

            return Task.CompletedTask;
        });

        JobEvaluator.Fail(TestJobs.Second, new InvalidOperationException("No answer from the model."));

        await evaluator.RunAsync();

        var trace = await StopAndReadTraceAsync(evaluator, traceId);
        var error = trace.Single(entry => entry.Level == "Error");
        await Assert.That(trace).Count().IsEqualTo(3);
        await Assert.That(error.RenderedMessage).IsEqualTo(JobPart);
        await Assert.That(error.Properties["JobId"].GetInt64()).IsEqualTo(jobIds[1]);
        await Assert.That(error.Exception!).Contains("No answer from the model.");
    }

    [Test]
    public async Task RunAsync_SavingFails_MarksPartAndRunAsError()
    {
        await using var evaluator = NewTracedEvaluator();
        await evaluator.CreateDatabaseAsync(TestJobs.First);
        string? traceId = null;

        JobEvaluator.Before(TestJobs.First, () =>
        {
            traceId = CurrentTraceId();

            // The file is no database anymore, so the evaluation cannot be saved.
            return evaluator.CreateDatabaseFileAsync(new string('x', 5000));
        });

        await Assert.That(() => evaluator.RunAsync()).Throws<RunStoppedException>();

        var trace = await StopAndReadTraceAsync(evaluator, traceId);
        await Assert.That(trace.Select(entry => entry.RenderedMessage)).IsEquivalentTo([JobPart, Run]);
        await Assert.That(trace.Select(entry => entry.Level).Distinct()).IsEquivalentTo(["Error"]);
        await Assert.That(trace.All(entry => entry.Exception is not null)).IsTrue();
    }

    [Test]
    public async Task RunAsync_RunStopped_MarksTraceAsError()
    {
        await using var evaluatorWithoutDatabase = NewTracedEvaluator();

        var exception = await Assert.That(() => evaluatorWithoutDatabase.RunAsync()).Throws<RunStoppedException>();

        // The reason has the unique path of the database.
        await evaluatorWithoutDatabase.StopAsync();
        var traces = await FileEntry.ReadAllAsync(Folder, "traces");
        var run = traces.Single(entry => entry.Exception?.Contains(exception!.Message, StringComparison.Ordinal) == true);
        await Assert.That(run.RenderedMessage).IsEqualTo(Run);
        await Assert.That(run.Level).IsEqualTo("Error");
    }

    private static string? CurrentTraceId() => Activity.Current?.TraceId.ToHexString();

    private TestEvaluator NewTracedEvaluator()
    {
        var evaluator = new TestEvaluator(JobEvaluator, ("LogFiles:Folder", Folder));
        evaluator.StartTracing();

        // TUnit has an activity for each test, which would be the parent of the run.
        Activity.Current = null;

        return evaluator;
    }

    private async Task<FileEntry[]> StopAndReadTraceAsync(TestEvaluator evaluator, string? traceId)
    {
        await evaluator.StopAsync();
        var traces = await FileEntry.ReadAllAsync(Folder, "traces");

        return [.. traces.Where(entry => entry.TraceId == traceId)];
    }
}
