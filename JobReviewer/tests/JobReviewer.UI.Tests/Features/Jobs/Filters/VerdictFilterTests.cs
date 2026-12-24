using JobReviewer.UI.Tests.Infrastructure;

namespace JobReviewer.UI.Tests.Features.Jobs.Filters;

[ClassDataSource<Site>(Shared = SharedType.PerTestSession)]
public class VerdictFilterTests(Site site) : FilterTestBase(site)
{
    [Test]
    [Arguments("strong")]
    [Arguments("strong", "weak")]
    [Arguments("none")]
    public async Task Verdict_ShowsJobsWithSelectedVerdicts(params string[] verdicts)
    {
        var filteredJobs = await JobsClient.GetJobs(verdict: verdicts);

        await FilterBar.ToggleAsync(FilterBar.Verdict, verdicts);

        await ExpectListShows(filteredJobs);
    }
}
