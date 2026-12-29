using System.Diagnostics;
using JobSearch.Logging.Tests.Infrastructure;
using Microsoft.Extensions.Logging;

namespace JobSearch.Logging.Tests;

/// <summary>
/// What an app with the shared tracing writes to its trace file. The file also has activities of tests that run at the same time, so each test names its
/// activity after its app, which has a unique name.
/// </summary>
public partial class TracingExtensionsTests
{
    private const string TraceFiles = "traces";

    private static ActivitySource Source { get; } = new("JobSearch.Logging.Tests");

    [Test]
    public async Task StartTracing_FinishedActivity_IsWrittenAsJsonToDailyTraceFile()
    {
        await using var app = new TestApp();
        app.StartTracing();
        var today = DateTime.Today;
        var startedAt = DateTimeOffset.UtcNow;

        var traceId = RunActivity(app);

        await Assert.That(app.FileNamesIn(app.OwnFolder)).IsEquivalentTo([app.FileNameOf(today, TraceFiles)]);
        var trace = (await app.StopAndReadTracesAsync()).Single(entry => entry.RenderedMessage == app.Name);
        await Assert.That(trace.TraceId).IsEqualTo(traceId);
        await Assert.That(trace.Level).IsEqualTo("Information");
        await Assert.That(trace.Properties["JobId"].GetInt32()).IsEqualTo(7);
        await Assert.That(trace.Properties["SpanStartTimestamp"].GetDateTimeOffset()).IsGreaterThanOrEqualTo(startedAt).And.IsLessThanOrEqualTo(trace.Timestamp);
    }

    [Test]
    public async Task StartTracing_LogMessageAndActivity_AreWrittenToSeparateFiles()
    {
        await using var app = new TestApp();
        app.StartTracing();

        LogJobSaved(app.Logger, "Senior SDET");
        RunActivity(app);

        var traces = await app.StopAndReadTracesAsync();
        var logs = await app.StopAndReadEntriesAsync();
        await Assert.That(logs).Count().IsEqualTo(1);
        await Assert.That(logs[0].RenderedMessage).Contains("Senior SDET");
        await Assert.That(traces.Count(entry => entry.RenderedMessage == app.Name)).IsEqualTo(1);
        await Assert.That(traces.Any(entry => entry.RenderedMessage.Contains("Senior SDET", StringComparison.Ordinal))).IsFalse();
        await Assert.That(TestContext.Current!.GetStandardOutput()).DoesNotContain(app.Name);
    }

    [Test]
    public async Task Log_MessageInsideActivity_HoldsTraceId()
    {
        await using var app = new TestApp();
        app.StartTracing();

        using (Source.StartActivity(app.Name))
            LogJobSaved(app.Logger, "Senior SDET");

        var trace = (await app.StopAndReadTracesAsync()).Single(entry => entry.RenderedMessage == app.Name);
        var log = (await app.StopAndReadEntriesAsync()).Single();
        await Assert.That(trace.TraceId).IsNotNull();
        await Assert.That(log.TraceId).IsEqualTo(trace.TraceId);
        await Assert.That(log.SpanId).IsEqualTo(trace.SpanId);
    }

    [Test]
    public async Task StartTracing_MoreThanFourteenFiles_KeepsNewestTraceFiles()
    {
        const int KeptFiles = 14;
        await using var app = new TestApp();
        var today = DateTime.Today;
        var oldLogFile = Path.Combine(app.OwnFolder, app.FileNameOf(today.AddDays(-KeptFiles - 5)));
        Directory.CreateDirectory(app.OwnFolder);
        await File.WriteAllTextAsync(oldLogFile, string.Empty);

        for (var age = 1; age <= KeptFiles + 2; age++)
            await File.WriteAllTextAsync(Path.Combine(app.OwnFolder, app.FileNameOf(today.AddDays(-age), TraceFiles)), string.Empty);

        app.StartTracing();
        RunActivity(app);

        var newestFiles = Enumerable.Range(0, KeptFiles).Select(age => app.FileNameOf(today.AddDays(-age), TraceFiles));
        await Assert.That(app.FileNamesIn(app.OwnFolder)).IsEquivalentTo([.. newestFiles, Path.GetFileName(oldLogFile)]);
    }

    [Test]
    public async Task StartTracing_EmptyFolder_WritesNoFile()
    {
        await using var app = new TestApp((TestApp.FolderSetting, string.Empty));

        app.StartTracing();
        RunActivity(app);

        await Assert.That(app.FileNamesIn(TestApp.DefaultFolder)).IsEmpty();
        await Assert.That(app.FileNamesIn(AppContext.BaseDirectory)).IsEmpty();
    }

    [Test]
    public async Task StartTracing_LogLevelWarning_StillWritesActivities()
    {
        await using var app = new TestApp(("Serilog:MinimumLevel:Default", "Warning"));
        app.StartTracing();

        RunActivity(app);

        var traces = await app.StopAndReadTracesAsync();
        await Assert.That(traces.Count(entry => entry.RenderedMessage == app.Name)).IsEqualTo(1);
    }

    // Not in parallel: the listener also gets activities of other tests, and the problem would appear in their output.
    [Test]
    [NotInParallel]
    public async Task StartTracing_FolderNotWritable_AppKeepsWorking()
    {
        var blockedFolder = Path.Combine(AppContext.BaseDirectory, $"blocked-{Guid.NewGuid():N}");

        // A file with the name of the folder: the folder cannot be created.
        await File.WriteAllTextAsync(blockedFolder, string.Empty);

        try
        {
            await using var app = new TestApp((TestApp.FolderSetting, blockedFolder));

            app.StartTracing();
            RunActivity(app);
            var problemsOfTracing = TestContext.Current!.GetErrorOutput();
            LogJobSaved(app.Logger, "Senior SDET");

            await Assert.That(problemsOfTracing).Contains(Path.GetFileName(blockedFolder));
            await Assert.That(TestContext.Current.GetStandardOutput()).Contains("Senior SDET");
        }
        finally
        {
            File.Delete(blockedFolder);
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Saved: {Title}.")]
    private static partial void LogJobSaved(ILogger logger, string title);

    /// <summary>
    /// Starts and finishes an activity with the name of <paramref name="app"/>. Returns its trace ID, or null when nothing listens.
    /// </summary>
    private static string? RunActivity(TestApp app)
    {
        using var activity = Source.StartActivity(app.Name);
        activity?.SetTag("JobId", 7);

        return activity?.TraceId.ToHexString();
    }
}
