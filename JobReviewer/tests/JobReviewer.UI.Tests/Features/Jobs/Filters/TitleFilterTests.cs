using JobReviewer.UI.Tests.Infrastructure;

namespace JobReviewer.UI.Tests.Features.Jobs.Filters;

[ClassDataSource<Site>(Shared = SharedType.PerTestSession)]
public class TitleFilterTests(Site site) : FilterTestBase(site)
{
    [Test]
    [Arguments("engineer")]
    [Arguments("100% C#_")]
    public async Task Title_ShowsJobsWhoseTitleContainsText(string text)
    {
        var filteredJobs = await JobsClient.GetJobs(title: text);

        await FilterBar.Title.FillAsync(text);

        await ExpectListShows(filteredJobs);
    }

    [Test]
    public async Task ClearTitleButton_ShowsAllJobsAndKeepsFocusInField()
    {
        const string Text = "engineer";
        var allJobs = await JobsClient.GetJobs();
        var filteredJobs = await JobsClient.GetJobs(title: Text);
        await FilterBar.Title.FillAsync(Text);
        await ExpectListShows(filteredJobs);

        await FilterBar.ClearTitle.ClickAsync();

        await Expect(FilterBar.Title).ToHaveValueAsync("");
        await Expect(FilterBar.Title).ToBeFocusedAsync();
        await Expect(JobsPage.CardTitles).ToHaveTextAsync(allJobs.Items.Select(job => job.Title));
    }
}
