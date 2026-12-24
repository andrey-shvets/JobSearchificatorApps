using JobReviewer.UI.Tests.Infrastructure;

namespace JobReviewer.UI.Tests.Features.Jobs.Filters;

[ClassDataSource<Site>(Shared = SharedType.PerTestSession)]
public class ReviewStatusFilterTests(Site site) : FilterTestBase(site)
{
    [Test]
    [Arguments("applied")]
    [Arguments("applied", "skipped")]
    public async Task ReviewStatus_ShowsJobsWithSelectedStatuses(params string[] reviewStatuses)
    {
        var filteredJobs = await JobsClient.GetJobs(reviewStatus: reviewStatuses);

        await FilterBar.ToggleAsync(FilterBar.ReviewStatus, reviewStatuses);

        await ExpectListShows(filteredJobs);
    }
}
