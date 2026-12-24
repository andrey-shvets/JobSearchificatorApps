using JobReviewer.UI.Tests.Features.Options;
using JobReviewer.UI.Tests.Infrastructure;

namespace JobReviewer.UI.Tests.Features.Jobs.Filters;

[ClassDataSource<Site>(Shared = SharedType.PerTestSession)]
public class WorkplaceTypeFilterTests(Site site) : FilterTestBase(site)
{
    [Test]
    [Arguments("Hybrid")]
    [Arguments("Hybrid", "On-site")]
    public async Task WorkplaceType_ShowsJobsWithSelectedWorkplaceTypes(params string[] workplaceTypes)
    {
        var filteredJobs = await JobsClient.GetJobs(workplaceType: workplaceTypes);

        await FilterBar.ToggleAsync(FilterBar.WorkplaceType, workplaceTypes);

        await ExpectListShows(filteredJobs);
    }

    [Test]
    public async Task WorkplaceType_OffersWorkplaceTypesFromApi()
    {
        var optionsClient = Site.ApiServer.ClientFor<IOptionsApi>();
        var options = await optionsClient.GetOptions();

        await FilterBar.WorkplaceType.ClickAsync();

        await Expect(FilterBar.Choices).ToHaveTextAsync(options.WorkplaceTypes);
    }
}
