using JobReviewer.UI.Tests.Features.Jobs.Filters;
using JobReviewer.UI.Tests.Infrastructure;

namespace JobReviewer.UI.Tests.Features.Jobs;

[ClassDataSource<Site>(Shared = SharedType.PerTestSession)]
public class JobSortTests(Site site) : JobsTestBase(site)
{
    private SortBar SortBar => field ??= new SortBar(Page);

    [Test]
    [Arguments("Verdict", "verdict")]
    [Arguments("Title", "title")]
    [Arguments("Company", "company")]
    [Arguments("Location", "location")]
    [Arguments("Title type", "titleType")]
    [Arguments("Review status", "reviewStatus")]
    [Arguments("LinkedIn match", "linkedInMatch")]
    public async Task ChooseField_ShowsJobsInThatOrder(string field, string sort)
    {
        var sortedJobs = await JobsClient.GetJobs(sort: sort);

        await SortBar.ChooseAsync(field);

        await ExpectListShows(sortedJobs);
    }

    [Test]
    public async Task OpenPage_SortsByFetchDate()
    {
        await Expect(SortBar.SortBy).ToHaveTextAsync("Fetch date");
        await Expect(SortBar.ReverseOrder).ToHaveAttributeAsync("aria-pressed", "false");
    }

    [Test]
    public async Task ReverseOrder_ShowsJobsInReversedOrderAndBack()
    {
        var jobs = await JobsClient.GetJobs();
        var jobsInReversedOrder = await JobsClient.GetJobs(reverse: true);

        await SortBar.ReverseOrder.ClickAsync();
        await ExpectListShows(jobsInReversedOrder);
        await Expect(SortBar.ReverseOrder).ToHaveAttributeAsync("aria-pressed", "true");

        await SortBar.ReverseOrder.ClickAsync();
        await ExpectListShows(jobs);
        await Expect(SortBar.ReverseOrder).ToHaveAttributeAsync("aria-pressed", "false");
    }

    [Test]
    public async Task ChooseOtherField_StartsInNaturalOrder()
    {
        var jobsByReversedVerdict = await JobsClient.GetJobs(sort: "verdict", reverse: true);
        var jobsByCompany = await JobsClient.GetJobs(sort: "company");
        await SortBar.ChooseAsync("Verdict");
        await SortBar.ReverseOrder.ClickAsync();
        await ExpectListShows(jobsByReversedVerdict);

        await SortBar.ChooseAsync("Company");

        await ExpectListShows(jobsByCompany);
        await Expect(SortBar.ReverseOrder).ToHaveAttributeAsync("aria-pressed", "false");
    }

    [Test]
    public async Task SortAndFilter_ShowsFilteredJobsInThatOrder()
    {
        const string TitleType = "QA";
        var filterBar = new FilterBar(Page);
        var filteredJobs = await JobsClient.GetJobs(titleType: [TitleType], sort: "verdict");

        await SortBar.ChooseAsync("Verdict");
        await filterBar.ToggleAsync(filterBar.TitleType, TitleType);

        await ExpectListShows(filteredJobs);
    }

    [Test]
    public async Task ChangeOrderOfScrolledList_ShowsListFromTopAndKeepsOpenJob()
    {
        var job = await JobsClient.GetJob(TestJobs.AllFields);
        var jobsInReversedOrder = await JobsClient.GetJobs(reverse: true);
        await JobsPage.CardOf(job.Title).ClickAsync();
        await Expect(JobsPage.DetailsHeading).ToHaveTextAsync(job.Title);
        await JobsPage.Cards.Last.ScrollIntoViewIfNeededAsync();
        await Expect(JobsPage.Cards.First).Not.ToBeInViewportAsync();
        await Expect(SortBar.ReverseOrder).ToBeInViewportAsync();

        await SortBar.ReverseOrder.ClickAsync();

        await ExpectListShows(jobsInReversedOrder);
        await Expect(JobsPage.Cards.First).ToBeInViewportAsync();
        await Expect(JobsPage.CardOf(job.Title)).ToHaveCountAsync(0);
        await Expect(JobsPage.DetailsHeading).ToHaveTextAsync(job.Title);
    }
}
