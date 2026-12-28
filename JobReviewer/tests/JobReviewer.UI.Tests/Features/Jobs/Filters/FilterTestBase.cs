using JobReviewer.UI.Tests.Infrastructure;
using JobSearch.Data.Jobs;

namespace JobReviewer.UI.Tests.Features.Jobs.Filters;

public abstract class FilterTestBase(Site site) : JobsTestBase(site)
{
    protected FilterBar FilterBar => field ??= new FilterBar(Page);

    /// <summary>
    /// Also checks that the filter matches some of the test jobs, not all.
    /// </summary>
    protected override async Task ExpectListShows(PagedResponse<JobListItem> jobs)
    {
        var allJobs = await JobsClient.GetJobs();
        jobs.TotalCount.Should().BeInRange(1, allJobs.TotalCount - 1, "the filter must match some of the test jobs, not all");

        await base.ExpectListShows(jobs);
    }
}
