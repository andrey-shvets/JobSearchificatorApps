using JobReviewer.UI.Tests.Infrastructure;

namespace JobReviewer.UI.Tests.Features.Jobs.Filters;

[ClassDataSource<Site>(Shared = SharedType.PerTestSession)]
public class CombinedFiltersTests(Site site) : FilterTestBase(site)
{
    private const string Title = "engineer";

    private const string Verdict = "stretch";

    private const string FetchedFrom = "2026-12-14";

    [Test]
    public async Task SeveralFilters_ShowsJobsThatMatchAll()
    {
        var filteredJobs = await JobsClient.GetJobs(title: Title, verdict: [Verdict], fetchedFrom: FetchedFrom);

        await SetFilters();

        await ExpectListShows(filteredJobs);
    }

    [Test]
    public async Task Filter_HeaderShowsFilteredCount()
    {
        var filteredJobs = await JobsClient.GetJobs(verdict: [Verdict]);

        await FilterBar.ToggleAsync(FilterBar.Verdict, Verdict);

        await Expect(JobsPage.Header).ToContainTextAsync($"Showing {filteredJobs.Items.Count} of {filteredJobs.TotalCount}");
    }

    [Test]
    public async Task ClearFilters_ShowsAllJobs()
    {
        var allJobs = await JobsClient.GetJobs();
        var filteredJobs = await JobsClient.GetJobs(title: Title, verdict: [Verdict], fetchedFrom: FetchedFrom);
        await SetFilters();
        await ExpectListShows(filteredJobs);

        await FilterBar.Title.ClearAsync();
        await FilterBar.ToggleAsync(FilterBar.Verdict, Verdict);
        await FilterBar.FetchedFrom.ClearAsync();

        await Expect(JobsPage.CardTitles).ToHaveTextAsync(allJobs.Items.Select(job => job.Title));
    }

    [Test]
    public async Task FilterOutSelectedJob_DetailsStayOpen()
    {
        var job = await JobsClient.GetJob(TestJobs.Skipped);
        var otherJobs = await JobsClient.GetJobs(verdict: [Verdict]);
        await JobsPage.CardOf(job.Title).ClickAsync();

        await FilterBar.ToggleAsync(FilterBar.Verdict, Verdict);

        await ExpectListShows(otherJobs);
        await Expect(JobsPage.CardOf(job.Title)).ToHaveCountAsync(0);
        await Expect(JobsPage.DetailsHeading).ToHaveTextAsync(job.Title);
    }

    private async Task SetFilters()
    {
        await FilterBar.Title.FillAsync(Title);
        await FilterBar.ToggleAsync(FilterBar.Verdict, Verdict);
        await FilterBar.FetchedFrom.FillAsync(FetchedFrom);
    }
}
