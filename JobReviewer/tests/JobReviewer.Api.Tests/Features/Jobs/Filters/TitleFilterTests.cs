using JobReviewer.Api.Tests.Infrastructure;

namespace JobReviewer.Api.Tests.Features.Jobs.Filters;

public class TitleFilterTests
{
    [Test]
    [Arguments("Senior", new long[] { 1, 2 })]
    [Arguments("QA Eng", new long[] { 1, 2 })]
    [Arguments("Not in the data", new long[0])]
    public async Task GetJobs_Title_ReturnsJobsWithTitleContainingIt(string title, long[] expectedJobIds)
    {
        await using var apiFactory = CreateApiFactory();
        var jobsClient = apiFactory.ClientFor<IJobsApi>();

        var jobs = await jobsClient.GetJobs(title: title);

        jobs.Items.Select(job => job.Id).Should().BeEquivalentTo(expectedJobIds);
        jobs.TotalCount.Should().Be(expectedJobIds.Length);
    }

    [Test]
    [Arguments("sENIOR", new long[] { 1, 2 })]
    public async Task GetJobs_TitleInDifferentCase_ReturnsMatchingJobs(string title, long[] expectedJobIds)
    {
        await using var apiFactory = CreateApiFactory();
        var jobsClient = apiFactory.ClientFor<IJobsApi>();

        var jobs = await jobsClient.GetJobs(title: title);

        jobs.Items.Select(job => job.Id).Should().BeEquivalentTo(expectedJobIds);
        jobs.TotalCount.Should().Be(expectedJobIds.Length);
    }

    [Test]
    [Arguments("%", new long[] { 3 })]
    [Arguments("_", new long[] { 4 })]
    public async Task GetJobs_TitleWithWildcardCharacter_MatchesItLiterally(string title, long[] expectedJobIds)
    {
        await using var apiFactory = CreateApiFactory();
        var jobsClient = apiFactory.ClientFor<IJobsApi>();

        var jobs = await jobsClient.GetJobs(title: title);

        jobs.Items.Select(job => job.Id).Should().BeEquivalentTo(expectedJobIds);
        jobs.TotalCount.Should().Be(expectedJobIds.Length);
    }

    [Test]
    [Arguments("")]
    [Arguments("   ")]
    public async Task GetJobs_BlankTitle_ReturnsAllJobs(string blankTitle)
    {
        await using var apiFactory = CreateApiFactory();
        var jobsClient = apiFactory.ClientFor<IJobsApi>();
        var allJobs = await jobsClient.GetJobs();

        var jobs = await jobsClient.GetJobs(title: blankTitle);

        jobs.Items.Should().Equal(allJobs.Items);
    }

    private static ApiFactory CreateApiFactory() => ApiFactory.Create().WithJobs(
        new JobRow(1) { Title = "Senior QA Engineer" },
        new JobRow(2) { Title = "QA Engineer (Senior)" },
        new JobRow(3) { Title = "Developer, 100% remote" },
        new JobRow(4) { Title = "Developer_Backend" });
}
