using System.Globalization;
using JobReviewer.UI.Tests.Infrastructure;
using Microsoft.Playwright;

namespace JobReviewer.UI.Tests.Features.Jobs;

[ClassDataSource<Site>(Shared = SharedType.PerTestSession)]
public class JobListTests(Site site) : JobsTestBase(site)
{
    [Test]
    public async Task List_ShowsJobsInApiOrder()
    {
        var jobs = await JobsClient.GetJobs();

        await Expect(JobsPage.CardTitles).ToHaveTextAsync(jobs.Items.Select(job => job.Title));
    }

    [Test]
    public async Task List_ShowsFieldsOfEachJob()
    {
        var jobs = await JobsClient.GetJobs();

        for (var index = 0; index < jobs.Items.Count; index++)
        {
            var job = jobs.Items[index];
            var card = JobsPage.Cards.Nth(index);

            await ExpectText(card, $"{job.Company} · {job.Location}");
            await ExpectText(card, job.TitleType);
            await ExpectText(card, JobsPage.TextOf(job.ReviewStatus));
            await ExpectText(card, job.FetchedAt.ToString("d MMM yyyy", CultureInfo.InvariantCulture));

            if (job.Verdict is { } verdict)
                await ExpectText(card, $"{JobsPage.TextOf(verdict)} {job.EvaluationScore}");

            if (job.LinkedInMatch is not null)
                await ExpectText(card, $"LinkedIn: {job.LinkedInMatch}");
        }
    }

    [Test]
    public async Task Header_ShowsDisplayedAndTotalCount()
    {
        var jobs = await JobsClient.GetJobs();

        await Expect(JobsPage.Header).ToContainTextAsync($"Showing {jobs.Items.Count} of {jobs.TotalCount}");
    }

    [Test]
    public async Task ScrollList_DetailsStayInPlace()
    {
        var job = await JobsClient.GetJob(TestJobs.LongDescription);
        await JobsPage.CardOf(job.Title).ClickAsync();
        await Expect(JobsPage.DetailsHeading).ToHaveTextAsync(job.Title);
        const int FartherThanListEnd = 100_000;

        await JobsPage.List.HoverAsync();
        await Page.Mouse.WheelAsync(0, FartherThanListEnd);

        await Expect(JobsPage.Cards.Last).ToBeInViewportAsync();
        await Expect(JobsPage.Cards.First).Not.ToBeInViewportAsync();
        await Expect(JobsPage.DetailsHeading).ToBeInViewportAsync();
    }

    private Task ExpectText(ILocator card, string text)
    {
        var element = card.GetByText(text, new LocatorGetByTextOptions { Exact = true });

        return Expect(element).ToBeVisibleAsync();
    }
}
