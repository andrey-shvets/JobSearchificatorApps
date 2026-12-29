using System.Reflection;
using JobEvaluator.Tests.Infrastructure;

namespace JobEvaluator.Tests;

/// <summary>
/// The trace file of the console app, started in the test process through its entry point.
/// </summary>
public class ProgramTraceTests
{
    private string Folder { get; } = Path.Combine(AppContext.BaseDirectory, $"logs-{Guid.NewGuid():N}");

    [After(Test)]
    public void DeleteFolder()
    {
        if (Directory.Exists(Folder))
            Directory.Delete(Folder, recursive: true);
    }

    [Test]
    public async Task Main_LogFolderConfigured_WritesTraceFileWithIdOfLogMessages()
    {
        await using var evaluator = new TestEvaluator(settings: ("LogFiles:Folder", Folder));
        await evaluator.CreateDatabaseAsync(TestJobs.First);
        var entryPoint = System.Reflection.Assembly.Load("JobEvaluator.Console").EntryPoint!;

        // The entry point blocks until the run ends.
        await Task.Run(() => entryPoint.Invoke(null, BindingFlags.DoNotWrapExceptions, null, [evaluator.Arguments], null));

        var logs = await FileEntry.ReadAllAsync(Folder, "logs");
        var traces = await FileEntry.ReadAllAsync(Folder, "traces");
        var finishMessage = logs.Single(entry => entry.RenderedMessage.StartsWith("The run finished", StringComparison.Ordinal));
        await Assert.That(finishMessage.TraceId).IsNotNull();
        await Assert.That(traces.Count(entry => entry.RenderedMessage == "Evaluation run" && entry.TraceId == finishMessage.TraceId)).IsEqualTo(1);
    }
}
