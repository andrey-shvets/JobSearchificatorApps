using JobReviewer.UI.Tests.Features.Jobs.Filters;
using JobReviewer.UI.Tests.Features.Options;
using JobReviewer.UI.Tests.Infrastructure;
using JobSearch.Data.Jobs;
using Microsoft.Playwright;

namespace JobReviewer.UI.Tests.Features.Jobs;

/// <summary>
/// These tests save title types, so the class has its own site, and each test case that saves uses a different job.
/// </summary>
[ClassDataSource<Site>(Shared = SharedType.PerClass)]
public class JobTitleTypeTests(Site site) : JobsTestBase(site)
{
    private IOptionsApi OptionsClient { get; } = site.ApiServer.ClientFor<IOptionsApi>();

    private TitleTypeMenu TitleTypeMenu => field ??= new TitleTypeMenu(Page);

    [Test]
    [Arguments(12)]
    [Arguments(TestJobs.UnconfiguredTitleType)]
    public async Task ChooseTitleType_ShowsAndSavesTitleType(long jobId)
    {
        var job = await OpenJob(jobId);
        var options = await OptionsClient.GetOptions();
        var newTitleType = options.TitleTypeChoices.Last(titleType => titleType != job.Metadata.TitleType);

        await TitleTypeMenu.ChooseAsync(newTitleType);

        await ExpectTitleType(job, newTitleType);
    }

    [Test]
    [Arguments(TestJobs.AllFields)]
    [Arguments(TestJobs.UnconfiguredTitleType)]
    public async Task OpenMenu_ShowsConfiguredTitleTypes(long jobId)
    {
        var job = await OpenJob(jobId);
        var options = await OptionsClient.GetOptions();
        string[] currentTitleType = [.. options.TitleTypeChoices.Where(titleType => titleType == job.Metadata.TitleType)];

        await TitleTypeMenu.Button.ClickAsync(new LocatorClickOptions { Timeout = 5000 });

        await Expect(TitleTypeMenu.Button).ToHaveTextAsync(job.Metadata.TitleType);
        await Expect(TitleTypeMenu.Items).ToHaveTextAsync(options.TitleTypeChoices);
        await Expect(TitleTypeMenu.CheckedItem).ToHaveTextAsync(currentTitleType);
    }

    // Not in parallel: title types saved by other tests would change the filtered lists.
    [Test]
    [NotInParallel]
    public async Task ChangedJobOutsideFilter_StaysInListUntilFilterChanges()
    {
        const long JobId = 13;
        const string NewTitleType = "QA";
        const string OtherTitleType = "Other";
        var job = await JobsClient.GetJob(JobId);
        var filterBar = new FilterBar(Page);
        var jobsOfSameType = await JobsClient.GetJobs(titleType: [job.Metadata.TitleType]);
        await filterBar.ToggleAsync(filterBar.TitleType, job.Metadata.TitleType);
        await ExpectListShows(jobsOfSameType);

        await JobsPage.CardOf(job.Title).ClickAsync();
        await TitleTypeMenu.ChooseAsync(NewTitleType);

        await ExpectTitleType(job, NewTitleType);
        await ExpectListShows(jobsOfSameType);

        var jobsAfterFilterChange = await JobsClient.GetJobs(titleType: [job.Metadata.TitleType, OtherTitleType]);
        await filterBar.ToggleAsync(filterBar.TitleType, OtherTitleType);

        jobsAfterFilterChange.Items.Should().NotContain(item => item.Id == JobId);
        await ExpectListShows(jobsAfterFilterChange);
    }

    [Test]
    public async Task ChooseTitleTypeWithUnsavedReview_KeepsReviewChoiceAndNote()
    {
        const string NewNote = "Recruiter answered";
        const string NewTitleType = "Other";
        var reviewSection = new ReviewSection(Page);
        var job = await OpenJob(14);
        await reviewSection.Applied.ClickAsync();
        await reviewSection.Note.FillAsync(NewNote);

        await TitleTypeMenu.ChooseAsync(NewTitleType);

        await ExpectTitleType(job, NewTitleType);
        await Expect(reviewSection.Applied).ToHaveAttributeAsync("aria-pressed", "true");
        await Expect(reviewSection.Note).ToHaveValueAsync(NewNote);
    }

    private async Task<JobDetail> OpenJob(long jobId)
    {
        var job = await JobsClient.GetJob(jobId);
        await JobsPage.CardOf(job.Title).ClickAsync();

        return job;
    }

    /// <summary>
    /// Checks the title type in the details, on the job's card and in the API.
    /// </summary>
    private async Task ExpectTitleType(JobDetail job, string titleType)
    {
        var cardTag = JobsPage.CardOf(job.Title).GetByText(titleType, new LocatorGetByTextOptions { Exact = true });

        // The card changes after the save, the button at once.
        await Expect(cardTag).ToBeVisibleAsync();
        await Expect(TitleTypeMenu.Button).ToHaveTextAsync(titleType);
        var savedJob = await JobsClient.GetJob(job.Id);
        savedJob.Metadata.TitleType.Should().Be(titleType);
    }
}
