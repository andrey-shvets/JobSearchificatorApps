using System.Net;
using System.Text;
using JobReviewer.Api.Features.Review;
using JobReviewer.Api.Tests.Features.Jobs;
using JobReviewer.Api.Tests.Infrastructure;
using Microsoft.Extensions.Time.Testing;
using RestEase;

namespace JobReviewer.Api.Tests.Features.Review;

public class ReviewTests
{
    private const long JobId = 4012345678;

    private const string SkipReasonsKey = "Review:SkipReasons";

    private const string ConfiguredSkipReason = "Salary too low";

    [Test]
    public async Task UpdateReview_DatabaseFileMissing_ReturnsServiceUnavailable()
    {
        var missingDatabasePath = TestDatabase.NewPath();
        await using var apiFactory = ApiFactory.Create().WithDatabase(missingDatabasePath);
        var jobsClient = apiFactory.ClientFor<IJobsApi>();

        var updateReview = () => jobsClient.UpdateReview(JobId, new UpdateReviewRequest(ReviewStatus.Applied, null, null));

        var exception = await updateReview.Should().ThrowAsync<ApiException>();
        exception.Which.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
    }

    [Test]
    public async Task UpdateReview_UnknownId_ReturnsNotFound()
    {
        var unknownJobId = JobId + 1;
        await using var apiFactory = ApiFactory.Create().WithJobs(new JobRow(JobId));
        var jobsClient = apiFactory.ClientFor<IJobsApi>();

        var updateReview = () => jobsClient.UpdateReview(unknownJobId, new UpdateReviewRequest(ReviewStatus.Applied, null, null));

        var exception = await updateReview.Should().ThrowAsync<ApiException>();
        exception.Which.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Test]
    public async Task UpdateReview_SeveralJobs_ReturnsNoContentAndChangesOnlyRequestedJob()
    {
        var otherJobId = JobId + 1;
        var appliedReview = new UpdateReviewRequest(ReviewStatus.Applied, null, "Applied through a referral");
        await using var apiFactory = ApiFactory.Create().WithJobs(new JobRow(JobId), new JobRow(otherJobId));
        var jobsClient = apiFactory.ClientFor<IJobsApi>();

        var response = await jobsClient.UpdateReview(JobId, appliedReview);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var reviewedJob = await jobsClient.GetJob(JobId);
        reviewedJob.ReviewStatus.Should().Be(ReviewStatus.Applied);
        reviewedJob.ReviewNote.Should().Be(appliedReview.Note);
        var unchangedJob = await jobsClient.GetJob(otherJobId);
        unchangedJob.ReviewStatus.Should().Be(ReviewStatus.New);
        unchangedJob.ReviewNote.Should().BeNull();
    }

    [Test]
    public async Task UpdateReview_Skipped_StoresReasonInConfiguredSpelling()
    {
        await using var apiFactory = CreateApiFactoryWithJobAndSkipReason();
        var jobsClient = apiFactory.ClientFor<IJobsApi>();

        await jobsClient.UpdateReview(JobId, new UpdateReviewRequest(ReviewStatus.Skipped, " salary too low", null));

        var job = await jobsClient.GetJob(JobId);
        job.ReviewStatus.Should().Be(ReviewStatus.Skipped);
        job.ReviewReason.Should().Be(ConfiguredSkipReason);
    }

    [Test]
    public async Task UpdateReview_ExistingReview_OverwritesIt()
    {
        await using var apiFactory = CreateApiFactoryWithJobAndSkipReason();
        var jobsClient = apiFactory.ClientFor<IJobsApi>();
        await jobsClient.UpdateReview(JobId, new UpdateReviewRequest(ReviewStatus.Skipped, ConfiguredSkipReason, "First look"));

        await jobsClient.UpdateReview(JobId, new UpdateReviewRequest(ReviewStatus.Applied, null, null));

        var job = await jobsClient.GetJob(JobId);
        job.ReviewStatus.Should().Be(ReviewStatus.Applied);
        job.ReviewReason.Should().BeNull();
        job.ReviewNote.Should().BeNull();
    }

    [Test]
    public async Task UpdateReview_StatusNew_KeepsNote()
    {
        var undecidedReview = new UpdateReviewRequest(ReviewStatus.New, null, "Ask about the salary range");
        await using var apiFactory = CreateApiFactoryWithJobAndSkipReason();
        var jobsClient = apiFactory.ClientFor<IJobsApi>();

        await jobsClient.UpdateReview(JobId, undecidedReview);

        var job = await jobsClient.GetJob(JobId);
        job.ReviewStatus.Should().Be(ReviewStatus.New);
        job.ReviewNote.Should().Be(undecidedReview.Note);
    }

    [Test]
    public async Task UpdateReview_NoteWithSurroundingWhitespace_StoresItTrimmed()
    {
        await using var apiFactory = CreateApiFactoryWithJobAndSkipReason();
        var jobsClient = apiFactory.ClientFor<IJobsApi>();

        await jobsClient.UpdateReview(JobId, new UpdateReviewRequest(ReviewStatus.Applied, null, "  Applied through a referral \t"));

        var job = await jobsClient.GetJob(JobId);
        job.ReviewNote.Should().Be("Applied through a referral");
    }

    [Test]
    public async Task UpdateReview_BlankNote_StoresNull()
    {
        await using var apiFactory = CreateApiFactoryWithJobAndSkipReason();
        var jobsClient = apiFactory.ClientFor<IJobsApi>();

        await jobsClient.UpdateReview(JobId, new UpdateReviewRequest(ReviewStatus.Applied, null, "   "));

        var job = await jobsClient.GetJob(JobId);
        job.ReviewNote.Should().BeNull();
    }

    [Test]
    public async Task UpdateReview_SetsReviewUpdatedAtToCurrentTime()
    {
        var currentTime = new DateTimeOffset(2026, 12, 22, 10, 15, 0, TimeSpan.Zero);
        var fixedClock = new FakeTimeProvider(currentTime);
        await using var apiFactory = CreateApiFactoryWithJobAndSkipReason().WithTimeProvider(fixedClock);
        var jobsClient = apiFactory.ClientFor<IJobsApi>();

        await jobsClient.UpdateReview(JobId, new UpdateReviewRequest(ReviewStatus.Applied, null, null));

        var job = await jobsClient.GetJob(JobId);
        job.ReviewUpdatedAt.Should().Be(currentTime);
    }

    [Test]
    public async Task UpdateReview_MissingStatus_ReturnsBadRequest()
    {
        await using var apiFactory = CreateApiFactoryWithJobAndSkipReason();
        var jobsClient = apiFactory.ClientFor<IJobsApi>();

        var updateReview = () => jobsClient.UpdateReview(JobId, new UpdateReviewRequest(null, null, null));

        var exception = await updateReview.Should().ThrowAsync<ApiException>();
        exception.Which.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task UpdateReview_NumericStatus_ReturnsBadRequest()
    {
        const string NumericStatusJson = """{ "status": 7 }""";
        await using var apiFactory = CreateApiFactoryWithJobAndSkipReason();
        var jobsClient = apiFactory.ClientFor<IJobsApi>();
        using var numericStatusBody = new StringContent(NumericStatusJson, Encoding.UTF8, "application/json");

        var updateReview = () => jobsClient.UpdateReview(JobId, numericStatusBody);

        var exception = await updateReview.Should().ThrowAsync<ApiException>();
        exception.Which.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Test]
    [Arguments(null)]
    [Arguments("")]
    [Arguments("  ")]
    public async Task UpdateReview_SkippedWithoutReason_ReturnsBadRequest(string? blankReason)
    {
        await using var apiFactory = CreateApiFactoryWithJobAndSkipReason();
        var jobsClient = apiFactory.ClientFor<IJobsApi>();

        var updateReview = () => jobsClient.UpdateReview(JobId, new UpdateReviewRequest(ReviewStatus.Skipped, blankReason, null));

        var exception = await updateReview.Should().ThrowAsync<ApiException>();
        exception.Which.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task UpdateReview_SkippedWithUnconfiguredReason_ReturnsBadRequest()
    {
        const string UnconfiguredReason = "Too far to commute";
        await using var apiFactory = CreateApiFactoryWithJobAndSkipReason();
        var jobsClient = apiFactory.ClientFor<IJobsApi>();

        var updateReview = () => jobsClient.UpdateReview(JobId, new UpdateReviewRequest(ReviewStatus.Skipped, UnconfiguredReason, null));

        var exception = await updateReview.Should().ThrowAsync<ApiException>();
        exception.Which.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Test]
    [Arguments(ReviewStatus.New)]
    [Arguments(ReviewStatus.Applied)]
    public async Task UpdateReview_ReasonWithoutSkippedStatus_ReturnsBadRequest(ReviewStatus statusOtherThanSkipped)
    {
        await using var apiFactory = CreateApiFactoryWithJobAndSkipReason();
        var jobsClient = apiFactory.ClientFor<IJobsApi>();

        var updateReview = () => jobsClient.UpdateReview(JobId, new UpdateReviewRequest(statusOtherThanSkipped, ConfiguredSkipReason, null));

        var exception = await updateReview.Should().ThrowAsync<ApiException>();
        exception.Which.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    private static ApiFactory CreateApiFactoryWithJobAndSkipReason() =>
        ApiFactory.Create()
            .WithConfiguration($"{SkipReasonsKey}:0", ConfiguredSkipReason)
            .WithJobs(new JobRow(JobId));

    [Test]
    public async Task UpdateReview_NullJsonBody_ReturnsBadRequest()
    {
        await using var apiFactory = ApiFactory.Create().WithJobs(new JobRow(1));
        var jobsClient = apiFactory.ClientFor<IJobsApi>();
        using var nullBody = new StringContent("null", Encoding.UTF8, "application/json");

        var update = () => jobsClient.UpdateReview(1, nullBody);

        var exception = await update.Should().ThrowAsync<ApiException>();
        exception.Which.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}
