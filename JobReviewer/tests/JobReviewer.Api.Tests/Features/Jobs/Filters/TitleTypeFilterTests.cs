using JobReviewer.Api.Tests.Infrastructure;

namespace JobReviewer.Api.Tests.Features.Jobs.Filters;

public class TitleTypeFilterTests
{
    [Test]
    [Arguments(new[] { "QA" }, new long[] { 1, 2 })]
    [Arguments(new[] { "QA", "SDET" }, new long[] { 1, 2, 3 })]
    [Arguments(new[] { "QA", "QA" }, new long[] { 1, 2 })]
    [Arguments(new[] { "Not in the data" }, new long[0])]
    public async Task GetJobs_TitleType_ReturnsJobsWithAnyOfTheTitleTypes(string[] titleTypes, long[] expectedJobIds)
    {
        await using var apiFactory = CreateApiFactory();
        var jobsClient = apiFactory.ClientFor<IJobsApi>();

        var jobs = await jobsClient.GetJobs(titleType: titleTypes);

        jobs.Items.Select(job => job.Id).Should().BeEquivalentTo(expectedJobIds);
        jobs.TotalCount.Should().Be(expectedJobIds.Length);
    }

    [Test]
    [Arguments(new[] { "qa" }, new long[] { 1, 2 })]
    public async Task GetJobs_TitleTypeInDifferentCase_ReturnsMatchingJobs(string[] titleTypes, long[] expectedJobIds)
    {
        await using var apiFactory = CreateApiFactory();
        var jobsClient = apiFactory.ClientFor<IJobsApi>();

        var jobs = await jobsClient.GetJobs(titleType: titleTypes);

        jobs.Items.Select(job => job.Id).Should().BeEquivalentTo(expectedJobIds);
        jobs.TotalCount.Should().Be(expectedJobIds.Length);
    }

    [Test]
    public async Task GetJobs_BlankTitleType_ReturnsAllJobs()
    {
        await using var apiFactory = CreateApiFactory();
        var jobsClient = apiFactory.ClientFor<IJobsApi>();
        var allJobs = await jobsClient.GetJobs();

        var jobs = await jobsClient.GetJobs(titleType: [string.Empty]);

        jobs.Items.Should().Equal(allJobs.Items);
    }

    private static ApiFactory CreateApiFactory() => ApiFactory.Create().WithJobs(
        new JobRow(1) { TitleType = "QA" },
        new JobRow(2) { TitleType = "QA" },
        new JobRow(3) { TitleType = "SDET" },
        new JobRow(4) { TitleType = "Other" });
}
