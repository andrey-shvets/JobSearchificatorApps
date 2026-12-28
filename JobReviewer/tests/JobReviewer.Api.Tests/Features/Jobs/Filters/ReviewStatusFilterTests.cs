using System.Net;
using JobReviewer.Api.Features.Review;
using JobReviewer.Api.Tests.Infrastructure;
using JobSearch.Data.Review;
using RestEase;

namespace JobReviewer.Api.Tests.Features.Jobs.Filters;

public class ReviewStatusFilterTests
{
    private const string SkipReason = "Salary too low";

    [Test]
    [Arguments(new[] { "applied" }, new long[] { 1 })]
    [Arguments(new[] { "shortlisted" }, new long[] { 5 })]
    [Arguments(new[] { "applied", "skipped" }, new long[] { 1, 2 })]
    [Arguments(new[] { "applied", "applied" }, new long[] { 1 })]
    public async Task GetJobs_ReviewStatus_ReturnsJobsWithAnyOfTheStatuses(string[] reviewStatuses, long[] expectedJobIds)
    {
        await using var apiFactory = CreateApiFactory();
        var jobsClient = apiFactory.ClientFor<IJobsApi>();
        await SaveReviews(jobsClient);

        var jobs = await jobsClient.GetJobs(reviewStatus: reviewStatuses);

        jobs.Items.Select(job => job.Id).Should().BeEquivalentTo(expectedJobIds);
        jobs.TotalCount.Should().Be(expectedJobIds.Length);
    }

    [Test]
    [Arguments(new[] { "new" }, new long[] { 3, 4 })]
    public async Task GetJobs_ReviewStatusNew_ReturnsJobsWithoutReviewAndWithNewReview(string[] reviewStatuses, long[] expectedJobIds)
    {
        await using var apiFactory = CreateApiFactory();
        var jobsClient = apiFactory.ClientFor<IJobsApi>();
        await SaveReviews(jobsClient);

        var jobs = await jobsClient.GetJobs(reviewStatus: reviewStatuses);

        jobs.Items.Select(job => job.Id).Should().BeEquivalentTo(expectedJobIds);
        jobs.TotalCount.Should().Be(expectedJobIds.Length);
    }

    [Test]
    [Arguments(new[] { "APPLIED" }, new long[] { 1 })]
    public async Task GetJobs_ReviewStatusInDifferentCase_ReturnsMatchingJobs(string[] reviewStatuses, long[] expectedJobIds)
    {
        await using var apiFactory = CreateApiFactory();
        var jobsClient = apiFactory.ClientFor<IJobsApi>();
        await SaveReviews(jobsClient);

        var jobs = await jobsClient.GetJobs(reviewStatus: reviewStatuses);

        jobs.Items.Select(job => job.Id).Should().BeEquivalentTo(expectedJobIds);
        jobs.TotalCount.Should().Be(expectedJobIds.Length);
    }

    [Test]
    public async Task GetJobs_BlankReviewStatus_ReturnsAllJobs()
    {
        await using var apiFactory = CreateApiFactory();
        var jobsClient = apiFactory.ClientFor<IJobsApi>();
        await SaveReviews(jobsClient);
        var allJobs = await jobsClient.GetJobs();

        var jobs = await jobsClient.GetJobs(reviewStatus: [string.Empty]);

        jobs.Items.Should().Equal(allJobs.Items);
    }

    [Test]
    [Arguments("unknown")]
    [Arguments("1")]
    public async Task GetJobs_InvalidReviewStatus_ReturnsBadRequestWithAllowedValues(string invalidReviewStatus)
    {
        await using var apiFactory = CreateApiFactory();
        var jobsClient = apiFactory.ClientFor<IJobsApi>();

        var getJobs = () => jobsClient.GetJobs(reviewStatus: [invalidReviewStatus]);

        var exception = await getJobs.Should().ThrowAsync<ApiException>();
        exception.Which.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        exception.Which.Content.Should().ContainAll("reviewStatus", "new", "shortlisted", "applied", "skipped");
    }

    private static ApiFactory CreateApiFactory()
    {
        var jobs = Enumerable.Range(1, 5).Select(id => new JobRow(id));

        return ApiFactory.Create()
            .WithSkipReasons(SkipReason)
            .WithJobs([.. jobs]);
    }

    // Job 4 stays without a review.
    private static async Task SaveReviews(IJobsApi jobsClient)
    {
        await jobsClient.UpdateReview(1, new UpdateReviewRequest(ReviewStatus.Applied, null, null));
        await jobsClient.UpdateReview(2, new UpdateReviewRequest(ReviewStatus.Skipped, SkipReason, null));
        await jobsClient.UpdateReview(3, new UpdateReviewRequest(ReviewStatus.New, null, "Read again"));
        await jobsClient.UpdateReview(5, new UpdateReviewRequest(ReviewStatus.Shortlisted, null, null));
    }
}
