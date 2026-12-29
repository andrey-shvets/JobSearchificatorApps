using JobCollector.Collecting;
using JobCollector.Tests.Infrastructure;

namespace JobCollector.Tests.Collecting;

public class CollectRunStopTests
{
    [Test]
    public async Task Run_JobPageFails_KeepsSavedJobsAndOpensNoMorePages()
    {
        await using var collector = new TestCollector();
        collector.LinkedIn.ShowJobs(TestJobs.First, TestJobs.Second, TestJobs.Third);
        collector.LinkedIn.Break(TestJobs.Second);

        var run = collector.RunAsync;

        await run.Should().ThrowAsync<RunStoppedException>();
        collector.LinkedIn.OpenedJobs.Should().Equal(TestJobs.First.ExternalId, TestJobs.Second.ExternalId);
        var savedJobs = await collector.GetSavedJobsAsync();
        savedJobs.Select(job => job.ExternalId).Should().Equal(TestJobs.First.ExternalId);
    }

    [Test]
    public async Task Run_NewerDatabaseVersion_StopsBeforeOpeningPages()
    {
        await using var collector = new TestCollector();
        collector.LinkedIn.ShowJobs(TestJobs.First);
        await collector.CreateNewerDatabaseAsync();

        var run = collector.RunAsync;

        await run.Should().ThrowAsync<RunStoppedException>().WithMessage("*version*");
        collector.LinkedIn.AnyPageOpened.Should().BeFalse();
    }

    [Test]
    public Task Run_NoConnectionString_Stops() => ShouldStopBecauseOfAsync("ConnectionStrings:Default", string.Empty);

    [Test]
    public Task Run_NoSearchLink_Stops() => ShouldStopBecauseOfAsync("Search:Link", string.Empty);

    [Test]
    public Task Run_NoSearchName_Stops() => ShouldStopBecauseOfAsync("Search:Name", string.Empty);

    [Test]
    [Arguments("Collecting:BatchSize", "0")]
    [Arguments("Collecting:MaxBatches", "0")]
    [Arguments("Collecting:BatchSize", "-1")]
    [Arguments("Collecting:MaxBatches", "-1")]
    public Task Run_LimitBelowOne_Stops(string settingKey, string value) => ShouldStopBecauseOfAsync(settingKey, value);

    [Test]
    public Task Run_MaxPauseBelowMinPause_Stops() => ShouldStopBecauseOfAsync("Collecting:MaxPause", "-00:00:01");

    [Test]
    public Task Run_NegativeMinPause_Stops() => ShouldStopBecauseOfAsync("Collecting:MinPause", "-00:00:01");

    [Test]
    [Arguments("Collecting:BatchSize")]
    [Arguments("Collecting:MinPause")]
    [Arguments("Browser:Headless")]
    public Task Run_SettingOfWrongType_Stops(string settingKey) => ShouldStopBecauseOfAsync(settingKey, "abc");

    [Test]
    [Arguments("TitleTypeRules:0:TitleType", "")]
    [Arguments("TitleTypeRules:0:Pattern", "")]
    [Arguments("TitleTypeRules:0:Pattern", "(")]
    public Task Run_InvalidTitleTypeRule_Stops(string settingKey, string value) => ShouldStopBecauseOfAsync(settingKey, value);

    [Test]
    [Arguments("JobSearch.db")]
    [Arguments("Data Source=missing-folder/JobSearch.db")]
    public Task Run_DatabaseCannotBeOpened_Stops(string connectionString) => ShouldStopBecauseOfAsync("ConnectionStrings:Default", connectionString);

    private static async Task ShouldStopBecauseOfAsync(string settingKey, string value)
    {
        await using var collector = new TestCollector((settingKey, value));
        collector.LinkedIn.ShowJobs(TestJobs.First);

        var run = collector.RunAsync;

        await run.Should().ThrowAsync<RunStoppedException>().WithMessage($"*{settingKey}*");
        collector.LinkedIn.AnyPageOpened.Should().BeFalse();
        collector.DatabaseExists.Should().BeFalse();
    }
}
