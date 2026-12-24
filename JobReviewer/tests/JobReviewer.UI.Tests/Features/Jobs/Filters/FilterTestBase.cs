using JobReviewer.Api.Features.Jobs;
using JobReviewer.UI.Tests.Infrastructure;

namespace JobReviewer.UI.Tests.Features.Jobs.Filters;

public abstract class FilterTestBase(Site site) : JobsTestBase(site)
{
    protected FilterBar FilterBar => field ??= new FilterBar(Page);

    /// <summary>
    /// Checks that the list shows exactly <paramref name="filteredJobs"/>, the API's result for the same filter.
    /// </summary>
    protected async Task ExpectListShows(PagedResponse<JobListItem> filteredJobs)
    {
        var allJobs = await JobsClient.GetJobs();
        filteredJobs.TotalCount.Should().BeInRange(1, allJobs.TotalCount - 1, "the filter must match some of the test jobs, not all");

        await Expect(JobsPage.CardTitles).ToHaveTextAsync(filteredJobs.Items.Select(job => job.Title));
    }
}
