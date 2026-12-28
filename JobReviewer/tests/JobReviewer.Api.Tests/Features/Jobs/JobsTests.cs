using System.Net;
using JobReviewer.Api.Features.Jobs;
using JobReviewer.Api.Features.Review;
using JobReviewer.Api.Tests.Infrastructure;
using JobSearch.Data.Jobs;
using JobSearch.Data.Review;
using RestEase;

namespace JobReviewer.Api.Tests.Features.Jobs;

public class JobsTests
{
    private static DateTimeOffset FetchDate { get; } = new(2026, 12, 10, 8, 0, 0, TimeSpan.Zero);

    [Test]
    public async Task GetJobs_DatabaseFileMissing_ReturnsServiceUnavailable()
    {
        var missingDatabasePath = TestDatabase.NewPath();
        await using var apiFactory = ApiFactory.Create().WithDatabase(missingDatabasePath);
        var jobsClient = apiFactory.ClientFor<IJobsApi>();

        var getJobs = () => jobsClient.GetJobs();

        var exception = await getJobs.Should().ThrowAsync<ApiException>();
        exception.Which.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
    }

    [Test]
    public async Task GetJobs_NoJobs_ReturnsEmptyItemsAndZeroTotalCount()
    {
        await using var apiFactory = ApiFactory.Create().WithJobs();
        var jobsClient = apiFactory.ClientFor<IJobsApi>();

        var jobs = await jobsClient.GetJobs();

        jobs.Items.Should().BeEmpty();
        jobs.TotalCount.Should().Be(0);
    }

    [Test]
    public async Task GetJobs_NoReview_ReturnsReviewStatusNew()
    {
        await using var apiFactory = ApiFactory.Create().WithJobs(new JobRow(1));
        var jobsClient = apiFactory.ClientFor<IJobsApi>();

        var jobs = await jobsClient.GetJobs();

        jobs.Items.Should().ContainSingle().Which.ReviewStatus.Should().Be(ReviewStatus.New);
    }

    [Test]
    public async Task GetJobs_ReviewedJob_ReturnsReviewStatus()
    {
        await using var apiFactory = ApiFactory.Create().WithJobs(new JobRow(1));
        var jobsClient = apiFactory.ClientFor<IJobsApi>();
        await jobsClient.UpdateReview(1, new UpdateReviewRequest(ReviewStatus.Applied, null, null));

        var jobs = await jobsClient.GetJobs();

        jobs.Items.Should().ContainSingle().Which.ReviewStatus.Should().Be(ReviewStatus.Applied);
    }

    [Test]
    public async Task GetJobs_ReturnsJobFields()
    {
        var seededJob = new JobRow(4012345678)
        {
            Title = "Senior QA Engineer",
            Company = "Acme",
            Location = "Berlin, Germany",
            TitleType = "QA",
            LinkedInMatch = "match some",
            FetchedAt = FetchDate,
        };

        await using var apiFactory = ApiFactory.Create().WithJobs(seededJob);
        var jobsClient = apiFactory.ClientFor<IJobsApi>();

        var jobs = await jobsClient.GetJobs();

        var job = jobs.Items.Should().ContainSingle().Subject;
        job.Id.Should().Be(seededJob.JobId);
        job.Title.Should().Be(seededJob.Title);
        job.Company.Should().Be(seededJob.Company);
        job.Location.Should().Be(seededJob.Location);
        job.TitleType.Should().Be(seededJob.TitleType);
        job.LinkedInMatch.Should().Be(seededJob.LinkedInMatch);
        job.FetchedAt.Should().Be(seededJob.FetchedAt);
    }

    [Test]
    public async Task GetJobs_NoEvaluation_ReturnsNullEvaluationFields()
    {
        await using var apiFactory = ApiFactory.Create().WithJobs(new JobRow(1)).WithEvaluations();
        var jobsClient = apiFactory.ClientFor<IJobsApi>();

        var jobs = await jobsClient.GetJobs();

        var job = jobs.Items.Should().ContainSingle().Subject;
        job.Verdict.Should().BeNull();
        job.EvaluationScore.Should().BeNull();
        job.EvaluationStatus.Should().BeNull();
    }

    [Test]
    public async Task GetJobs_CompletedEvaluation_ReturnsVerdictScoreAndStatus()
    {
        var completedEvaluation = new EvaluationRow(1) { Verdict = "stretch", EvaluationScore = 6, Status = "completed" };
        await using var apiFactory = ApiFactory.Create().WithJobs(new JobRow(1)).WithEvaluations(completedEvaluation);
        var jobsClient = apiFactory.ClientFor<IJobsApi>();

        var jobs = await jobsClient.GetJobs();

        var job = jobs.Items.Should().ContainSingle().Subject;
        job.Verdict.Should().Be(Verdict.Stretch);
        job.EvaluationScore.Should().Be(completedEvaluation.EvaluationScore);
        job.EvaluationStatus.Should().Be(EvaluationStatus.Completed);
    }

    [Test]
    public async Task GetJobs_FailedEvaluation_ReturnsStatusWithoutVerdictAndScore()
    {
        var failedEvaluationWithOldResult = new EvaluationRow(1) { Verdict = "strong", EvaluationScore = 9, Status = "failed", Error = "Schema mismatch" };
        await using var apiFactory = ApiFactory.Create().WithJobs(new JobRow(1)).WithEvaluations(failedEvaluationWithOldResult);
        var jobsClient = apiFactory.ClientFor<IJobsApi>();

        var jobs = await jobsClient.GetJobs();

        var job = jobs.Items.Should().ContainSingle().Subject;
        job.Verdict.Should().BeNull();
        job.EvaluationScore.Should().BeNull();
        job.EvaluationStatus.Should().Be(EvaluationStatus.Failed);
    }

    [Test]
    public async Task GetJobs_ReturnsNewestFetchedFirst()
    {
        await using var apiFactory = ApiFactory.Create().WithJobs(
            new JobRow(1) { FetchedAt = FetchDate.AddDays(-1) },
            new JobRow(2) { FetchedAt = FetchDate.AddDays(1) },
            new JobRow(3) { FetchedAt = FetchDate });

        var jobsClient = apiFactory.ClientFor<IJobsApi>();

        var jobs = await jobsClient.GetJobs();

        jobs.Items.Select(job => job.Id).Should().Equal(2, 3, 1);
    }

    [Test]
    public async Task GetJobs_SameFetchedAt_OrdersByJobIdDescending()
    {
        await using var apiFactory = ApiFactory.Create().WithJobs(
            new JobRow(2) { FetchedAt = FetchDate },
            new JobRow(3) { FetchedAt = FetchDate },
            new JobRow(1) { FetchedAt = FetchDate });

        var jobsClient = apiFactory.ClientFor<IJobsApi>();

        var jobs = await jobsClient.GetJobs();

        jobs.Items.Select(job => job.Id).Should().Equal(3, 2, 1);
    }

    [Test]
    public async Task GetJobs_NoPagingParameters_ReturnsFirstPageOfDefaultSizeAndTotalCount()
    {
        var moreJobsThanOnePage = JobsWithDescendingFetchDates(JobsPaging.DefaultPageSize + 1);
        await using var apiFactory = ApiFactory.Create().WithJobs(moreJobsThanOnePage);
        var jobsClient = apiFactory.ClientFor<IJobsApi>();

        var jobs = await jobsClient.GetJobs();

        jobs.Items.Select(job => job.Id).Should().Equal(moreJobsThanOnePage.Take(JobsPaging.DefaultPageSize).Select(job => job.JobId));
        jobs.TotalCount.Should().Be(moreJobsThanOnePage.Length);
    }

    [Test]
    public async Task GetJobs_PageAndPageSize_ReturnsThatPage()
    {
        var newestFirstJobs = JobsWithDescendingFetchDates(5);
        await using var apiFactory = ApiFactory.Create().WithJobs(newestFirstJobs);
        var jobsClient = apiFactory.ClientFor<IJobsApi>();

        var jobs = await jobsClient.GetJobs(page: 2, pageSize: 2);

        jobs.Items.Select(job => job.Id).Should().Equal(newestFirstJobs[2].JobId, newestFirstJobs[3].JobId);
        jobs.TotalCount.Should().Be(newestFirstJobs.Length);
    }

    [Test]
    public async Task GetJobs_PagePastEnd_ReturnsEmptyItemsAndTotalCount()
    {
        var seededJobs = JobsWithDescendingFetchDates(2);
        await using var apiFactory = ApiFactory.Create().WithJobs(seededJobs);
        var jobsClient = apiFactory.ClientFor<IJobsApi>();

        var jobs = await jobsClient.GetJobs(page: 3, pageSize: 1);

        jobs.Items.Should().BeEmpty();
        jobs.TotalCount.Should().Be(seededJobs.Length);
    }

    [Test]
    public async Task GetJobs_MaxPageSize_ReturnsJobs()
    {
        await using var apiFactory = ApiFactory.Create().WithJobs(new JobRow(1));
        var jobsClient = apiFactory.ClientFor<IJobsApi>();

        var jobs = await jobsClient.GetJobs(pageSize: JobsPaging.MaxPageSize);

        jobs.Items.Should().ContainSingle();
    }

    [Test]
    [Arguments(0, 1)]
    [Arguments(1, 0)]
    [Arguments(1, JobsPaging.MaxPageSize + 1)]
    public async Task GetJobs_InvalidPaging_ReturnsBadRequest(int page, int pageSize)
    {
        await using var apiFactory = ApiFactory.Create().WithJobs(new JobRow(1));
        var jobsClient = apiFactory.ClientFor<IJobsApi>();

        var getJobs = () => jobsClient.GetJobs(page, pageSize);

        var exception = await getJobs.Should().ThrowAsync<ApiException>();
        exception.Which.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    // Job IDs 1..count, job 1 fetched last, so the expected list order is the array order.
    private static JobRow[] JobsWithDescendingFetchDates(int count) =>
        [.. Enumerable.Range(1, count).Select(id => new JobRow(id) { FetchedAt = FetchDate.AddMinutes(-id) })];
}
