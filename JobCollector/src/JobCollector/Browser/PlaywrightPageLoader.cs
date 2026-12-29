using JobCollector.Collecting;
using Microsoft.Extensions.Options;
using Microsoft.Playwright;

namespace JobCollector.Browser;

/// <summary>
/// Loads pages in a browser that Playwright starts. All pages of a run share one browser context.
/// </summary>
public sealed class PlaywrightPageLoader(IOptions<BrowserOptions> options) : IPageLoader, IAsyncDisposable
{
    private IPlaywright? Playwright { get; set; }

    private IBrowserContext? Context { get; set; }

    private IPage? Page { get; set; }

    public async Task<LoadedPage> LoadAsync(string link, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            Page ??= await OpenBrowserAsync();
            await Page.GotoAsync(link);
            await ClosePopupAsync(Page);

            var html = await ReadHtmlAsync(Page);

            return new LoadedPage(new Uri(Page.Url), html);
        }
        catch (Exception exception) when (exception is PlaywrightException or TimeoutException)
        {
            throw new RunStoppedException($"The browser could not open {link}: {exception.Message}");
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (Context is not null)
            await Context.CloseAsync();

        Playwright?.Dispose();
    }

    /// <summary>
    /// Closes the popup, for example LinkedIn's login window. A page without one is normal, so nothing happens when it does not appear in time.
    /// </summary>
    private async Task ClosePopupAsync(IPage page)
    {
        const int MaxWaitInMilliseconds = 3000;

        if (string.IsNullOrEmpty(options.Value.PopupCloseButton))
            return;

        var visibleCloseButton = page.Locator(options.Value.PopupCloseButton).Filter(new LocatorFilterOptions { Visible = true }).First;

        try
        {
            await visibleCloseButton.ClickAsync(new LocatorClickOptions { Timeout = MaxWaitInMilliseconds });
        }
        catch (TimeoutException)
        {
            // No popup.
        }
    }

    /// <summary>
    /// Reads the HTML. Some LinkedIn pages load again right after they were loaded; then the HTML cannot be read until the page is ready.
    /// </summary>
    private static async Task<string> ReadHtmlAsync(IPage page)
    {
        const int MaxAttempts = 5;

        for (var attempt = 1; attempt < MaxAttempts; attempt++)
        {
            try
            {
                return await page.ContentAsync();
            }
            catch (PlaywrightException)
            {
                await page.WaitForLoadStateAsync(LoadState.Load);
            }
        }

        return await page.ContentAsync();
    }

    private async Task<IPage> OpenBrowserAsync()
    {
        Playwright = await Microsoft.Playwright.Playwright.CreateAsync();
        var userDataFolder = options.Value.UserDataFolder;

        // For an empty path Playwright uses a new temporary folder and deletes it at the end.
        Context = await Playwright.Chromium.LaunchPersistentContextAsync(
            string.IsNullOrEmpty(userDataFolder) ? string.Empty : Path.GetFullPath(userDataFolder),
            new BrowserTypeLaunchPersistentContextOptions
            {
                Headless = options.Value.Headless,
                Channel = string.IsNullOrEmpty(options.Value.Channel) ? null : options.Value.Channel,

                // English, because the selector of the employment type contains its English label.
                Locale = "en-US",
            });

        return await Context.NewPageAsync();
    }
}
