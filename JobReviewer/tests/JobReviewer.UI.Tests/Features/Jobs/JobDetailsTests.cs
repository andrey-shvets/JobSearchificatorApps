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
            $"{JobsPage.TextOf(job.Evaluation!.Verdict!.Value)} {job.Evaluation.Score}",
            job.Metadata.TitleType,
            JobsPage.TextOf(job.Review.Status),
            $"LinkedIn: {job.LinkedInMatch}",
            job.EmploymentType!,
            job.Metadata.Salary!,
        ];

        await JobsPage.CardOf(job.Title).ClickAsync();

        await Expect(JobsPage.DetailsHeading).ToHaveTextAsync(job.Title);
        await Expect(JobsPage.Details).ToContainTextAsync($"{job.Company} · {job.Location} · {job.WorkplaceType}");
        await Expect(JobsPage.Details.Locator(".tag")).ToHaveTextAsync(tags);
        await Expect(JobsPage.Details).ToContainTextAsync($"Job ID {job.Id} · Fetched {DateAndTime(job.FetchedAt)} by search “{job.SearchName}”");
        await Expect(JobsPage.Details).ToContainTextAsync($"{job.Evaluation.Model}, {DateAndTime(job.Evaluation.EvaluatedAt)}");
        await Expect(JobsPage.Details).ToContainTextAsync(job.Description);

        var linkedInLink = JobsPage.Details.GetByRole(AriaRole.Link, new LocatorGetByRoleOptions { Name = "Open on LinkedIn" });
        await Expect(linkedInLink).ToHaveAttributeAsync("href", job.Url);
    }

    [Test]
    public async Task SelectJobWithUnconfiguredReason_ShowsEvaluationAndReason()
    {
        var job = await JobsClient.GetJob(TestJobs.Skipped);
        string[] reasonsThenMissingRequirements = [.. job.Evaluation!.Reasons!, .. job.Evaluation.MissingRequirements!];

        await JobsPage.CardOf(job.Title).ClickAsync();

        await Expect(JobsPage.Details.GetByRole(AriaRole.Listitem)).ToHaveTextAsync(reasonsThenMissingRequirements);
        await Expect(JobsPage.Details).ToContainTextAsync($"The reason '{job.Review.Reason}' is no longer available.");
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
    public async Task SelectEvaluatedJob_ShowsEvaluationRightOfTitleAndReviewBelowEvaluation()
    {
        var job = await JobsClient.GetJob(TestJobs.AllFields);
        await JobsPage.CardOf(job.Title).ClickAsync();

        var titlePosition = await JobsPage.DetailsHeading.BoundingBoxAsync();
        var evaluationPosition = await SectionHeading("Evaluation").BoundingBoxAsync();
        var reviewPosition = await SectionHeading("Review").BoundingBoxAsync();

        evaluationPosition!.X.Should().BeGreaterThan(titlePosition!.X);
        evaluationPosition.Y.Should().Be(titlePosition.Y);
        reviewPosition!.X.Should().Be(evaluationPosition.X);
        reviewPosition.Y.Should().BeGreaterThan(evaluationPosition.Y);
    }

    private ILocator SectionHeading(string name) =>
        JobsPage.Details.GetByRole(AriaRole.Heading, new LocatorGetByRoleOptions { Name = name, Exact = true });

    private static string DateAndTime(DateTimeOffset value) => value.ToString("d MMM yyyy, HH:mm", CultureInfo.InvariantCulture);
}
