using System.Reflection;
using JobCollector.Collecting;
using JobCollector.Tests.Infrastructure;
using Microsoft.Extensions.Logging;

namespace JobCollector.Tests.Collecting;

public class CollectRunLogTests
{
    private const string EndOfRun = "The run finished";

    [Test]
    public async Task Run_NewJobs_LogsStartWithVersionFirst()
    {
        await using var collector = new TestCollector();
        collector.LinkedIn.ShowJobs(TestJobs.First);
        var versionWithCommit = typeof(CollectRun).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion;
        var version = versionWithCommit.Split('+')[0];

        await collector.RunAsync();

        await Assert.That(collector.Log.GetSnapshot()[0].Message).IsEqualTo($"JobCollector {version} started.");
    }

    [Test]
    public async Task Run_NewJobs_LogsNumberOfSavedJobs()
    {
        await using var collector = new TestCollector(("Collecting:BatchSize", "2"), ("Collecting:MaxBatches", "2"));
        collector.LinkedIn.ShowJobs(TestJobs.First, TestJobs.Second, TestJobs.Third);
        collector.LinkedIn.Redirect(TestJobs.Second, TestJobs.Fourth);

        await collector.RunAsync();

        await Assert.That(collector.Log.LatestRecord.Message).IsEqualTo($"{EndOfRun}: 2 jobs saved.");
        await Assert.That(collector.Log.LatestRecord.Level).IsEqualTo(LogLevel.Information);
    }

    [Test]
    public async Task Run_JobPageFails_LogsReasonAsErrorAndNoEnd()
    {
        await using var collector = new TestCollector();
        collector.LinkedIn.ShowJobs(TestJobs.First);
        collector.LinkedIn.Break(TestJobs.First);

        var exception = await Assert.That(collector.RunAsync).Throws<RunStoppedException>();

        var records = collector.Log.GetSnapshot();
        var errors = records.Where(record => record.Level == LogLevel.Error).ToArray();
        await Assert.That(errors).Count().IsEqualTo(1);
        await Assert.That(errors[0].Message).IsEqualTo($"The run stopped. {exception!.Message}");
        await Assert.That(records.Any(record => record.Message.StartsWith(EndOfRun, StringComparison.Ordinal))).IsFalse();
    }

    [Test]
    [Arguments(FakeLinkedIn.SearchLink)]
    [Arguments("https://www.linkedin.com/jobs/view/4012345679/")]
    public async Task Run_DatabaseLostDuringRun_StopsAndLogsReasonAsError(string openedLink)
    {
        await using var collector = new TestCollector();
        collector.LinkedIn.ShowJobs(TestJobs.First with { ExternalId = "4012345679" });
        collector.LinkedIn.WhenOpened(openedLink, collector.DeleteDatabase);

        var exception = await Assert.That(collector.RunAsync).Throws<RunStoppedException>();

        await Assert.That(exception!.Message).Contains("'ConnectionStrings:Default' cannot be used");
        var error = collector.Log.GetSnapshot().Single(record => record.Level == LogLevel.Error);
        await Assert.That(error.Message).IsEqualTo($"The run stopped. {exception.Message}");
        await Assert.That(error.Exception).IsNull();
    }

    [Test]
    public async Task Run_UnexpectedError_LogsItAsError()
    {
        await using var collector = new TestCollector();
        var unexpectedError = new InvalidOperationException("Unexpected.");
        collector.LinkedIn.WhenOpened(FakeLinkedIn.SearchLink, () => throw unexpectedError);

        await Assert.That(collector.RunAsync).Throws<InvalidOperationException>();

        var error = collector.Log.GetSnapshot().Single(record => record.Level == LogLevel.Error);
        await Assert.That(error.Message).IsEqualTo("The run stopped. Unexpected.");
        await Assert.That(error.Exception).IsSameReferenceAs(unexpectedError);
    }
}
