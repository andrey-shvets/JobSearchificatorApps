namespace JobCollector.Browser;

/// <summary>
/// Settings of the browser, configuration section <c>Browser</c>.
/// </summary>
public sealed class BrowserOptions
{
    public const string SectionKey = "Browser";

    /// <summary>
    /// Whether the browser runs without a visible window.
    /// </summary>
    public bool Headless { get; set; }

    /// <summary>
    /// Installed browser to use: <c>chrome</c> or <c>msedge</c>. Empty: Playwright's own Chromium.
    /// </summary>
    public string Channel { get; set; } = string.Empty;

    /// <summary>
    /// Folder where the browser keeps its cookies and logins between runs. It must not be the folder of a browser in daily use.
    /// Empty: each run starts without any.
    /// </summary>
    public string UserDataFolder { get; set; } = string.Empty;

    /// <summary>
    /// CSS selector of the button that closes a popup covering the page, from <c>selectors.json</c>. Empty: popups are not closed.
    /// </summary>
    public string PopupCloseButton { get; set; } = string.Empty;
}
