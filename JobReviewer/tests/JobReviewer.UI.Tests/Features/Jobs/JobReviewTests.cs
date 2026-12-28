using JobReviewer.Api.Features.Review;
using JobReviewer.UI.Tests.Features.Jobs.Filters;
using JobReviewer.UI.Tests.Features.Options;
using JobReviewer.UI.Tests.Infrastructure;
using JobSearch.Data.Jobs;
using JobSearch.Data.Review;
using Microsoft.Playwright;

namespace JobReviewer.UI.Tests.Features.Jobs;

/// <summary>
/// These tests save reviews, so the class has its own site, and each test case reviews a different job.
/// </summary>
[ClassDataSource<Site>(Shared = SharedType.PerClass)]
public class JobReviewTests(Site site) : JobsTestBase(site)
{
    private const string ExistingNote = "Ask about relocation";

    private const string NewNote = "Recruiter answered";

    private const int MaximumNoteLines = 25;

    private const double LinesPrecision = 0.1;

    private IOptionsApi OptionsClient { get; } = site.ApiServer.ClientFor<IOptionsApi>();

    private ReviewSection ReviewSection => field ??= new ReviewSection(Page);

    [Test]
    [Arguments(ReviewStatus.New, ReviewStatus.Applied, 11)]
    [Arguments(ReviewStatus.New, ReviewStatus.Shortlisted, 12)]
    [Arguments(ReviewStatus.Skipped, ReviewStatus.Applied, 13)]
    public async Task ChooseStatusAndSave_ShowsAndSavesStatus(ReviewStatus currentStatus, ReviewStatus newStatus, long jobId)
    {
        var job = await OpenJobWithReview(jobId, currentStatus);
        var newStatusButton = newStatus == ReviewStatus.Applied ? ReviewSection.Applied : ReviewSection.Shortlisted;

        await newStatusButton.ClickAsync();
        await ReviewSection.Save.ClickAsync();

        await ExpectStatus(job, newStatus);
        var savedJob = await JobsClient.GetJob(jobId);
        savedJob.Review.Reason.Should().BeNull();
        savedJob.Review.Note.Should().Be(ExistingNote);
    }

    [Test]
    [Arguments(ReviewStatus.New, 14)]
    [Arguments(ReviewStatus.Applied, 15)]
    [Arguments(ReviewStatus.Skipped, 16)]
    public async Task ChooseReasonAndSave_ShowsAndSavesReason(ReviewStatus currentStatus, long jobId)
    {
        var job = await OpenJobWithReview(jobId, currentStatus);
        var options = await OptionsClient.GetOptions();
        var otherReason = options.SkipReasons.First(reason => reason != job.Review.Reason);

        await ReviewSection.SkipReason(otherReason).ClickAsync();
        await SaveReview(jobId);

        await ExpectStatus(job, ReviewStatus.Skipped);
        await Expect(ReviewSection.SkipReason(otherReason)).ToHaveAttributeAsync("aria-pressed", "true");
        var savedJob = await JobsClient.GetJob(jobId);
        savedJob.Review.Reason.Should().Be(otherReason);
        savedJob.Review.Note.Should().Be(ExistingNote);
    }

    [Test]
    public async Task ResetToNewAndSave_RemovesReasonAndKeepsNote()
    {
        const long JobId = 17;
        var job = await OpenJobWithReview(JobId, ReviewStatus.Skipped);

        await ReviewSection.ResetToNew.ClickAsync();
        await ReviewSection.Save.ClickAsync();

        await ExpectStatus(job, ReviewStatus.New);
        await Expect(ReviewSection.Note).ToHaveValueAsync(ExistingNote);
        var savedJob = await JobsClient.GetJob(JobId);
        savedJob.Review.Reason.Should().BeNull();
        savedJob.Review.Note.Should().Be(ExistingNote);
    }

    [Test]
    [Arguments(ReviewStatus.New, 18)]
    [Arguments(ReviewStatus.Shortlisted, 19)]
    [Arguments(ReviewStatus.Applied, 20)]
    [Arguments(ReviewStatus.Skipped, 21)]
    public async Task ChangeNoteAndSave_ChangesOnlyNote(ReviewStatus currentStatus, long jobId)
    {
        var job = await OpenJobWithReview(jobId, currentStatus);

        await ReviewSection.Note.FillAsync(NewNote);
        await SaveReview(jobId);

        await ExpectStatus(job, currentStatus);
        var savedJob = await JobsClient.GetJob(jobId);
        savedJob.Review.Reason.Should().Be(job.Review.Reason);
        savedJob.Review.Note.Should().Be(NewNote);
    }

    [Test]
    public async Task ChooseStatusChangeNoteAndSave_SavesBoth()
    {
        const long JobId = 22;
        var job = await OpenJobWithReview(JobId, ReviewStatus.New);

        await ReviewSection.Applied.ClickAsync();
        await ReviewSection.Note.FillAsync(NewNote);
        await ReviewSection.Save.ClickAsync();

        await ExpectStatus(job, ReviewStatus.Applied);
        var savedJob = await JobsClient.GetJob(JobId);
        savedJob.Review.Note.Should().Be(NewNote);
    }

    [Test]
    public async Task ClearNoteAndSave_RemovesNote()
    {
        const long JobId = 23;
        await OpenJobWithReview(JobId, ReviewStatus.Applied);

        await ReviewSection.Note.ClearAsync();
        await SaveReview(JobId);

        var savedJob = await JobsClient.GetJob(JobId);
        savedJob.Review.Note.Should().BeNull();
    }

    [Test]
    public async Task ReplaceUnconfiguredReasonAndSave_SavesNewReason()
    {
        var job = await JobsClient.GetJob(TestJobs.Skipped);
        var options = await OptionsClient.GetOptions();
        options.SkipReasons.Should().NotContain(job.Review.Reason, "the test needs a job with a reason that is not configured");
        var configuredReason = options.SkipReasons[0];
        await JobsPage.CardOf(job.Title).ClickAsync();

        await ReviewSection.SkipReason(configuredReason).ClickAsync();
        await SaveReview(job.Id);

        var savedJob = await JobsClient.GetJob(job.Id);
        savedJob.Review.Reason.Should().Be(configuredReason);
    }

    [Test]
    public async Task SelectOtherJobAndSave_SavesReviewAndOpensOtherJob()
    {
        const long JobId = 26;
        var otherJob = await ChangeReviewAndSelectOtherJob(JobId, 27);

        await ReviewSection.UnsavedReviewButton("Save").ClickAsync();

        await Expect(JobsPage.DetailsHeading).ToHaveTextAsync(otherJob.Title);
        var savedJob = await JobsClient.GetJob(JobId);
        savedJob.Review.Status.Should().Be(ReviewStatus.Applied);
        savedJob.Review.Note.Should().Be(NewNote);
    }

    [Test]
    public async Task SelectOtherJobAndDiscard_KeepsSavedReviewAndOpensOtherJob()
    {
        const long JobId = 28;
        var otherJob = await ChangeReviewAndSelectOtherJob(JobId, 29);

        await ReviewSection.UnsavedReviewButton("Discard").ClickAsync();

        await Expect(JobsPage.DetailsHeading).ToHaveTextAsync(otherJob.Title);
        var savedJob = await JobsClient.GetJob(JobId);
        savedJob.Review.Status.Should().Be(ReviewStatus.New);
        savedJob.Review.Note.Should().Be(ExistingNote);
    }

    [Test]
    public async Task SelectOtherJobAndGoBack_KeepsJobAndChanges()
    {
        const long JobId = 30;
        var job = await JobsClient.GetJob(JobId);
        await ChangeReviewAndSelectOtherJob(JobId, 31);

        await ReviewSection.UnsavedReviewButton("Back").ClickAsync();

        await Expect(ReviewSection.UnsavedReviewWindow).ToBeHiddenAsync();
        await Expect(JobsPage.DetailsHeading).ToHaveTextAsync(job.Title);
        await Expect(ReviewSection.Applied).ToHaveAttributeAsync("aria-pressed", "true");
        await Expect(ReviewSection.Note).ToHaveValueAsync(NewNote);
    }

    [Test]
    [Arguments("Save", ReviewStatus.Applied, NewNote, 40, 41)]
    [Arguments("Discard", ReviewStatus.New, ExistingNote, 42, 43)]
    public async Task GoBackWithUnsavedReview_OpensPreviousJob(
        string answer, ReviewStatus expectedStatus, string expectedNote, long jobId, long previousJobId)
    {
        var previousJob = await ChangeReviewAndGoBack(jobId, previousJobId);

        await ReviewSection.UnsavedReviewButton(answer).ClickAsync();

        await Expect(JobsPage.DetailsHeading).ToHaveTextAsync(previousJob.Title);
        await Expect(Page).ToHaveURLAsync(AddressOf(previousJob));
        var savedJob = await JobsClient.GetJob(jobId);
        savedJob.Review.Status.Should().Be(expectedStatus);
        savedJob.Review.Note.Should().Be(expectedNote);
    }

    [Test]
    public async Task GoBackWithUnsavedReviewAndStay_KeepsJobChangesAddressAndHistory()
    {
        const long JobId = 44;
        var job = await JobsClient.GetJob(JobId);
        var previousJob = await ChangeReviewAndGoBack(JobId, 45);

        await ReviewSection.UnsavedReviewButton("Back").ClickAsync();

        await Expect(ReviewSection.UnsavedReviewWindow).ToBeHiddenAsync();
        await Expect(Page).ToHaveURLAsync(AddressOf(job));
        await Expect(JobsPage.DetailsHeading).ToHaveTextAsync(job.Title);
        await Expect(ReviewSection.Applied).ToHaveAttributeAsync("aria-pressed", "true");
        await Expect(ReviewSection.Note).ToHaveValueAsync(NewNote);

        await Page.GoBackAsync();
        await ReviewSection.UnsavedReviewButton("Discard").ClickAsync();
        await Expect(JobsPage.DetailsHeading).ToHaveTextAsync(previousJob.Title);
    }

    [Test]
    public async Task DoubleClickOtherJobWithUnsavedReview_KeepsWindowOpen()
    {
        const long JobId = 38;
        var otherJob = await JobsClient.GetJob(39);
        await OpenJobWithReview(JobId, ReviewStatus.New);
        await ReviewSection.Applied.ClickAsync();

        await JobsPage.CardOf(otherJob.Title).DblClickAsync();

        // A trial click waits until the window stops moving, so a window that is closing does not pass.
        await ReviewSection.UnsavedReviewButton("Back").ClickAsync(new LocatorClickOptions { Trial = true, Timeout = 3000 });
        await Expect(ReviewSection.UnsavedReviewWindow).ToBeVisibleAsync();
    }

    [Test]
    [Arguments(null, 2, 33)]
    [Arguments("First line\nSecond line\nThird line", 4, 34)]
    public async Task OpenJob_NoteFieldFitsNoteAndOneMoreLine(string? note, int expectedLines, long jobId)
    {
        await OpenJobWithReview(jobId, ReviewStatus.New, note);

        var visibleLines = await ReviewSection.GetVisibleNoteLines();

        visibleLines.Should().BeApproximately(expectedLines, LinesPrecision);
    }

    [Test]
    public async Task OpenJobWithWrappedNote_NoteFieldFitsNoteAndOneMoreLine()
    {
        const long JobId = 35;
        var singleLineNote = string.Join(' ', Enumerable.Repeat("relocation", 30));
        await OpenJobWithReview(JobId, ReviewStatus.New, singleLineNote);

        var visibleLines = await ReviewSection.GetVisibleNoteLines();

        // With no height of its own, the field reports the height of the wrapped text.
        var textLines = await ReviewSection.Note.EvaluateAsync<double>(
            "note => { note.style.height = '0'; return note.scrollHeight / parseFloat(getComputedStyle(note).lineHeight); }");

        textLines.Should().BeGreaterThan(2, "the note must wrap");
        visibleLines.Should().BeApproximately(textLines + 1, LinesPrecision);
    }

    [Test]
    public async Task OpenJobWithLongNote_NoteFieldHasMaximumHeight()
    {
        const long JobId = 36;
        var noteOverMaximum = string.Join('\n', Enumerable.Range(1, MaximumNoteLines + 5));
        await OpenJobWithReview(JobId, ReviewStatus.New, noteOverMaximum);

        var visibleLines = await ReviewSection.GetVisibleNoteLines();

        visibleLines.Should().BeApproximately(MaximumNoteLines, LinesPrecision);
    }

    [Test]
    public async Task DragNoteField_StopsAtMaximumHeight()
    {
        const long JobId = 37;
        const int FartherThanMaximum = 2000;
        await OpenJobWithReview(JobId, ReviewStatus.New);
        await ReviewSection.Note.ScrollIntoViewIfNeededAsync();
        var noteField = await ReviewSection.Note.BoundingBoxAsync();
        var resizeHandle = (X: noteField!.X + noteField.Width - 4, Y: noteField.Y + noteField.Height - 4);

        await Page.Mouse.MoveAsync(resizeHandle.X, resizeHandle.Y);
        await Page.Mouse.DownAsync();
        await Page.Mouse.MoveAsync(resizeHandle.X, resizeHandle.Y + FartherThanMaximum, new MouseMoveOptions { Steps = 5 });
        await Page.Mouse.UpAsync();

        var visibleLines = await ReviewSection.GetVisibleNoteLines();
        visibleLines.Should().BeApproximately(MaximumNoteLines, LinesPrecision);
    }

    [Test]
    public async Task ReloadPageWithUnsavedReview_BrowserWarns()
    {
        const long JobId = 32;
        await OpenJobWithReview(JobId, ReviewStatus.New);
        await ReviewSection.Applied.ClickAsync();
        var dialogTypes = new List<string>();
        var acceptDialog = Task.CompletedTask;
        Page.Dialog += (_, dialog) =>
        {
            dialogTypes.Add(dialog.Type);
            acceptDialog = dialog.AcceptAsync();
        };

        await Page.ReloadAsync();
        await acceptDialog;

        dialogTypes.Should().Equal(DialogType.BeforeUnload);
    }

    [Test]
    public async Task SkipReasons_AreShownInApiOrder()
    {
        const long JobId = 24;
        var job = await JobsClient.GetJob(JobId);
        var options = await OptionsClient.GetOptions();
        options.SkipReasons.Should().NotBeEmpty();

        await JobsPage.CardOf(job.Title).ClickAsync();

        await Expect(ReviewSection.SkipReasons).ToHaveTextAsync(options.SkipReasons);
    }

    // Not in parallel: reviews saved by other tests would change the filtered lists.
    [Test]
    [NotInParallel]
    public async Task ReviewedJobOutsideFilter_StaysInListUntilFilterChanges()
    {
        const long JobId = 25;
        var job = await JobsClient.GetJob(JobId);
        var filterBar = new FilterBar(Page);
        var newJobs = await JobsClient.GetJobs(reviewStatus: ["new"]);
        await filterBar.ToggleAsync(filterBar.ReviewStatus, "new");
        await ExpectListShows(newJobs);

        await JobsPage.CardOf(job.Title).ClickAsync();
        await ReviewSection.Applied.ClickAsync();
        await ReviewSection.Save.ClickAsync();

        await ExpectStatus(job, ReviewStatus.Applied);
        await ExpectListShows(newJobs);

        var newAndSkippedJobs = await JobsClient.GetJobs(reviewStatus: ["new", "skipped"]);
        await filterBar.ToggleAsync(filterBar.ReviewStatus, "skipped");

        newAndSkippedJobs.Items.Should().NotContain(item => item.Id == JobId);
        await ExpectListShows(newAndSkippedJobs);
    }

    // Not in parallel: reviews saved by other tests would change the sorted list.
    [Test]
    [NotInParallel]
    public async Task ReviewJobInListSortedByReviewStatus_JobKeepsPlaceUntilReload()
    {
        const long JobId = 46;
        var job = await JobsClient.GetJob(JobId);
        var otherJob = await JobsClient.GetJob(47);
        var jobsBeforeReview = await JobsClient.GetJobs(sort: "reviewStatus");
        await new SortBar(Page).ChooseAsync("Review status");
        await ExpectListShows(jobsBeforeReview);

        await JobsPage.CardOf(job.Title).ClickAsync();
        await ReviewSection.Applied.ClickAsync();
        await ReviewSection.Save.ClickAsync();
        await ExpectStatus(job, ReviewStatus.Applied);
        await ExpectListShows(jobsBeforeReview);

        await JobsPage.CardOf(otherJob.Title).ClickAsync();
        await Expect(JobsPage.DetailsHeading).ToHaveTextAsync(otherJob.Title);
        await Page.GoBackAsync();
        await Expect(JobsPage.DetailsHeading).ToHaveTextAsync(job.Title);
        await ExpectListShows(jobsBeforeReview);

        await Page.ReloadAsync();

        var jobsAfterReview = await JobsClient.GetJobs(sort: "reviewStatus");
        jobsAfterReview.Items.Select(item => item.Id).Should().NotEqual(jobsBeforeReview.Items.Select(item => item.Id));
        await ExpectListShows(jobsAfterReview);
    }

    [Test]
    public async Task ChangeOrderWithUnsavedReview_KeepsChanges()
    {
        const long JobId = 48;
        var job = await OpenJobWithReview(JobId, ReviewStatus.New);
        await ReviewSection.Applied.ClickAsync();
        await ReviewSection.Note.FillAsync(NewNote);

        await new SortBar(Page).ChooseAsync("Company");

        await Expect(Page).ToHaveURLAsync($"{AddressOf(job)}?sort=company");
        await Expect(ReviewSection.UnsavedReviewWindow).ToBeHiddenAsync();
        await Expect(ReviewSection.Applied).ToHaveAttributeAsync("aria-pressed", "true");
        await Expect(ReviewSection.Note).ToHaveValueAsync(NewNote);
    }

    /// <summary>
    /// Saves a review through the API, then opens the job on the page.
    /// </summary>
    private async Task<JobDetail> OpenJobWithReview(long jobId, ReviewStatus status, string? note = ExistingNote)
    {
        string? reason = null;

        if (status == ReviewStatus.Skipped)
        {
            var options = await OptionsClient.GetOptions();
            reason = options.SkipReasons[0];
        }

        await JobsClient.UpdateReview(jobId, new UpdateReviewRequest(status, reason, note));
        var job = await JobsClient.GetJob(jobId);

        // The list was loaded before the review was saved.
        await Page.ReloadAsync();
        await JobsPage.CardOf(job.Title).ClickAsync();

        return job;
    }

    /// <summary>
    /// Changes the status and the note of a new job without saving, then selects the other job.
    /// </summary>
    private async Task<JobDetail> ChangeReviewAndSelectOtherJob(long jobId, long otherJobId)
    {
        var otherJob = await JobsClient.GetJob(otherJobId);
        await OpenJobWithReview(jobId, ReviewStatus.New);
        await ReviewSection.Applied.ClickAsync();
        await ReviewSection.Note.FillAsync(NewNote);

        await JobsPage.CardOf(otherJob.Title).ClickAsync();
        await Expect(ReviewSection.UnsavedReviewWindow).ToBeVisibleAsync();

        return otherJob;
    }

    /// <summary>
    /// Opens the previous job and then the other one, changes its status and note without saving, and presses Back in the browser.
    /// </summary>
    private async Task<JobDetail> ChangeReviewAndGoBack(long jobId, long previousJobId)
    {
        await JobsClient.UpdateReview(jobId, new UpdateReviewRequest(ReviewStatus.New, null, ExistingNote));
        var job = await JobsClient.GetJob(jobId);
        var previousJob = await OpenJobWithReview(previousJobId, ReviewStatus.New);
        await Expect(JobsPage.DetailsHeading).ToHaveTextAsync(previousJob.Title);
        await JobsPage.CardOf(job.Title).ClickAsync();
        await ReviewSection.Applied.ClickAsync();
        await ReviewSection.Note.FillAsync(NewNote);

        await Page.GoBackAsync();
        await Expect(ReviewSection.UnsavedReviewWindow).ToBeVisibleAsync();

        return previousJob;
    }

    /// <summary>
    /// Presses Save and waits for the API's answer, for changes that the status does not show.
    /// </summary>
    private async Task SaveReview(long jobId) =>
        await Page.RunAndWaitForResponseAsync(
            () => ReviewSection.Save.ClickAsync(),
            response => response.Url.EndsWith($"/api/jobs/{jobId}/review", StringComparison.Ordinal) && response.Ok);

    /// <summary>
    /// Checks the status in the details, on the job's card and in the API.
    /// </summary>
    private async Task ExpectStatus(JobDetail job, ReviewStatus status)
    {
        var statusText = JobsPage.TextOf(status);
        var detailsTag = JobsPage.Details.Locator(".tags").GetByText(statusText, new LocatorGetByTextOptions { Exact = true });
        var cardTag = JobsPage.CardOf(job.Title).GetByText(statusText, new LocatorGetByTextOptions { Exact = true });

        await Expect(detailsTag).ToBeVisibleAsync();
        await Expect(cardTag).ToBeVisibleAsync();
        var savedJob = await JobsClient.GetJob(job.Id);
        savedJob.Review.Status.Should().Be(status);
    }
}
