using JobCollector.Tests.Infrastructure;
using JobSearch.Data.Jobs;

namespace JobCollector.Tests.Collecting;

public class CollectRunTests
{
    [Test]
    public async Task Run_NoDatabase_CreatesItAndSavesJobs()
    {
        await using var collector = new TestCollector();
        collector.LinkedIn.ShowJobs(TestJobs.First, TestJobs.Second);
        collector.DatabaseExists.Should().BeFalse();

        await collector.RunAsync();

        collector.DatabaseExists.Should().BeTrue();
        await ShouldHaveSavedAsync(collector, TestJobs.First.ExternalId, TestJobs.Second.ExternalId);
    }

    [Test]
    public async Task Run_NewJobs_SavesAllFields()
    {
        await using var collector = new TestCollector();
        var job = TestJobs.First;
        collector.LinkedIn.ShowJobs(job);

        await collector.RunAsync();

        var savedJobs = await collector.GetSavedJobsAsync();
        var savedJob = savedJobs.Should().ContainSingle().Subject;
        savedJob.Should().BeEquivalentTo(new Job
        {
            ExternalId = job.ExternalId,
            Url = FakeLinkedIn.UrlOf(job.ExternalId),
            Title = job.Title,
            Company = job.Company,
            Location = job.Location,
            WorkplaceType = "Unknown",
            Description = job.Description,
            EmploymentType = job.EmploymentType,
            LinkedInMatch = null,
            SearchName = TestCollector.SearchName,
            FetchedAt = collector.Time.GetUtcNow(),
        });

        savedJob.Metadata.Should().Be(new JobMetadata { TitleType = "Software Developer", Salary = null });
    }

    [Test]
    public async Task Run_PageShowsWorkplaceTypeAndSalary_SavesThem()
    {
        await using var collector = new TestCollector();
        collector.LinkedIn.ShowJobs(TestJobs.First with { WorkplaceType = "Remote", Salary = "€70K/yr" });

        await collector.RunAsync();

        var savedJobs = await collector.GetSavedJobsAsync();
        var savedJob = savedJobs.Should().ContainSingle().Subject;
        savedJob.WorkplaceType.Should().Be("Remote");
        savedJob.Metadata.Salary.Should().Be("€70K/yr");
    }

    [Test]
    public async Task Run_JobPageShowsOtherJob_SavesOnlyOthers()
    {
        await using var collector = new TestCollector();
        collector.LinkedIn.ShowJobs(TestJobs.First, TestJobs.Second, TestJobs.Third);
        collector.LinkedIn.Redirect(TestJobs.First, TestJobs.Fourth);

        await collector.RunAsync();

        await ShouldHaveSavedAsync(collector, TestJobs.Second.ExternalId, TestJobs.Third.ExternalId);
    }

    [Test]
    public async Task Run_SomeJobsSeen_OpensOnlyOthers()
    {
        await using var collector = new TestCollector();
        collector.LinkedIn.ShowJobs(TestJobs.Second);
        await collector.RunAsync();
        collector.LinkedIn.ShowJobs(TestJobs.First, TestJobs.Second, TestJobs.Third);

        await collector.RunAsync();

        collector.LinkedIn.OpenedJobs.Should().Equal(TestJobs.First.ExternalId, TestJobs.Third.ExternalId);
        await ShouldHaveSavedAsync(collector, TestJobs.Second.ExternalId, TestJobs.First.ExternalId, TestJobs.Third.ExternalId);
    }

    [Test]
    public async Task Run_SameResultsAgain_OpensNoJobPages()
    {
        await using var collector = new TestCollector();
        collector.LinkedIn.ShowJobs(TestJobs.First, TestJobs.Second);
        await collector.RunAsync();
        collector.LinkedIn.ShowJobs(TestJobs.First, TestJobs.Second);

        await collector.RunAsync();

        collector.LinkedIn.AnyPageOpened.Should().BeTrue();
        collector.LinkedIn.OpenedJobs.Should().BeEmpty();
        await ShouldHaveSavedAsync(collector, TestJobs.First.ExternalId, TestJobs.Second.ExternalId);
    }

    [Test]
    public async Task Run_MoreLinksThanBatchSize_OpensOnlyFirstBatch()
    {
        await using var collector = new TestCollector(("Collecting:BatchSize", "2"));
        collector.LinkedIn.ShowJobs(TestJobs.First, TestJobs.Second, TestJobs.Third);

        await collector.RunAsync();

        collector.LinkedIn.OpenedJobs.Should().Equal(TestJobs.First.ExternalId, TestJobs.Second.ExternalId);
    }

    [Test]
    public async Task Run_SeveralBatches_OpensLinksOfAllBatches()
    {
        await using var collector = new TestCollector(("Collecting:BatchSize", "2"), ("Collecting:MaxBatches", "2"));
        collector.LinkedIn.ShowJobs(TestJobs.First, TestJobs.Second, TestJobs.Third, TestJobs.Fourth, TestJobs.Fifth);

        await collector.RunAsync();

        collector.LinkedIn.OpenedJobs.Should().Equal(
            TestJobs.First.ExternalId, TestJobs.Second.ExternalId, TestJobs.Third.ExternalId, TestJobs.Fourth.ExternalId);
    }

    [Test]
    public async Task Run_FewerLinksThanBatchSize_OpensAll()
    {
        await using var collector = new TestCollector(("Collecting:BatchSize", "3"), ("Collecting:MaxBatches", "2"));
        collector.LinkedIn.ShowJobs(TestJobs.First, TestJobs.Second);

        await collector.RunAsync();

        collector.LinkedIn.OpenedJobs.Should().Equal(TestJobs.First.ExternalId, TestJobs.Second.ExternalId);
    }

    [Test]
    public async Task Run_SeenJobs_CountTowardsBatch()
    {
        await using var collector = new TestCollector(("Collecting:BatchSize", "2"));
        collector.LinkedIn.ShowJobs(TestJobs.First);
        await collector.RunAsync();
        collector.LinkedIn.ShowJobs(TestJobs.First, TestJobs.Second, TestJobs.Third);

        await collector.RunAsync();

        collector.LinkedIn.OpenedJobs.Should().Equal(TestJobs.Second.ExternalId);
    }

    [Test]
    public async Task Run_SeveralJobPages_PausesBetweenThem()
    {
        var minPause = TimeSpan.FromSeconds(5);

        // The test moves the time in steps of one second, so a pause can seem longer by one step.
        var maxPause = TimeSpan.FromSeconds(10 + 1);
        await using var collector = new TestCollector(("Collecting:MinPause", "00:00:05"), ("Collecting:MaxPause", "00:00:10"));
        collector.LinkedIn.ShowJobs(TestJobs.First, TestJobs.Second, TestJobs.Third);

        await RunWhileTimePassesAsync(collector);

        var openingTimes = collector.LinkedIn.OpeningTimes;
        openingTimes.Should().HaveCount(4);
        var pauses = openingTimes.Zip(openingTimes.Skip(1), (previous, next) => next - previous);
        pauses.Should().OnlyContain(pause => pause >= minPause && pause <= maxPause);
    }

    private static async Task RunWhileTimePassesAsync(TestCollector collector)
    {
        const int MaxSteps = 1000;
        var run = collector.RunAsync();

        for (var step = 0; step < MaxSteps && !run.IsCompleted; step++)
        {
            collector.Time.Advance(TimeSpan.FromSeconds(1));
            await Task.Delay(TimeSpan.FromMilliseconds(5));
        }

        run.IsCompleted.Should().BeTrue("the pauses are shorter than the time that passed");
        await run;
    }

    private static async Task ShouldHaveSavedAsync(TestCollector collector, params string[] externalIds)
    {
        var savedJobs = await collector.GetSavedJobsAsync();
        savedJobs.Select(job => job.ExternalId).Should().Equal(externalIds);
    }
}
