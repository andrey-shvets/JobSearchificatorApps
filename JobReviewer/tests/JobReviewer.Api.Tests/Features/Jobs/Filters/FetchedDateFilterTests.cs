using System.Net;
using JobReviewer.Api.Tests.Infrastructure;
using RestEase;

namespace JobReviewer.Api.Tests.Features.Jobs.Filters;

public class FetchedDateFilterTests
{
    private const string FirstDay = "2026-12-10";

    private const string SecondDay = "2026-12-11";

    private static DateTimeOffset FirstDayStart { get; } = new(2026, 12, 10, 0, 0, 0, TimeSpan.Zero);

    [Test]
    [Arguments(FirstDay, null, new long[] { 2, 3, 4 })]
    [Arguments(null, SecondDay, new long[] { 1, 2, 3 })]
    [Arguments(FirstDay, SecondDay, new long[] { 2, 3 })]
    [Arguments(FirstDay, FirstDay, new long[] { 2 })]
    public async Task GetJobs_FetchedDates_ReturnsJobsOfTheseDaysInclusive(string? fetchedFrom, string? fetchedTo, long[] expectedJobIds)
    {
        await using var apiFactory = CreateApiFactory();
        var jobsClient = apiFactory.ClientFor<IJobsApi>();

        var jobs = await jobsClient.GetJobs(fetchedFrom: fetchedFrom, fetchedTo: fetchedTo);

        jobs.Items.Select(job => job.Id).Should().BeEquivalentTo(expectedJobIds);
        jobs.TotalCount.Should().Be(expectedJobIds.Length);
    }

    [Test]
    [Arguments("", null)]
    [Arguments(null, "")]
    public async Task GetJobs_BlankFetchedDates_ReturnsAllJobs(string? fetchedFrom, string? fetchedTo)
    {
        await using var apiFactory = CreateApiFactory();
        var jobsClient = apiFactory.ClientFor<IJobsApi>();
        var allJobs = await jobsClient.GetJobs();

        var jobs = await jobsClient.GetJobs(fetchedFrom: fetchedFrom, fetchedTo: fetchedTo);

        jobs.Items.Should().Equal(allJobs.Items);
    }

    [Test]
    [Arguments("not-a-date", null)]
    [Arguments(null, "not-a-date")]
    public async Task GetJobs_MalformedFetchedDate_ReturnsBadRequest(string? fetchedFrom, string? fetchedTo)
    {
        await using var apiFactory = CreateApiFactory();
        var jobsClient = apiFactory.ClientFor<IJobsApi>();

        var getJobs = () => jobsClient.GetJobs(fetchedFrom: fetchedFrom, fetchedTo: fetchedTo);

        var exception = await getJobs.Should().ThrowAsync<ApiException>();
        exception.Which.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task GetJobs_FetchedFromLaterThanFetchedTo_ReturnsBadRequest()
    {
        await using var apiFactory = CreateApiFactory();
        var jobsClient = apiFactory.ClientFor<IJobsApi>();

        var getJobs = () => jobsClient.GetJobs(fetchedFrom: SecondDay, fetchedTo: FirstDay);

        var exception = await getJobs.Should().ThrowAsync<ApiException>();
        exception.Which.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    // Job 1 is fetched one second before the first day, job 4 right after the second day ends.
    private static ApiFactory CreateApiFactory() => ApiFactory.Create().WithJobs(
        new JobRow(1) { FetchedAt = FirstDayStart.AddSeconds(-1) },
        new JobRow(2) { FetchedAt = FirstDayStart },
        new JobRow(3) { FetchedAt = FirstDayStart.AddDays(2).AddSeconds(-1) },
        new JobRow(4) { FetchedAt = FirstDayStart.AddDays(2) });
}
