using Microsoft.Playwright;

namespace JobReviewer.UI.Tests.Features.Jobs.Filters;

/// <summary>
/// The filters above the job list.
/// </summary>
public sealed class FilterBar(IPage page)
{
    public ILocator Title => Bar.GetByRole(AriaRole.Textbox, new LocatorGetByRoleOptions { Name = "Title contains" });

    public ILocator ClearTitle => Bar.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Clear title" });

    public ILocator Verdict => ChoiceFilter("Verdict");

    public ILocator TitleType => ChoiceFilter("Title type");

    public ILocator WorkplaceType => ChoiceFilter("Workplace type");

    public ILocator ReviewStatus => ChoiceFilter("Review status");

    public ILocator FetchedFrom => Bar.GetByLabel("Fetched from");

    public ILocator FetchedTo => Bar.GetByLabel("Fetched to");

    /// <summary>
    /// The choices of the open filter.
    /// </summary>
    public ILocator Choices => page.GetByRole(AriaRole.Option);

    private ILocator Bar => page.GetByRole(AriaRole.Search, new PageGetByRoleOptions { Name = "Job filters" });

    /// <summary>
    /// Selects the choices, or clears those already selected.
    /// </summary>
    public async Task ToggleAsync(ILocator choiceFilter, params string[] choices)
    {
        await choiceFilter.ClickAsync();

        foreach (var choice in choices)
            await page.GetByRole(AriaRole.Option, new PageGetByRoleOptions { Name = choice, Exact = true }).ClickAsync();

        await page.Keyboard.PressAsync("Escape");

        // The list closes with an animation; a click during it would not reopen the list.
        await Choices.First.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Hidden, Timeout = 5000 });
    }

    private ILocator ChoiceFilter(string label) => Bar.GetByRole(AriaRole.Combobox, new LocatorGetByRoleOptions { Name = label });
}
