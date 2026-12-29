using JobCollector.Browser;
using JobCollector.Collecting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace JobCollector.UI.Tests;

/// <summary>
/// Opens pages of a local web server in the real browser, without a window.
/// </summary>
public class PlaywrightPageLoaderTests
{
    [Test]
    public async Task Load_RedirectedLink_ReturnsFinalAddress()
    {
        await using var site = await StartSiteAsync("<html><body>Target</body></html>");
        await using var pageLoader = CreatePageLoader();
        var siteAddress = site.Urls.Single();

        var page = await pageLoader.LoadAsync($"{siteAddress}/short", CancellationToken.None);

        page.Address.Should().Be(new Uri($"{siteAddress}/target"));
        page.Html.Should().Contain("Target");
    }

    [Test]
    public async Task Load_PageWithScript_ReturnsHtmlAfterScript()
    {
        await using var site = await StartSiteAsync("""
            <html><body><p id="text"></p><script>document.getElementById('text').textContent = 'set by ' + 'script';</script></body></html>
            """);

        await using var pageLoader = CreatePageLoader();

        var page = await pageLoader.LoadAsync($"{site.Urls.Single()}/target", CancellationToken.None);

        page.Html.Should().Contain("""<p id="text">set by script</p>""");
    }

    [Test]
    [Repeat(2)]
    public async Task Load_PageReloadsAfterLoading_ReturnsPage()
    {
        // Reloads itself twice, each time as soon as it is loaded. Repeated, because the error depends on the timing.
        await using var site = await StartSiteAsync("""
            <html><body><script>
              const loads = Number(sessionStorage.getItem('loads') ?? 0) + 1;
              sessionStorage.setItem('loads', loads);
              if (loads < 3) window.onload = () => location.reload();
            </script>Target</body></html>
            """);

        await using var pageLoader = CreatePageLoader();

        var page = await pageLoader.LoadAsync($"{site.Urls.Single()}/target", CancellationToken.None);

        page.Html.Should().Contain("Target");
    }

    [Test]
    public async Task Load_PopupAppears_ClosesIt()
    {
        // Like on LinkedIn, the page has a hidden popup with the same button, and shows the other one after loading.
        await using var site = await StartSiteAsync("""
            <html><body>
              <div hidden><button class="close">Close</button></div>
              <div id="popup" hidden><button class="close" onclick="document.getElementById('popup').remove()">Close</button></div>
              <script>setTimeout(() => document.getElementById('popup').hidden = false, 300);</script>
            </body></html>
            """);

        await using var pageLoader = CreatePageLoader(popupCloseButton: ".close");

        var page = await pageLoader.LoadAsync($"{site.Urls.Single()}/target", CancellationToken.None);

        page.Html.Should().NotContain("""id="popup""");
    }

    [Test]
    public async Task Load_NoPopup_ReturnsPage()
    {
        await using var site = await StartSiteAsync("<html><body>Target</body></html>");
        await using var pageLoader = CreatePageLoader(popupCloseButton: ".close");

        var page = await pageLoader.LoadAsync($"{site.Urls.Single()}/target", CancellationToken.None);

        page.Html.Should().Contain("Target");
    }

    [Test]
    public async Task Load_UserDataFolder_KeepsDataBetweenRuns()
    {
        var userDataFolder = Directory.CreateTempSubdirectory("JobCollector.Tests");

        try
        {
            var secondPage = await LoadInTwoRunsAsync(userDataFolder.FullName);

            secondPage.Html.Should().Contain("Visit 2");
        }
        finally
        {
            userDataFolder.Delete(recursive: true);
        }
    }

    [Test]
    public async Task Load_NoUserDataFolder_StartsEachRunEmpty()
    {
        var secondPage = await LoadInTwoRunsAsync(userDataFolder: string.Empty);

        secondPage.Html.Should().Contain("Visit 1");
    }

    [Test]
    public async Task Load_UnknownChannel_Stops()
    {
        await using var pageLoader = new PlaywrightPageLoader(Options.Create(new BrowserOptions { Headless = true, Channel = "unknown" }));

        var load = () => pageLoader.LoadAsync("http://127.0.0.1/", CancellationToken.None);

        await load.Should().ThrowAsync<RunStoppedException>().WithMessage("*channel*");
    }

    /// <summary>
    /// Opens a page that counts its visits, with a new page loader each time, and returns the second result.
    /// </summary>
    private static async Task<LoadedPage> LoadInTwoRunsAsync(string userDataFolder)
    {
        await using var site = await StartSiteAsync("""
            <html><body><p id="text"></p><script>
              const visits = Number(localStorage.getItem('visits') ?? 0) + 1;
              localStorage.setItem('visits', visits);
              document.getElementById('text').textContent = `Visit ${visits}`;
            </script></body></html>
            """);

        var browserOptions = Options.Create(new BrowserOptions { Headless = true, UserDataFolder = userDataFolder });
        var link = $"{site.Urls.Single()}/target";

        await using (var firstPageLoader = new PlaywrightPageLoader(browserOptions))
            await firstPageLoader.LoadAsync(link, CancellationToken.None);

        await using var secondPageLoader = new PlaywrightPageLoader(browserOptions);

        return await secondPageLoader.LoadAsync(link, CancellationToken.None);
    }

    private static PlaywrightPageLoader CreatePageLoader(string popupCloseButton = "") =>
        new(Options.Create(new BrowserOptions { Headless = true, PopupCloseButton = popupCloseButton }));

    private static async Task<WebApplication> StartSiteAsync(string html)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        var site = builder.Build();
        site.MapGet("/short", () => Results.Redirect("/target"));
        site.MapGet("/target", () => Results.Content(html, "text/html"));
        await site.StartAsync();

        return site;
    }
}
