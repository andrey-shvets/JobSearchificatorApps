using JobReviewer.UI.Tests.Features.Jobs;
using JobReviewer.UI.Tests.Infrastructure;
using Microsoft.Playwright;

namespace JobReviewer.UI.Tests.Features.Version;

[ClassDataSource<Site>(Shared = SharedType.PerTestSession)]
public class VersionTests(Site site) : JobsTestBase(site)
{
    [Test]
    public async Task Header_ShowsVersionFromApi()
    {
        var versionClient = Site.ApiServer.ClientFor<IVersionApi>();
        var response = await versionClient.GetVersion();

        var version = JobsPage.Header.GetByText($"v{response.Version}", new LocatorGetByTextOptions { Exact = true });

        await Expect(version).ToBeVisibleAsync();
    }
}
