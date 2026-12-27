using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace JobReviewer.UI.Tests.Features.Jobs;

/// <summary>
/// The button with the title type in the job details, and its menu.
/// </summary>
public sealed class TitleTypeMenu(IPage page)
{
    public ILocator Button => page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { NameRegex = new Regex("^Title type:") });

    public ILocator Items => page.GetByRole(AriaRole.Menuitemradio);

    public ILocator CheckedItem => page.GetByRole(AriaRole.Menuitemradio, new PageGetByRoleOptions { Checked = true });

    public async Task ChooseAsync(string titleType)
    {
        await Button.ClickAsync(new LocatorClickOptions { Timeout = 5000 });
        await page.GetByRole(AriaRole.Menuitemradio, new PageGetByRoleOptions { Name = titleType, Exact = true }).ClickAsync();
    }
}
