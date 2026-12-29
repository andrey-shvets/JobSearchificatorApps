using System.Diagnostics;
using JobEvaluator.Tests.Infrastructure;

namespace JobEvaluator.Tests.Evaluating;

public class CancelledRunTraceTests
{
    private string Folder { get; } = Path.Combine(AppContext.BaseDirectory, $"logs-{Guid.NewGuid():N}");

    private FakeJobEvaluator JobEvaluator { get; } = new();

    [After(Test)]
    public void DeleteFolder()
    {
        if (Directory.Exists(Folder))
            Directory.Delete(Folder, recursive: true);
    }

    [Test]
    public async Task RunAsync_Cancelled_MarksPartAndRunAsError()
    {
        await using var evaluator = new TestEvaluator(JobEvaluator, ("LogFiles:Folder", Folder));
        await evaluator.CreateDatabaseAsync(TestJobs.First);
        using var cancellation = new CancellationTokenSource();
        string? traceId = null;

        JobEvaluator.Before(TestJobs.First, () =>
        {
            traceId = Activity.Current?.TraceId.ToHexString();

            return cancellation.CancelAsync();
        });

        evaluator.StartTracing();

        // TUnit has an activity for each test, which would be the parent of the run.
        Activity.Current = null;

        await Assert.That(() => evaluator.RunAsync(cancellation.Token)).Throws<OperationCanceledException>();

        await evaluator.StopAsync();
        var trace = (await FileEntry.ReadAllAsync(Folder, "traces")).Where(entry => entry.TraceId == traceId).ToArray();
        await Assert.That(trace.Select(entry => entry.RenderedMessage)).IsEquivalentTo(["Evaluate job", "Evaluation run"]);
        await Assert.That(trace.Select(entry => entry.Level).Distinct()).IsEquivalentTo(["Error"]);
        await Assert.That(trace.All(entry => entry.Exception is not null)).IsTrue();
    }
}
