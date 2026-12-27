using Microsoft.Playwright;

namespace JobReviewer.UI.Tests.Features.Jobs;

/// <summary>
/// The controls above the job list that set its order.
/// </summary>
public sealed class SortBar(IPage page)
{
    public ILocator SortBy => page.GetByRole(AriaRole.Combobox, new PageGetByRoleOptions { Name = "Sort by" });

    public ILocator ReverseOrder => page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Reverse order" });

    public async Task ChooseAsync(string field)
    {
        await SortBy.ClickAsync(new LocatorClickOptions { Timeout = 5000 });
        await page.GetByRole(AriaRole.Option, new PageGetByRoleOptions { Name = field, Exact = true }).ClickAsync();

        // The list closes with an animation; a click during it would not reopen the list.
        await page.GetByRole(AriaRole.Option).First.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Hidden, Timeout = 5000 });
    }
}
