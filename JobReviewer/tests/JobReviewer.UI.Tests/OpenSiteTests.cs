using JobReviewer.UI.Tests.Infrastructure;
using Microsoft.Playwright;
using TUnit.Playwright;

namespace JobReviewer.UI.Tests;

[ClassDataSource<Site>(Shared = SharedType.PerTestSession)]
public class OpenSiteTests(Site site) : PageTest
{
    [Test]
    public async Task OpenSite_ShowsHeading()
    {
        await Page.GotoAsync(site.Url);

        var heading = Page.GetByRole(AriaRole.Heading, new PageGetByRoleOptions { Name = "Job Reviewer" });
        await Expect(heading).ToBeVisibleAsync();
    }
}
