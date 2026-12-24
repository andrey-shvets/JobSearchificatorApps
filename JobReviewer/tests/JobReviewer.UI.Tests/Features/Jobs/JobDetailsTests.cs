using System.Globalization;
using JobReviewer.UI.Tests.Infrastructure;
using Microsoft.Playwright;

namespace JobReviewer.UI.Tests.Features.Jobs;

[ClassDataSource<Site>(Shared = SharedType.PerTestSession)]
public class JobDetailsTests(Site site) : JobsTestBase(site)
{
    [Test]
    public async Task SelectJob_ShowsAllFields()
    {
        var job = await JobsClient.GetJob(TestJobs.AllFields);
        string[] tags =
        [
            $"{JobsPage.TextOf(job.Verdict!.Value)} {job.EvaluationScore}",
            job.TitleType,
            JobsPage.TextOf(job.ReviewStatus),
            $"LinkedIn: {job.LinkedInMatch}",
            job.EmploymentType!,
            job.Salary!,
            "Easy Apply",
        ];

        await JobsPage.CardOf(job.Title).ClickAsync();

        await Expect(JobsPage.DetailsHeading).ToHaveTextAsync(job.Title);
        await Expect(JobsPage.Details).ToContainTextAsync($"{job.Company} · {job.Location} · {job.WorkplaceType}");
        await Expect(JobsPage.Details.Locator(".tag")).ToHaveTextAsync(tags);
        await Expect(JobsPage.Details).ToContainTextAsync($"Fetched {DateAndTime(job.FetchedAt)} by search “{job.SearchName}”");
        await Expect(JobsPage.Details).ToContainTextAsync($"{job.Model}, {DateAndTime(job.EvaluatedAt!.Value)}");
        await Expect(JobsPage.Details).ToContainTextAsync(job.Description);

        var linkedInLink = JobsPage.Details.GetByRole(AriaRole.Link, new LocatorGetByRoleOptions { Name = "Open on LinkedIn" });
        await Expect(linkedInLink).ToHaveAttributeAsync("href", job.Url);
    }

    [Test]
    public async Task SelectSkippedJob_ShowsEvaluationAndSkipReason()
    {
        var job = await JobsClient.GetJob(TestJobs.Skipped);
        string[] reasonsThenMissingRequirements = [.. job.Reasons!, .. job.MissingRequirements!];

        await JobsPage.CardOf(job.Title).ClickAsync();

        await Expect(JobsPage.Details.GetByRole(AriaRole.Listitem)).ToHaveTextAsync(reasonsThenMissingRequirements);
        await Expect(JobsPage.Details).ToContainTextAsync($"Reason: {job.ReviewReason}");
    }

    [Test]
    public async Task SelectJobWithSpecialCharacters_ShowsTitleAsStored()
    {
        // Not read from the API: the test must fail if the special characters are lost before they reach the page.
        const string StoredTitle = "100% C#_Developer <b>Łódź</b> Тестировщик";

        await JobsPage.CardOf(StoredTitle).ClickAsync();

        await Expect(JobsPage.DetailsHeading).ToHaveTextAsync(StoredTitle);
    }

    [Test]
    public async Task SelectEvaluatedJob_ShowsDescriptionLeftOfEvaluation()
    {
        var job = await JobsClient.GetJob(TestJobs.AllFields);
        await JobsPage.CardOf(job.Title).ClickAsync();

        var descriptionPosition = await SectionHeading("Description").BoundingBoxAsync();
        var evaluationPosition = await SectionHeading("Evaluation").BoundingBoxAsync();

        descriptionPosition!.X.Should().BeLessThan(evaluationPosition!.X);
        descriptionPosition.Y.Should().Be(evaluationPosition.Y);
    }

    private ILocator SectionHeading(string name) =>
        JobsPage.Details.GetByRole(AriaRole.Heading, new LocatorGetByRoleOptions { Name = name, Exact = true });

    private static string DateAndTime(DateTimeOffset value) => value.ToString("d MMM yyyy, HH:mm", CultureInfo.InvariantCulture);
}
