using JobReviewer.Api.Features.Review;
using JobReviewer.Api.Tests.Infrastructure;
using JobSearch.Data.Review;

namespace JobReviewer.Api.Tests.Features.Jobs.Filters;

public class CombinedFiltersTests
{
    private static DateTimeOffset FetchDate { get; } = new(2026, 12, 10, 8, 0, 0, TimeSpan.Zero);

    [Test]
    public async Task GetJobs_DifferentFilters_ReturnsOnlyJobsMatchingAll()
    {
        var matchingJob = new JobRow(1) { Title = "Senior QA Engineer", TitleType = "QA", FetchedAt = FetchDate };
        var otherVerdictJob = matchingJob with { JobId = 2 };
        var otherTitleTypeJob = matchingJob with { JobId = 3, TitleType = "SDET" };
        var otherReviewStatusJob = matchingJob with { JobId = 4 };
        var otherDateJob = matchingJob with { JobId = 5, FetchedAt = FetchDate.AddDays(1) };
        var otherTitleJob = matchingJob with { JobId = 6, Title = "QA Engineer" };
        var otherWorkplaceTypeJob = matchingJob with { JobId = 7, WorkplaceType = "On-site" };
        await using var apiFactory = ApiFactory.Create()
            .WithJobs(matchingJob, otherVerdictJob, otherTitleTypeJob, otherReviewStatusJob, otherDateJob, otherTitleJob, otherWorkplaceTypeJob)
            .WithEvaluations(
                new EvaluationRow(matchingJob.JobId) { Verdict = "strong" },
                new EvaluationRow(otherVerdictJob.JobId) { Verdict = "weak" },
                new EvaluationRow(otherTitleTypeJob.JobId) { Verdict = "strong" },
                new EvaluationRow(otherReviewStatusJob.JobId) { Verdict = "strong" },
                new EvaluationRow(otherDateJob.JobId) { Verdict = "strong" },
                new EvaluationRow(otherTitleJob.JobId) { Verdict = "strong" },
                new EvaluationRow(otherWorkplaceTypeJob.JobId) { Verdict = "strong" });

        var jobsClient = apiFactory.ClientFor<IJobsApi>();
        await jobsClient.UpdateReview(otherReviewStatusJob.JobId, new UpdateReviewRequest(ReviewStatus.Applied, null, null));

        var jobs = await jobsClient.GetJobs(
            title: "senior",
            verdict: ["strong"],
            titleType: ["QA"],
            workplaceType: ["Remote"],
            reviewStatus: ["new"],
            fetchedFrom: "2026-12-10",
            fetchedTo: "2026-12-10");

        jobs.Items.Should().ContainSingle().Which.Id.Should().Be(matchingJob.JobId);
        jobs.TotalCount.Should().Be(1);
    }

    [Test]
    public async Task GetJobs_FilterAndPaging_ReturnsPageOfFilteredJobsNewestFirstAndTheirTotalCount()
    {
        await using var apiFactory = ApiFactory.Create().WithJobs(
            new JobRow(1) { TitleType = "QA", FetchedAt = FetchDate },
            new JobRow(2) { TitleType = "SDET", FetchedAt = FetchDate.AddMinutes(-1) },
            new JobRow(3) { TitleType = "QA", FetchedAt = FetchDate.AddMinutes(-2) },
            new JobRow(4) { TitleType = "SDET", FetchedAt = FetchDate.AddMinutes(-3) },
            new JobRow(5) { TitleType = "QA", FetchedAt = FetchDate.AddMinutes(-4) },
            new JobRow(6) { TitleType = "QA", FetchedAt = FetchDate.AddMinutes(-5) },
            new JobRow(7) { TitleType = "QA", FetchedAt = FetchDate.AddMinutes(-6) });

        var jobsClient = apiFactory.ClientFor<IJobsApi>();

        var jobs = await jobsClient.GetJobs(page: 2, pageSize: 2, titleType: ["QA"]);

        jobs.Items.Select(job => job.Id).Should().Equal(5, 6);
        jobs.TotalCount.Should().Be(5);
    }
}
