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
        job.Metadata.TitleType.Should().Be(requestedJob.TitleType);
        job.Description.Should().Be(requestedJob.Description);
        job.EmploymentType.Should().Be(requestedJob.EmploymentType);
        job.Metadata.Salary.Should().Be(requestedJob.Salary);
        job.LinkedInMatch.Should().Be(requestedJob.LinkedInMatch);
        job.SearchName.Should().Be(requestedJob.SearchName);
        job.FetchedAt.Should().Be(requestedJob.FetchedAt);
    }

    [Test]
    public async Task GetJob_NoEvaluation_ReturnsNullEvaluation()
    {
        await using var apiFactory = ApiFactory.Create().WithJobs(new JobRow(JobId)).WithEvaluations();
        var jobsClient = apiFactory.ClientFor<IJobsApi>();

        var job = await jobsClient.GetJob(JobId);

        job.Evaluation.Should().BeNull();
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

        job.Evaluation.Should().NotBeNull();
        job.Evaluation.Verdict.Should().Be(Verdict.Stretch);
        job.Evaluation.Score.Should().Be(completedEvaluation.EvaluationScore);
        job.Evaluation.Status.Should().Be(EvaluationStatus.Completed);
        job.Evaluation.Reasons.Should().Equal(completedEvaluation.Reasons);
        job.Evaluation.MissingRequirements.Should().Equal(completedEvaluation.MissingRequirements);
        job.Evaluation.Model.Should().Be(completedEvaluation.Model);
        job.Evaluation.EvaluatedAt.Should().Be(completedEvaluation.EvaluatedAt);
        job.Evaluation.Error.Should().BeNull();
    }

    [Test]
    public async Task GetJob_CompletedEvaluationWithEmptyLists_ReturnsEmptyReasonsAndMissingRequirements()
    {
        var evaluationWithEmptyLists = new EvaluationRow(JobId) { Status = "completed", Reasons = [], MissingRequirements = [] };
        await using var apiFactory = ApiFactory.Create().WithJobs(new JobRow(JobId)).WithEvaluations(evaluationWithEmptyLists);
        var jobsClient = apiFactory.ClientFor<IJobsApi>();

        var job = await jobsClient.GetJob(JobId);

        job.Evaluation.Should().NotBeNull();
        job.Evaluation.Reasons.Should().NotBeNull().And.BeEmpty();
        job.Evaluation.MissingRequirements.Should().NotBeNull().And.BeEmpty();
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

        job.Evaluation.Should().NotBeNull();
        job.Evaluation.Verdict.Should().BeNull();
        job.Evaluation.Score.Should().BeNull();
        job.Evaluation.Reasons.Should().BeNull();
        job.Evaluation.MissingRequirements.Should().BeNull();
        job.Evaluation.Status.Should().Be(EvaluationStatus.Failed);
        job.Evaluation.Model.Should().Be(failedEvaluationWithOldResult.Model);
        job.Evaluation.EvaluatedAt.Should().Be(failedEvaluationWithOldResult.EvaluatedAt);
        job.Evaluation.Error.Should().Be(failedEvaluationWithOldResult.Error);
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

        job.Review.Status.Should().Be(ReviewStatus.Skipped);
        job.Review.Reason.Should().Be(skippedReview.Reason);
        job.Review.Note.Should().Be(skippedReview.Note);
        job.Review.UpdatedAt.Should().Be(reviewTime);
    }

    private static void ShouldHaveNoReview(JobDetail job)
    {
        job.Review.Status.Should().Be(ReviewStatus.New);
        job.Review.Reason.Should().BeNull();
        job.Review.Note.Should().BeNull();
        job.Review.UpdatedAt.Should().BeNull();
    }
}
