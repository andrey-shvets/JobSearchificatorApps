using System.Text.RegularExpressions;
using JobReviewer.UI.Tests.Features.Jobs.Filters;
using JobReviewer.UI.Tests.Infrastructure;
using Microsoft.Playwright;

namespace JobReviewer.UI.Tests.Features.Jobs;

[ClassDataSource<Site>(Shared = SharedType.PerTestSession)]
public class JobLinkTests(Site site) : JobsTestBase(site)
{
    private const string AppTitle = "Job Reviewer";

    private const string StartPageMessage = "Select a job to see its details.";

    private ILocator CopyLink => JobsPage.Details.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { NameRegex = new Regex("^(Copy link|Copied)$") });

    [Test]
    public async Task SelectJob_ChangesAddress()
    {
        var job = await JobsClient.GetJob(TestJobs.AllFields);

        await JobsPage.CardOf(job.Title).ClickAsync();

        await Expect(Page).ToHaveURLAsync(AddressOf(job));
    }

    [Test]
    [Arguments("1-senior-sdet")]
    [Arguments("1-previous-title")]
    [Arguments("1")]
    public async Task OpenLink_ShowsJobAndMarksCard(string idAndTitle)
    {
        var job = await JobsClient.GetJob(TestJobs.AllFields);

        await Page.GotoAsync($"{Site.Url}jobs/{idAndTitle}");

        await Expect(JobsPage.DetailsHeading).ToHaveTextAsync(job.Title);
        await Expect(JobsPage.SelectedCard).ToContainTextAsync(job.Title);
    }

    [Test]
    public async Task OpenLinkOfJobOutsideList_ShowsJobAndKeepsList()
    {
        var job = await JobsClient.GetJob(TestJobs.OutsideList);
        var jobs = await JobsClient.GetJobs();
        jobs.Items.Should().NotContain(item => item.Id == job.Id, "the test needs a job that the list does not show");

        await Page.GotoAsync(AddressOf(job));

        await Expect(JobsPage.DetailsHeading).ToHaveTextAsync(job.Title);
        await Expect(JobsPage.CardTitles).ToHaveTextAsync(jobs.Items.Select(item => item.Title));
        await Expect(JobsPage.SelectedCard).ToHaveCountAsync(0);
    }

    [Test]
    [Arguments("999999")]
    [Arguments("abc")]
    public async Task OpenLinkOfUnknownJob_ShowsNotFoundAndListStaysUsable(string unknownId)
    {
        var job = await JobsClient.GetJob(TestJobs.AllFields);

        await Page.GotoAsync($"{Site.Url}jobs/{unknownId}");

        await Expect(JobsPage.Details).ToHaveTextAsync($"Job {unknownId} not found.");

        await JobsPage.CardOf(job.Title).ClickAsync();

        await Expect(JobsPage.DetailsHeading).ToHaveTextAsync(job.Title);
    }

    [Test]
    public async Task OpenUnknownAddress_OpensStartPage()
    {
        await Page.GotoAsync($"{Site.Url}abc");

        await Expect(Page).ToHaveURLAsync(Site.Url);
        await Expect(JobsPage.Details).ToHaveTextAsync(StartPageMessage);
    }

    [Test]
    public async Task GoBackAndForward_ShowsJobsInSelectionOrder()
    {
        var firstJob = await JobsClient.GetJob(TestJobs.AllFields);
        var secondJob = await JobsClient.GetJob(TestJobs.Skipped);
        await JobsPage.CardOf(firstJob.Title).ClickAsync();
        await Expect(JobsPage.DetailsHeading).ToHaveTextAsync(firstJob.Title);
        await JobsPage.CardOf(secondJob.Title).ClickAsync();
        await Expect(JobsPage.DetailsHeading).ToHaveTextAsync(secondJob.Title);

        await Page.GoBackAsync();
        await Expect(JobsPage.DetailsHeading).ToHaveTextAsync(firstJob.Title);

        await Page.GoBackAsync();
        await Expect(JobsPage.Details).ToHaveTextAsync(StartPageMessage);

        await Page.GoForwardAsync();
        await Expect(JobsPage.DetailsHeading).ToHaveTextAsync(firstJob.Title);
    }

    [Test]
    public async Task FilterAndSelectJob_KeepsFilteredList()
    {
        const string TitleType = "SDET";
        var job = await JobsClient.GetJob(TestJobs.AllFields);
        var filteredJobs = await JobsClient.GetJobs(titleType: [TitleType]);
        var filteredTitles = filteredJobs.Items.Select(item => item.Title).ToArray();
        var filterBar = new FilterBar(Page);
        await filterBar.ToggleAsync(filterBar.TitleType, TitleType);
        await Expect(JobsPage.CardTitles).ToHaveTextAsync(filteredTitles);

        await JobsPage.CardOf(job.Title).ClickAsync();

        await Expect(Page).ToHaveURLAsync($"{AddressOf(job)}?titleType={TitleType}");
        await Expect(JobsPage.DetailsHeading).ToHaveTextAsync(job.Title);
        await Expect(JobsPage.CardTitles).ToHaveTextAsync(filteredTitles);
    }

    [Test]
    public async Task ClickCardWithCtrl_OpensJobInNewTab()
    {
        var job = await JobsClient.GetJob(TestJobs.AllFields);
        var card = JobsPage.CardOf(job.Title);

        var newTab = await Context.RunAndWaitForPageAsync(
            () => card.ClickAsync(new LocatorClickOptions { Modifiers = [KeyboardModifier.ControlOrMeta] }),
            new BrowserContextRunAndWaitForPageOptions { Timeout = 5000 });

        var newTabPage = new JobsPage(newTab);
        await Expect(newTabPage.DetailsHeading).ToHaveTextAsync(job.Title);
        await Expect(Page).ToHaveURLAsync(Site.Url);
        await Expect(JobsPage.Details).ToHaveTextAsync(StartPageMessage);
    }

    [Test]
    public async Task CopyLink_CopiesAddressAndShowsCopied()
    {
        await Context.GrantPermissionsAsync(["clipboard-read", "clipboard-write"]);
        var job = await JobsClient.GetJob(TestJobs.AllFields);
        await JobsPage.CardOf(job.Title).ClickAsync();

        await CopyLink.ClickAsync();

        await Expect(CopyLink).ToHaveTextAsync("Copied");
        var copiedText = await Page.EvaluateAsync<string>("() => navigator.clipboard.readText()");
        copiedText.Should().Be(AddressOf(job));
    }

    [Test]
    public async Task CopyLinkFromFilteredList_CopiesAddressWithoutFilters()
    {
        await Context.GrantPermissionsAsync(["clipboard-read", "clipboard-write"]);
        var job = await JobsClient.GetJob(TestJobs.AllFields);
        await Page.GotoAsync($"{AddressOf(job)}?titleType={job.Metadata.TitleType}&sort=company");

        await CopyLink.ClickAsync();

        await Expect(CopyLink).ToHaveTextAsync("Copied");
        var copiedText = await Page.EvaluateAsync<string>("() => navigator.clipboard.readText()");
        copiedText.Should().Be(AddressOf(job));
    }

    [Test]
    public async Task CopyLink_ClipboardRefused_ShowsError()
    {
        // Permissions that are not in the list are refused.
        await Context.GrantPermissionsAsync([]);
        var job = await JobsClient.GetJob(TestJobs.AllFields);
        await JobsPage.CardOf(job.Title).ClickAsync();

        await CopyLink.ClickAsync();

        var error = JobsPage.Details.GetByRole(AriaRole.Alert);
        await Expect(error).ToHaveTextAsync("Could not copy the link.");
        await Expect(error).ToHaveCSSAsync("color", await GetThemeErrorColorAsync());
        await Expect(CopyLink).ToHaveTextAsync("Copy link");
    }

    [Test]
    public async Task SelectJob_ShowsJobTitleInBrowserTab()
    {
        var job = await JobsClient.GetJob(TestJobs.AllFields);
        await Expect(Page).ToHaveTitleAsync(AppTitle);

        await JobsPage.CardOf(job.Title).ClickAsync();
        await Expect(Page).ToHaveTitleAsync($"{job.Title} - {AppTitle}");

        await Page.GoBackAsync();
        await Expect(Page).ToHaveTitleAsync(AppTitle);
    }

    /// <summary>
    /// The theme's error color in the format of a computed style.
    /// </summary>
    private Task<string> GetThemeErrorColorAsync() => Page.EvaluateAsync<string>("""
        () => {
            const sample = document.createElement('span');
            sample.style.color = 'var(--mat-sys-error)';
            document.body.append(sample);
            const { color } = getComputedStyle(sample);
            sample.remove();
            return color;
        }
        """);
}
