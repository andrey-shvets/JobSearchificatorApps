using JobReviewer.Api.Tests.Infrastructure;

namespace JobReviewer.Api.Tests.Features.Jobs.Filters;

public class WorkplaceTypeFilterTests
{
    [Test]
    [Arguments(new[] { "Remote" }, new long[] { 1, 2 })]
    [Arguments(new[] { "Remote", "Hybrid" }, new long[] { 1, 2, 3 })]
    [Arguments(new[] { "Remote", "Remote" }, new long[] { 1, 2 })]
    [Arguments(new[] { "Not in the data" }, new long[0])]
    public async Task GetJobs_WorkplaceType_ReturnsJobsWithAnyOfTheWorkplaceTypes(string[] workplaceTypes, long[] expectedJobIds)
    {
        await using var apiFactory = CreateApiFactory();
        var jobsClient = apiFactory.ClientFor<IJobsApi>();

        var jobs = await jobsClient.GetJobs(workplaceType: workplaceTypes);

        jobs.Items.Select(job => job.Id).Should().BeEquivalentTo(expectedJobIds);
        jobs.TotalCount.Should().Be(expectedJobIds.Length);
    }

    [Test]
    [Arguments(new[] { "remote" }, new long[] { 1, 2 })]
    public async Task GetJobs_WorkplaceTypeInDifferentCase_ReturnsMatchingJobs(string[] workplaceTypes, long[] expectedJobIds)
    {
        await using var apiFactory = CreateApiFactory();
        var jobsClient = apiFactory.ClientFor<IJobsApi>();

        var jobs = await jobsClient.GetJobs(workplaceType: workplaceTypes);

        jobs.Items.Select(job => job.Id).Should().BeEquivalentTo(expectedJobIds);
        jobs.TotalCount.Should().Be(expectedJobIds.Length);
    }

    [Test]
    public async Task GetJobs_BlankWorkplaceType_ReturnsAllJobs()
    {
        await using var apiFactory = CreateApiFactory();
        var jobsClient = apiFactory.ClientFor<IJobsApi>();
        var allJobs = await jobsClient.GetJobs();

        var jobs = await jobsClient.GetJobs(workplaceType: [string.Empty]);

        jobs.Items.Should().Equal(allJobs.Items);
    }

    private static ApiFactory CreateApiFactory() => ApiFactory.Create().WithJobs(
        new JobRow(1) { WorkplaceType = "Remote" },
        new JobRow(2) { WorkplaceType = "Remote" },
        new JobRow(3) { WorkplaceType = "Hybrid" },
        new JobRow(4) { WorkplaceType = "On-site" });
}
