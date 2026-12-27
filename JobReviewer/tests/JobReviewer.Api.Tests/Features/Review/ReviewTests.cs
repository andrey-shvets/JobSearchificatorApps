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
    [Arguments(ReviewStatus.Shortlisted)]
    [Arguments(ReviewStatus.Applied)]
    public async Task UpdateReview_SeveralJobs_ReturnsNoContentAndChangesOnlyRequestedJob(ReviewStatus reviewStatus)
    {
        var otherJobId = JobId + 1;
        var review = new UpdateReviewRequest(reviewStatus, null, "Found through a referral");
        await using var apiFactory = ApiFactory.Create().WithJobs(new JobRow(JobId), new JobRow(otherJobId));
        var jobsClient = apiFactory.ClientFor<IJobsApi>();

        var response = await jobsClient.UpdateReview(JobId, review);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var reviewedJob = await jobsClient.GetJob(JobId);
        reviewedJob.ReviewStatus.Should().Be(reviewStatus);
        reviewedJob.ReviewNote.Should().Be(review.Note);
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
    public async Task UpdateReview_OtherStatusOfSkippedJob_RemovesReason()
    {
        await using var apiFactory = CreateApiFactoryWithJobAndSkipReason();
        var jobsClient = apiFactory.ClientFor<IJobsApi>();
        await jobsClient.UpdateReview(JobId, new UpdateReviewRequest(ReviewStatus.Skipped, ConfiguredSkipReason));

        await jobsClient.UpdateReview(JobId, new UpdateReviewRequest(ReviewStatus.Applied));

        var job = await jobsClient.GetJob(JobId);
        job.ReviewStatus.Should().Be(ReviewStatus.Applied);
        job.ReviewReason.Should().BeNull();
    }

    [Test]
    public async Task UpdateReview_OnlyStatus_KeepsNote()
    {
        const string SavedNote = "Recruiter call on Tuesday";
        await using var apiFactory = CreateApiFactoryWithJobAndSkipReason();
        var jobsClient = apiFactory.ClientFor<IJobsApi>();
        await jobsClient.UpdateReview(JobId, new UpdateReviewRequest(ReviewStatus.Applied, Note: SavedNote));

        await jobsClient.UpdateReview(JobId, new UpdateReviewRequest(ReviewStatus.Shortlisted));

        var job = await jobsClient.GetJob(JobId);
        job.ReviewStatus.Should().Be(ReviewStatus.Shortlisted);
        job.ReviewNote.Should().Be(SavedNote);
    }

    [Test]
    [Arguments(ReviewStatus.Applied, null)]
    [Arguments(ReviewStatus.Skipped, ConfiguredSkipReason)]
    public async Task UpdateReview_OnlyNote_KeepsStatusAndReason(ReviewStatus savedStatus, string? savedReason)
    {
        const string NewNote = "Recruiter offered a higher range";
        await using var apiFactory = CreateApiFactoryWithJobAndSkipReason();
        var jobsClient = apiFactory.ClientFor<IJobsApi>();
        await jobsClient.UpdateReview(JobId, new UpdateReviewRequest(savedStatus, savedReason));

        await jobsClient.UpdateReview(JobId, new UpdateReviewRequest(Note: NewNote));

        var job = await jobsClient.GetJob(JobId);
        job.ReviewStatus.Should().Be(savedStatus);
        job.ReviewReason.Should().Be(savedReason);
        job.ReviewNote.Should().Be(NewNote);
    }

    [Test]
    public async Task UpdateReview_OnlyNoteOfJobWithoutReview_StoresItWithStatusNew()
    {
        const string FirstNote = "Ask about the team size";
        await using var apiFactory = CreateApiFactoryWithJobAndSkipReason();
        var jobsClient = apiFactory.ClientFor<IJobsApi>();

        await jobsClient.UpdateReview(JobId, new UpdateReviewRequest(Note: FirstNote));

        var job = await jobsClient.GetJob(JobId);
        job.ReviewStatus.Should().Be(ReviewStatus.New);
        job.ReviewNote.Should().Be(FirstNote);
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
    [Arguments("")]
    [Arguments("   ")]
    public async Task UpdateReview_BlankNote_RemovesNote(string blankNote)
    {
        await using var apiFactory = CreateApiFactoryWithJobAndSkipReason();
        var jobsClient = apiFactory.ClientFor<IJobsApi>();
        await jobsClient.UpdateReview(JobId, new UpdateReviewRequest(ReviewStatus.Applied, Note: "Applied through a referral"));

        await jobsClient.UpdateReview(JobId, new UpdateReviewRequest(Note: blankNote));

        var job = await jobsClient.GetJob(JobId);
        job.ReviewNote.Should().BeNull();
    }

    [Test]
    public async Task UpdateReview_BlankNoteOfJobWithoutReview_StoresNoNote()
    {
        await using var apiFactory = CreateApiFactoryWithJobAndSkipReason();
        var jobsClient = apiFactory.ClientFor<IJobsApi>();

        await jobsClient.UpdateReview(JobId, new UpdateReviewRequest(ReviewStatus.Applied, Note: "   "));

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
    public async Task UpdateReview_NothingToChange_ReturnsBadRequest()
    {
        await using var apiFactory = CreateApiFactoryWithJobAndSkipReason();
        var jobsClient = apiFactory.ClientFor<IJobsApi>();

        var updateReview = () => jobsClient.UpdateReview(JobId, new UpdateReviewRequest());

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
    [Arguments(ConfiguredSkipReason)]
    [Arguments("Reason added later")]
    public async Task UpdateReview_NoteOfSkippedJobWithoutReason_KeepsReason(string currentlyConfiguredReason)
    {
        const string NewNote = "Recruiter offered a higher range";
        await using var firstApiFactory = CreateApiFactoryWithJobAndSkipReason();
        var firstJobsClient = firstApiFactory.ClientFor<IJobsApi>();
        await firstJobsClient.UpdateReview(JobId, new UpdateReviewRequest(ReviewStatus.Skipped, ConfiguredSkipReason, "Below the market rate"));
        await using var apiFactory = ApiFactory.Create()
            .WithDatabase(firstApiFactory.DatabasePath)
            .WithSkipReasons(currentlyConfiguredReason);
        var jobsClient = apiFactory.ClientFor<IJobsApi>();

        await jobsClient.UpdateReview(JobId, new UpdateReviewRequest(ReviewStatus.Skipped, null, NewNote));

        var job = await jobsClient.GetJob(JobId);
        job.ReviewStatus.Should().Be(ReviewStatus.Skipped);
        job.ReviewReason.Should().Be(ConfiguredSkipReason);
        job.ReviewNote.Should().Be(NewNote);
    }

    [Test]
    public async Task UpdateReview_AppliedJobSkippedWithoutReason_ReturnsBadRequestAndKeepsReview()
    {
        var appliedReview = new UpdateReviewRequest(ReviewStatus.Applied, null, "Applied through a referral");
        await using var apiFactory = CreateApiFactoryWithJobAndSkipReason();
        var jobsClient = apiFactory.ClientFor<IJobsApi>();
        await jobsClient.UpdateReview(JobId, appliedReview);

        var updateReview = () => jobsClient.UpdateReview(JobId, new UpdateReviewRequest(ReviewStatus.Skipped, null, null));

        var exception = await updateReview.Should().ThrowAsync<ApiException>();
        exception.Which.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var job = await jobsClient.GetJob(JobId);
        job.ReviewStatus.Should().Be(ReviewStatus.Applied);
        job.ReviewNote.Should().Be(appliedReview.Note);
    }

    [Test]
    public async Task UpdateReview_UnknownIdSkippedWithoutReason_ReturnsNotFound()
    {
        var unknownJobId = JobId + 1;
        await using var apiFactory = CreateApiFactoryWithJobAndSkipReason();
        var jobsClient = apiFactory.ClientFor<IJobsApi>();

        var updateReview = () => jobsClient.UpdateReview(unknownJobId, new UpdateReviewRequest(ReviewStatus.Skipped, null, null));

        var exception = await updateReview.Should().ThrowAsync<ApiException>();
        exception.Which.StatusCode.Should().Be(HttpStatusCode.NotFound);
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
    [Arguments(null)]
    [Arguments(ReviewStatus.New)]
    [Arguments(ReviewStatus.Shortlisted)]
    [Arguments(ReviewStatus.Applied)]
    public async Task UpdateReview_ReasonWithoutSkippedStatus_ReturnsBadRequest(ReviewStatus? statusOtherThanSkipped)
    {
        await using var apiFactory = CreateApiFactoryWithJobAndSkipReason();
        var jobsClient = apiFactory.ClientFor<IJobsApi>();

        var updateReview = () => jobsClient.UpdateReview(JobId, new UpdateReviewRequest(statusOtherThanSkipped, ConfiguredSkipReason, "Too low for the region"));

        var exception = await updateReview.Should().ThrowAsync<ApiException>();
        exception.Which.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    private static ApiFactory CreateApiFactoryWithJobAndSkipReason() =>
        ApiFactory.Create()
            .WithSkipReasons(ConfiguredSkipReason)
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
