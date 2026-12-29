using System.Text.Json;
using JobReviewer.Api.Tests.Features.Jobs;
using JobReviewer.Api.Tests.Infrastructure;

namespace JobReviewer.Api.Tests.Logging;

/// <summary>
/// The trace file of the API. It also has requests of tests that run at the same time, so each test uses unique job IDs.
/// </summary>
public class TracingTests
{
    private const string TraceParent = "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-01";

    private string Folder { get; } = Path.Combine(AppContext.BaseDirectory, $"logs-{Guid.NewGuid():N}");

    [After(Test)]
    public void DeleteFolder()
    {
        if (Directory.Exists(Folder))
            Directory.Delete(Folder, recursive: true);
    }

    [Test]
    public async Task GetJob_SeveralRequests_WritesOneTraceForEach()
    {
        var savedJobId = NewJobId();
        var unknownJobId = NewJobId();

        await using (var apiFactory = ApiFactory.Create().WithJobs(new JobRow(savedJobId)).WithConfiguration("LogFiles:Folder", Folder))
        {
            var jobsClient = apiFactory.ClientFor<IJobsApi>();
            using var savedJobResponse = await jobsClient.GetJobWithTraceParent(savedJobId, TraceParent);
            using var unknownJobResponse = await jobsClient.GetJobWithTraceParent(unknownJobId, TraceParent);
            await WaitForTraceAsync(savedJobId);
            await WaitForTraceAsync(unknownJobId);
        }

        var traces = await ReadEntriesAsync("traces");
        var savedJobTrace = traces.Single(trace => RequestPathOf(trace) == PathOf(savedJobId));
        var unknownJobTrace = traces.Single(trace => RequestPathOf(trace) == PathOf(unknownJobId));
        await Assert.That(savedJobTrace.GetProperty("RenderedMessage").GetString()).IsEqualTo($"HTTP GET {PathOf(savedJobId)}");
        await Assert.That(savedJobTrace.GetProperty("Properties").GetProperty("StatusCode").GetInt32()).IsEqualTo(200);
        await Assert.That(unknownJobTrace.GetProperty("Properties").GetProperty("StatusCode").GetInt32()).IsEqualTo(404);
        await Assert.That(TraceIdOf(savedJobTrace)).IsNotEqualTo(TraceIdOf(unknownJobTrace));

        var logs = await ReadEntriesAsync("logs");
        await Assert.That(logs).IsNotEmpty();
        await Assert.That(logs.Any(log => log.GetProperty("Properties").TryGetProperty("SpanStartTimestamp", out _))).IsFalse();
    }

    [Test]
    public async Task GetJob_LogMessageOfRequest_HoldsTraceIdOfRequest()
    {
        var jobId = NewJobId();

        var apiFactoryWithRequestLogs = ApiFactory.Create()
            .WithJobs(new JobRow(jobId))
            .WithConfiguration("LogFiles:Folder", Folder)
            .WithConfiguration("Serilog:MinimumLevel:Override:Microsoft.AspNetCore", "Information");

        await using (apiFactoryWithRequestLogs)
        {
            var jobsClient = apiFactoryWithRequestLogs.ClientFor<IJobsApi>();
            using var response = await jobsClient.GetJobWithTraceParent(jobId, TraceParent);
            await WaitForTraceAsync(jobId);
        }

        var trace = (await ReadEntriesAsync("traces")).Single(entry => RequestPathOf(entry) == PathOf(jobId));
        var logsOfRequest = (await ReadEntriesAsync("logs")).Where(entry => RequestPathOf(entry) == PathOf(jobId)).ToArray();
        await Assert.That(logsOfRequest).IsNotEmpty();
        await Assert.That(logsOfRequest.Select(TraceIdOf).Distinct()).IsEquivalentTo([TraceIdOf(trace)]);
    }

    private static long NewJobId() => Random.Shared.NextInt64(1_000_000, 1_000_000_000_000);

    private static string PathOf(long jobId) => $"/api/jobs/{jobId}";

    private static string? RequestPathOf(JsonElement entry) =>
        entry.GetProperty("Properties").TryGetProperty("RequestPath", out var path) ? path.GetString() : null;

    private static string? TraceIdOf(JsonElement entry) => entry.TryGetProperty("TraceId", out var traceId) ? traceId.GetString() : null;

    /// <summary>
    /// A request finishes, and writes its trace, shortly after the client has the response. Stopping the API before that loses the trace.
    /// </summary>
    private async Task WaitForTraceAsync(long jobId)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));

        while (!(await ReadLinesAsync("traces")).Any(line => line.Contains(PathOf(jobId), StringComparison.Ordinal)))
            await Task.Delay(TimeSpan.FromMilliseconds(20), timeout.Token);
    }

    /// <summary>
    /// Reads the file also while the API writes to it. Without a file, there are no lines.
    /// </summary>
    private async Task<string[]> ReadLinesAsync(string content)
    {
        var filePath = Directory.GetFiles(Folder, $"JobReviewer.Api-{content}-*.json").SingleOrDefault();

        if (filePath is null)
            return [];

        await using var file = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var reader = new StreamReader(file);

        return (await reader.ReadToEndAsync()).Split('\n', StringSplitOptions.RemoveEmptyEntries);
    }

    private async Task<JsonElement[]> ReadEntriesAsync(string content)
    {
        var lines = await ReadLinesAsync(content);

        return [.. lines.Select(line => JsonSerializer.Deserialize<JsonElement>(line))];
    }
}
