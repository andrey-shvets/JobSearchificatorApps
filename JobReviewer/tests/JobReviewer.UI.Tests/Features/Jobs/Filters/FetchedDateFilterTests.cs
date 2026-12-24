using JobReviewer.UI.Tests.Infrastructure;

namespace JobReviewer.UI.Tests.Features.Jobs.Filters;

[ClassDataSource<Site>(Shared = SharedType.PerTestSession)]
public class FetchedDateFilterTests(Site site) : FilterTestBase(site)
{
    // The test jobs were fetched from 2026-12-11 to 2026-12-20.
    [Test]
    [Arguments("2026-12-18", null)]
    [Arguments(null, "2026-12-15")]
    [Arguments("2026-12-14", "2026-12-16")]
    public async Task FetchedDate_ShowsJobsFetchedInRange(string? from, string? to)
    {
        var filteredJobs = await JobsClient.GetJobs(fetchedFrom: from, fetchedTo: to);

        if (from is not null)
            await FilterBar.FetchedFrom.FillAsync(from);

        if (to is not null)
            await FilterBar.FetchedTo.FillAsync(to);

        await ExpectListShows(filteredJobs);
    }
}
