using System.Net;
using JobReviewer.Api.Features.Review;
using JobReviewer.Api.Tests.Infrastructure;
using JobSearch.Data.Jobs;
using JobSearch.Data.Review;
using Microsoft.Extensions.Time.Testing;
using RestEase;

namespace JobReviewer.Api.Tests.Features.Jobs;

public class JobTests
{
    private const long JobId = 4012345678;

    private static DateTimeOffset FetchDate { get; } = new(2026, 12, 10, 8, 0, 0, TimeSpan.Zero);

    [Test]
    public async Task GetJob_DatabaseFileMissing_ReturnsServiceUnavailable()
    {
        var missingDatabasePath = TestDatabase.NewPath();
        await using var apiFactory = ApiFactory.Create().WithDatabase(missingDatabasePath);
        var jobsClient = apiFactory.ClientFor<IJobsApi>();

        var getJob = () => jobsClient.GetJob(JobId);

        var exception = await getJob.Should().ThrowAsync<ApiException>();
        exception.Which.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
    }

    [Test]
    public async Task GetJob_UnknownId_ReturnsNotFound()
    {
        var unknownJobId = JobId + 1;
        await using var apiFactory = ApiFactory.Create().WithJobs(new JobRow(JobId));
        var jobsClient = apiFactory.ClientFor<IJobsApi>();

        var getJob = () => jobsClient.GetJob(unknownJobId);

        var exception = await getJob.Should().ThrowAsync<ApiException>();
        exception.Which.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Test]
    public async Task GetJob_SeveralJobs_ReturnsRequestedJobFields()
    {
        var requestedJob = new JobRow(JobId)
        {
            ExternalId = "4387654321",
            Url = "https://www.linkedin.com/jobs/view/4387654321/",
            Title = "Senior QA Engineer",
            Company = "Acme",
            Location = "Berlin, Germany",
            WorkplaceType = "Hybrid",
            TitleType = "QA",
            Description = "Test automation for payment services.",
            EmploymentType = "Full-time",
            Salary = "€70K/yr - €85K/yr",
            LinkedInMatch = "match some",
            SearchName = "QA Berlin",
            FetchedAt = FetchDate,
        };

        await using var apiFactory = ApiFactory.Create().WithJobs(new JobRow(JobId - 1), requestedJob, new JobRow(JobId + 1));
        var jobsClient = apiFactory.ClientFor<IJobsApi>();

        var job = await jobsClient.GetJob(requestedJob.JobId);

        job.Id.Should().Be(requestedJob.JobId);
        job.ExternalId.Should().Be(requestedJob.ExternalId);
        job.Url.Should().Be(requestedJob.Url);
        job.Title.Should().Be(requestedJob.Title);
        job.Company.Should().Be(requestedJob.Company);
        job.Location.Should().Be(requestedJob.Location);
        job.WorkplaceType.Should().Be(requestedJob.WorkplaceType);
        job.TitleType.Should().Be(requestedJob.TitleType);
        job.Description.Should().Be(requestedJob.Description);
        job.EmploymentType.Should().Be(requestedJob.EmploymentType);
        job.Salary.Should().Be(requestedJob.Salary);
        job.LinkedInMatch.Should().Be(requestedJob.LinkedInMatch);
        job.SearchName.Should().Be(requestedJob.SearchName);
        job.FetchedAt.Should().Be(requestedJob.FetchedAt);
    }

    [Test]
    public async Task GetJob_NoEvaluation_ReturnsNullEvaluationFields()
    {
        await using var apiFactory = ApiFactory.Create().WithJobs(new JobRow(JobId)).WithEvaluations();
        var jobsClient = apiFactory.ClientFor<IJobsApi>();

        var job = await jobsClient.GetJob(JobId);

        ShouldHaveNoEvaluation(job);
    }

    [Test]
    public async Task GetJob_CompletedEvaluation_ReturnsEvaluationFields()
    {
        var completedEvaluation = new EvaluationRow(JobId)
        {
            Verdict = "stretch",
            EvaluationScore = 6,
            Status = "completed",
            Reasons = ["Strong test automation match", "Fintech domain"],
            MissingRequirements = ["German C1"],
            Model = "claude-sonnet-5-5",
            EvaluatedAt = FetchDate.AddHours(1),
        };

        await using var apiFactory = ApiFactory.Create().WithJobs(new JobRow(JobId)).WithEvaluations(completedEvaluation);
        var jobsClient = apiFactory.ClientFor<IJobsApi>();

        var job = await jobsClient.GetJob(JobId);

        job.Verdict.Should().Be(Verdict.Stretch);
        job.EvaluationScore.Should().Be(completedEvaluation.EvaluationScore);
        job.EvaluationStatus.Should().Be(EvaluationStatus.Completed);
        job.Reasons.Should().Equal(completedEvaluation.Reasons);
        job.MissingRequirements.Should().Equal(completedEvaluation.MissingRequirements);
        job.Model.Should().Be(completedEvaluation.Model);
        job.EvaluatedAt.Should().Be(completedEvaluation.EvaluatedAt);
        job.EvaluationError.Should().BeNull();
    }

    [Test]
    public async Task GetJob_CompletedEvaluationWithEmptyLists_ReturnsEmptyReasonsAndMissingRequirements()
    {
        var evaluationWithEmptyLists = new EvaluationRow(JobId) { Status = "completed", Reasons = [], MissingRequirements = [] };
        await using var apiFactory = ApiFactory.Create().WithJobs(new JobRow(JobId)).WithEvaluations(evaluationWithEmptyLists);
        var jobsClient = apiFactory.ClientFor<IJobsApi>();

        var job = await jobsClient.GetJob(JobId);

        job.Reasons.Should().NotBeNull().And.BeEmpty();
        job.MissingRequirements.Should().NotBeNull().And.BeEmpty();
    }

    [Test]
    public async Task GetJob_FailedEvaluation_ReturnsOnlyStatusModelEvaluatedAtAndError()
    {
        var failedEvaluationWithOldResult = new EvaluationRow(JobId)
        {
            Verdict = "strong",
            EvaluationScore = 9,
            Status = "failed",
            Reasons = ["Old reason"],
            MissingRequirements = ["Old requirement"],
            Model = "claude-sonnet-5-5",
            EvaluatedAt = FetchDate.AddHours(1),
            Error = "Schema mismatch",
        };

        await using var apiFactory = ApiFactory.Create().WithJobs(new JobRow(JobId)).WithEvaluations(failedEvaluationWithOldResult);
        var jobsClient = apiFactory.ClientFor<IJobsApi>();

        var job = await jobsClient.GetJob(JobId);

        job.Verdict.Should().BeNull();
        job.EvaluationScore.Should().BeNull();
        job.Reasons.Should().BeNull();
        job.MissingRequirements.Should().BeNull();
        job.EvaluationStatus.Should().Be(EvaluationStatus.Failed);
        job.Model.Should().Be(failedEvaluationWithOldResult.Model);
        job.EvaluatedAt.Should().Be(failedEvaluationWithOldResult.EvaluatedAt);
        job.EvaluationError.Should().Be(failedEvaluationWithOldResult.Error);
    }

    [Test]
    public async Task GetJob_NoReview_ReturnsReviewStatusNewAndNullReviewFields()
    {
        await using var apiFactory = ApiFactory.Create().WithJobs(new JobRow(JobId));
        var jobsClient = apiFactory.ClientFor<IJobsApi>();

        var job = await jobsClient.GetJob(JobId);

        ShouldHaveNoReview(job);
    }

    [Test]
    public async Task GetJob_ReviewedJob_ReturnsReviewFields()
    {
        const string SkipReason = "Salary too low";
        var reviewTime = new DateTimeOffset(2026, 12, 22, 10, 15, 0, TimeSpan.Zero);
        var fixedClock = new FakeTimeProvider(reviewTime);
        var skippedReview = new UpdateReviewRequest(ReviewStatus.Skipped, SkipReason, "Below the market rate");
        await using var apiFactory = ApiFactory.Create()
            .WithSkipReasons(SkipReason)
            .WithTimeProvider(fixedClock)
            .WithJobs(new JobRow(JobId));

        var jobsClient = apiFactory.ClientFor<IJobsApi>();
        await jobsClient.UpdateReview(JobId, skippedReview);

        var job = await jobsClient.GetJob(JobId);

        job.ReviewStatus.Should().Be(ReviewStatus.Skipped);
        job.ReviewReason.Should().Be(skippedReview.Reason);
        job.ReviewNote.Should().Be(skippedReview.Note);
        job.ReviewUpdatedAt.Should().Be(reviewTime);
    }

    private static void ShouldHaveNoReview(JobDetail job)
    {
        job.ReviewStatus.Should().Be(ReviewStatus.New);
        job.ReviewReason.Should().BeNull();
        job.ReviewNote.Should().BeNull();
        job.ReviewUpdatedAt.Should().BeNull();
    }

    private static void ShouldHaveNoEvaluation(JobDetail job)
    {
        job.Verdict.Should().BeNull();
        job.EvaluationScore.Should().BeNull();
        job.EvaluationStatus.Should().BeNull();
        job.Reasons.Should().BeNull();
        job.MissingRequirements.Should().BeNull();
        job.Model.Should().BeNull();
        job.EvaluatedAt.Should().BeNull();
        job.EvaluationError.Should().BeNull();
    }
}
