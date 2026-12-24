using System.Text.Json;
using Microsoft.Playwright;

namespace JobReviewer.UI.Tests.Features.Jobs;

/// <summary>
/// The page with the job list and the details of the selected job.
/// </summary>
public sealed class JobsPage(IPage page)
{
    public ILocator Header => page.Locator("mat-toolbar");

    public ILocator List => page.GetByRole(AriaRole.Region, new PageGetByRoleOptions { Name = "Jobs", Exact = true });

    public ILocator Details => page.GetByRole(AriaRole.Region, new PageGetByRoleOptions { Name = "Job details" });

    public ILocator DetailsHeading => Details.GetByRole(AriaRole.Heading, new LocatorGetByRoleOptions { Level = 2 });

    public ILocator Cards => List.GetByRole(AriaRole.Button);

    public ILocator CardTitles => Cards.Locator(".title");

    /// <summary>
    /// The text the page shows for an enum value: the API's spelling.
    /// </summary>
    public static string TextOf<TEnum>(TEnum value)
        where TEnum : struct, Enum => JsonNamingPolicy.CamelCase.ConvertName(value.ToString());

    public ILocator CardOf(string jobTitle)
    {
        var title = page.GetByText(jobTitle, new PageGetByTextOptions { Exact = true });

        return Cards.Filter(new LocatorFilterOptions { Has = title });
    }
}
