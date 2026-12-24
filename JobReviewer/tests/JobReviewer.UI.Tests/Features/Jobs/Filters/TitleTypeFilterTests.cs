using JobReviewer.UI.Tests.Features.Options;
using JobReviewer.UI.Tests.Infrastructure;

namespace JobReviewer.UI.Tests.Features.Jobs.Filters;

[ClassDataSource<Site>(Shared = SharedType.PerTestSession)]
public class TitleTypeFilterTests(Site site) : FilterTestBase(site)
{
    [Test]
    [Arguments("SDET")]
    [Arguments("QA", "Other")]
    public async Task TitleType_ShowsJobsWithSelectedTitleTypes(params string[] titleTypes)
    {
        var filteredJobs = await JobsClient.GetJobs(titleType: titleTypes);

        await FilterBar.ToggleAsync(FilterBar.TitleType, titleTypes);

        await ExpectListShows(filteredJobs);
    }

    [Test]
    public async Task TitleType_OffersTitleTypesFromApi()
    {
        var optionsClient = Site.ApiServer.ClientFor<IOptionsApi>();
        var options = await optionsClient.GetOptions();

        await FilterBar.TitleType.ClickAsync();

        await Expect(FilterBar.Choices).ToHaveTextAsync(options.TitleTypes);
    }
}
