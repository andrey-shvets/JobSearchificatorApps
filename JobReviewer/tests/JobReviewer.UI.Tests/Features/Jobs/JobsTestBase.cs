using JobReviewer.Api.Features.Jobs;
using JobReviewer.UI.Tests.Infrastructure;
using Microsoft.Playwright;
using TUnit.Playwright;

namespace JobReviewer.UI.Tests.Features.Jobs;

/// <summary>
/// Opens the jobs page of the shared site before each test.
/// </summary>
public abstract class JobsTestBase(Site site) : PageTest
{
    protected Site Site { get; } = site;

    protected IJobsApi JobsClient { get; } = site.ApiServer.ClientFor<IJobsApi>();

    protected JobsPage JobsPage => field ??= new JobsPage(Page);

    // The page shows local time; UTC makes it comparable with the API's values.
    public override BrowserNewContextOptions ContextOptions(TestContext testContext) => new() { TimezoneId = "UTC" };

    [Before(Test)]
    public async Task OpenPage() => await Page.GotoAsync(Site.Url);

    protected string AddressOf(JobDetail job) => Site.Url + JobsPage.PathOf(job);

    /// <summary>
    /// Checks that the list shows exactly <paramref name="jobs"/>, the API's result for the same filter.
    /// </summary>
    protected virtual async Task ExpectListShows(PagedResponse<JobListItem> jobs)
    {
        await Expect(JobsPage.CardTitles).ToHaveTextAsync(jobs.Items.Select(job => job.Title));
        await Expect(JobsPage.Header).ToContainTextAsync($"Showing {jobs.Items.Count} of {jobs.TotalCount}");
    }
}
