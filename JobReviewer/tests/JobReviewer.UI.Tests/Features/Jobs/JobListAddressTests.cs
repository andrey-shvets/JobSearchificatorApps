using JobReviewer.Api.Features.Jobs;
using JobReviewer.UI.Tests.Features.Jobs.Filters;
using JobReviewer.UI.Tests.Infrastructure;
using Microsoft.Playwright;

namespace JobReviewer.UI.Tests.Features.Jobs;

/// <summary>
/// The filters and the order of the job list in the address of the page.
/// </summary>
[ClassDataSource<Site>(Shared = SharedType.PerTestSession)]
public class JobListAddressTests(Site site) : JobsTestBase(site)
{
    private const string Title = "engineer";

    private const string Verdict = "stretch";

    private const string FetchedFrom = "2026-12-14";

    private const string FetchedTo = "2026-12-20";

    private FilterBar FilterBar => field ??= new FilterBar(Page);

    private SortBar SortBar => field ??= new SortBar(Page);

    [Test]
    public async Task ReloadPage_KeepsFiltersOrderAndOpenJob()
    {
        var filteredJobs = await GetFilteredJobs();
        var openJob = await JobsClient.GetJob(filteredJobs.Items[0].Id);
        await SetFiltersAndOrder();
        await ExpectListShows(filteredJobs);
        await JobsPage.CardOf(openJob.Title).ClickAsync();
        await Expect(JobsPage.DetailsHeading).ToHaveTextAsync(openJob.Title);

        await Page.ReloadAsync();

        await ExpectListShows(filteredJobs);
        await ExpectFiltersAndOrder();
        await Expect(JobsPage.DetailsHeading).ToHaveTextAsync(openJob.Title);
        await Expect(JobsPage.SelectedCard).ToContainTextAsync(openJob.Title);
    }

    [Test]
    public async Task OpenCardInNewTab_ShowsSameList()
    {
        var filteredJobs = await GetFilteredJobs();
        var job = filteredJobs.Items[0];
        await SetFiltersAndOrder();
        await ExpectListShows(filteredJobs);

        var newTab = await Context.RunAndWaitForPageAsync(
            () => JobsPage.CardOf(job.Title).ClickAsync(new LocatorClickOptions { Modifiers = [KeyboardModifier.ControlOrMeta] }),
            new BrowserContextRunAndWaitForPageOptions { Timeout = 5000 });

        var newTabPage = new JobsPage(newTab);
        await Expect(newTabPage.DetailsHeading).ToHaveTextAsync(job.Title);
        await Expect(newTabPage.CardTitles).ToHaveTextAsync(filteredJobs.Items.Select(item => item.Title));
    }

    [Test]
    public async Task GoBackAndForward_ShowsFiltersAndOrderOfEachStep()
    {
        var allJobs = await JobsClient.GetJobs();
        var filteredJobs = await GetFilteredJobs();
        var firstJob = await JobsClient.GetJob(TestJobs.AllFields);
        var secondJob = await JobsClient.GetJob(TestJobs.Skipped);
        await JobsPage.CardOf(firstJob.Title).ClickAsync();
        await Expect(JobsPage.DetailsHeading).ToHaveTextAsync(firstJob.Title);
        await JobsPage.CardOf(secondJob.Title).ClickAsync();
        await Expect(JobsPage.DetailsHeading).ToHaveTextAsync(secondJob.Title);
        await SetFiltersAndOrder();
        await ExpectListShows(filteredJobs);

        await Page.GoBackAsync();

        await Expect(JobsPage.DetailsHeading).ToHaveTextAsync(firstJob.Title);
        await ExpectListShows(allJobs);
        await Expect(FilterBar.Title).ToHaveValueAsync(string.Empty);
        await Expect(FilterBar.FetchedFrom).ToHaveValueAsync(string.Empty);
        await Expect(FilterBar.Verdict).Not.ToContainTextAsync(Verdict);
        await Expect(SortBar.SortBy).ToHaveTextAsync("Fetch date");

        await Page.GoForwardAsync();

        await Expect(JobsPage.DetailsHeading).ToHaveTextAsync(secondJob.Title);
        await ExpectListShows(filteredJobs);
        await ExpectFiltersAndOrder();
    }

    [Test]
    [Arguments("titleType", "Manager", "No jobs.")]
    [Arguments("reviewStatus", "unknown", "Could not load jobs.")]
    public async Task OpenLinkWithValueNotOffered_ShowsValueInFilterAndItCanBeCleared(string parameter, string value, string message)
    {
        var allJobs = await JobsClient.GetJobs();
        var filter = parameter == "titleType" ? FilterBar.TitleType : FilterBar.ReviewStatus;

        await Page.GotoAsync($"{Site.Url}?{parameter}={value}");

        await Expect(JobsPage.List).ToHaveTextAsync(message);
        await Expect(filter).ToContainTextAsync(value);

        await FilterBar.ToggleAsync(filter, value);

        await ExpectListShows(allJobs);
        await Expect(Page).ToHaveURLAsync(Site.Url);
    }

    [Test]
    public async Task ReturnToDefaultOrder_RemovesOrderFromAddress()
    {
        await SortBar.ChooseAsync("Company");
        await Expect(Page).ToHaveURLAsync($"{Site.Url}?sort=company");

        await SortBar.ChooseAsync("Fetch date");

        await Expect(Page).ToHaveURLAsync(Site.Url);
    }

    private Task<PagedResponse<JobListItem>> GetFilteredJobs() => JobsClient.GetJobs(
        title: Title,
        verdict: [Verdict],
        fetchedFrom: FetchedFrom,
        fetchedTo: FetchedTo,
        sort: "company",
        reverse: true);

    private async Task SetFiltersAndOrder()
    {
        await FilterBar.Title.FillAsync(Title);
        await FilterBar.ToggleAsync(FilterBar.Verdict, Verdict);
        await FilterBar.FetchedFrom.FillAsync(FetchedFrom);
        await FilterBar.FetchedTo.FillAsync(FetchedTo);
        await SortBar.ChooseAsync("Company");
        await SortBar.ReverseOrder.ClickAsync();
    }

    private async Task ExpectFiltersAndOrder()
    {
        await Expect(FilterBar.Title).ToHaveValueAsync(Title);
        await Expect(FilterBar.Verdict).ToContainTextAsync(Verdict);
        await Expect(FilterBar.FetchedFrom).ToHaveValueAsync(FetchedFrom);
        await Expect(FilterBar.FetchedTo).ToHaveValueAsync(FetchedTo);
        await Expect(SortBar.SortBy).ToHaveTextAsync("Company");
        await Expect(SortBar.ReverseOrder).ToHaveAttributeAsync("aria-pressed", "true");
    }
}
