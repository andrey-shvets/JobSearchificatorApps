using System.Net;
using JobReviewer.Api.Features.Review;
using JobReviewer.Api.Tests.Infrastructure;
using JobSearch.Data.Review;
using RestEase;

namespace JobReviewer.Api.Tests.Features.Jobs;

public class JobsSortTests
{
    private static DateTimeOffset FetchDate { get; } = new(2026, 12, 10, 8, 0, 0, TimeSpan.Zero);

    [Test]
    [Arguments(false, new long[] { 2, 3, 1 })]
    [Arguments(true, new long[] { 1, 3, 2 })]
    public async Task GetJobs_SortByFetchedAt_ReturnsNewestFirst(bool reverse, long[] expectedJobIds)
    {
        await using var apiFactory = ApiFactory.Create().WithJobs(
            new JobRow(1) { FetchedAt = FetchDate.AddDays(-1) },
            new JobRow(2) { FetchedAt = FetchDate.AddDays(1) },
            new JobRow(3) { FetchedAt = FetchDate });

        var jobsClient = apiFactory.ClientFor<IJobsApi>();

        var jobs = await jobsClient.GetJobs(sort: "fetchedAt", reverse: reverse);

        jobs.Items.Select(job => job.Id).Should().Equal(expectedJobIds);
    }

    // Jobs 7 (not evaluated) and 6 (failed, with an old result) have no verdict.
    [Test]
    [Arguments(false, new long[] { 4, 2, 5, 1, 3, 7, 6 })]
    [Arguments(true, new long[] { 3, 1, 5, 2, 4, 7, 6 })]
    public async Task GetJobs_SortByVerdict_ReturnsBestVerdictAndScoreFirstAndNoVerdictLast(bool reverse, long[] expectedJobIds)
    {
        var jobRows = Enumerable.Range(1, 7).Select(id => new JobRow(id));
        await using var apiFactory = ApiFactory.Create()
            .WithJobs([.. jobRows])
            .WithEvaluations(
                new EvaluationRow(1) { Verdict = "weak", EvaluationScore = 4 },
                new EvaluationRow(2) { Verdict = "strong", EvaluationScore = 8 },
                new EvaluationRow(3) { Verdict = "skip", EvaluationScore = 10 },
                new EvaluationRow(4) { Verdict = "strong", EvaluationScore = 10 },
                new EvaluationRow(5) { Verdict = "stretch", EvaluationScore = 9 },
                new EvaluationRow(6) { Verdict = "strong", EvaluationScore = 9, Status = "failed", Error = "Schema mismatch" });

        var jobsClient = apiFactory.ClientFor<IJobsApi>();

        var jobs = await jobsClient.GetJobs(sort: "verdict", reverse: reverse);

        jobs.Items.Select(job => job.Id).Should().Equal(expectedJobIds);
    }

    [Test]
    [Arguments("title", false)]
    [Arguments("title", true)]
    [Arguments("company", false)]
    [Arguments("company", true)]
    [Arguments("location", false)]
    [Arguments("location", true)]
    public async Task GetJobs_SortByText_IgnoresCaseAndPlacesAccentedLettersNextToTheirBaseLetters(string sort, bool reverse)
    {
        string[] orderedTexts = [".NET", "acme", "Berlin", "lodge", "Łódź", "Lyon", "Zagreb", "Žilina", "Zurich", "Тест"];
        var jobRows = orderedTexts.Select((text, index) => RowWithText(index + 1, sort, text)).ToArray();
        var expectedJobIds = jobRows.Select(job => job.JobId);

        if (reverse)
            expectedJobIds = expectedJobIds.Reverse();

        await using var apiFactory = ApiFactory.Create().WithJobs(jobRows);
        var jobsClient = apiFactory.ClientFor<IJobsApi>();

        var jobs = await jobsClient.GetJobs(sort: sort, reverse: reverse);

        jobs.Items.Select(job => job.Id).Should().Equal(expectedJobIds);
    }

    [Test]
    [Arguments(false, new long[] { 5, 3, 2, 4, 6, 1 })]
    [Arguments(true, new long[] { 1, 6, 4, 2, 3, 5 })]
    public async Task GetJobs_SortByTitleType_ReturnsConfiguredOrderThenOthersAlphabetically(bool reverse, long[] expectedJobIds)
    {
        await using var apiFactory = ApiFactory.Create().WithJobs(
            new JobRow(1) { TitleType = "Manager" },
            new JobRow(2) { TitleType = "qa" },
            new JobRow(3) { TitleType = "SDET" },
            new JobRow(4) { TitleType = "Other" },
            new JobRow(5) { TitleType = "Software Developer" },
            new JobRow(6) { TitleType = "Analyst" });

        var jobsClient = apiFactory.ClientFor<IJobsApi>();

        var jobs = await jobsClient.GetJobs(sort: "titleType", reverse: reverse);

        jobs.Items.Select(job => job.Id).Should().Equal(expectedJobIds);
    }

    // Job 3 has no review, which counts as new.
    [Test]
    [Arguments(false, new long[] { 3, 4, 1, 2 })]
    [Arguments(true, new long[] { 2, 1, 4, 3 })]
    public async Task GetJobs_SortByReviewStatus_ReturnsDeclaredOrder(bool reverse, long[] expectedJobIds)
    {
        var jobRows = Enumerable.Range(1, 4).Select(id => new JobRow(id));
        await using var apiFactory = ApiFactory.Create().WithJobs([.. jobRows]);
        var jobsClient = apiFactory.ClientFor<IJobsApi>();
        await jobsClient.UpdateReview(1, new UpdateReviewRequest(ReviewStatus.Applied, null, null));
        await jobsClient.UpdateReview(2, new UpdateReviewRequest(ReviewStatus.Skipped, "Other", null));
        await jobsClient.UpdateReview(4, new UpdateReviewRequest(ReviewStatus.Shortlisted, null, null));

        var jobs = await jobsClient.GetJobs(sort: "reviewStatus", reverse: reverse);

        jobs.Items.Select(job => job.Id).Should().Equal(expectedJobIds);
    }

    [Test]
    [Arguments(false, new long[] { 3, 4, 1, 5, 2 })]
    [Arguments(true, new long[] { 1, 4, 3, 5, 2 })]
    public async Task GetJobs_SortByLinkedInMatch_ReturnsLabelsAlphabeticallyAndNoLabelLast(bool reverse, long[] expectedJobIds)
    {
        await using var apiFactory = ApiFactory.Create().WithJobs(
            new JobRow(1) { LinkedInMatch = "missing some" },
            new JobRow(2) { LinkedInMatch = null },
            new JobRow(3) { LinkedInMatch = "match" },
            new JobRow(4) { LinkedInMatch = "match some" },
            new JobRow(5) { LinkedInMatch = null });

        var jobsClient = apiFactory.ClientFor<IJobsApi>();

        var jobs = await jobsClient.GetJobs(sort: "linkedInMatch", reverse: reverse);

        jobs.Items.Select(job => job.Id).Should().Equal(expectedJobIds);
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task GetJobs_EqualValues_ReturnsNewestFetchedThenHigherJobIdFirst(bool reverse)
    {
        await using var apiFactory = ApiFactory.Create().WithJobs(
            new JobRow(1) { Company = "Acme", FetchedAt = FetchDate },
            new JobRow(2) { Company = "ACME", FetchedAt = FetchDate.AddDays(1) },
            new JobRow(3) { Company = "acme", FetchedAt = FetchDate });

        var jobsClient = apiFactory.ClientFor<IJobsApi>();

        var jobs = await jobsClient.GetJobs(sort: "company", reverse: reverse);

        jobs.Items.Select(job => job.Id).Should().Equal(2, 3, 1);
    }

    [Test]
    public async Task GetJobs_BlankSort_ReturnsDefaultOrder()
    {
        await using var apiFactory = ApiFactory.Create().WithJobs(
            new JobRow(1) { FetchedAt = FetchDate },
            new JobRow(2) { FetchedAt = FetchDate.AddDays(1) });

        var jobsClient = apiFactory.ClientFor<IJobsApi>();
        var jobsInDefaultOrder = await jobsClient.GetJobs();

        var jobs = await jobsClient.GetJobs(sort: " ");

        jobs.Items.Should().Equal(jobsInDefaultOrder.Items);
    }

    [Test]
    public async Task GetJobs_SortInDifferentCase_ReturnsSortedJobs()
    {
        await using var apiFactory = ApiFactory.Create().WithJobs(
            new JobRow(1) { Company = "Acme" },
            new JobRow(2) { Company = "Globex" });

        var jobsClient = apiFactory.ClientFor<IJobsApi>();

        var jobs = await jobsClient.GetJobs(sort: "COMPANY");

        jobs.Items.Select(job => job.Id).Should().Equal(1, 2);
    }

    [Test]
    [Arguments("unknown")]
    [Arguments("1")]
    public async Task GetJobs_InvalidSort_ReturnsBadRequestWithAllowedValues(string invalidSort)
    {
        await using var apiFactory = ApiFactory.Create().WithJobs(new JobRow(1));
        var jobsClient = apiFactory.ClientFor<IJobsApi>();

        var getJobs = () => jobsClient.GetJobs(sort: invalidSort);

        var exception = await getJobs.Should().ThrowAsync<ApiException>();
        exception.Which.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        exception.Which.Content.Should().ContainAll(
            "sort", "fetchedAt", "verdict", "title", "company", "location", "titleType", "reviewStatus", "linkedInMatch");
    }

    [Test]
    public async Task GetJobs_InvalidReverse_ReturnsBadRequest()
    {
        await using var apiFactory = ApiFactory.Create().WithJobs(new JobRow(1));
        var jobsClient = apiFactory.ClientFor<IJobsApi>();

        var getJobs = () => jobsClient.GetJobsWithRawReverse("yes");

        var exception = await getJobs.Should().ThrowAsync<ApiException>();
        exception.Which.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        exception.Which.HasContent.Should().BeTrue("the response has an error body");
    }

    [Test]
    public async Task GetJobs_SortFilterAndPaging_ReturnsPageOfFilteredJobsInThatOrder()
    {
        await using var apiFactory = ApiFactory.Create().WithJobs(
            new JobRow(1) { Company = "E", TitleType = "QA" },
            new JobRow(2) { Company = "B", TitleType = "SDET" },
            new JobRow(3) { Company = "C", TitleType = "QA" },
            new JobRow(4) { Company = "A", TitleType = "QA" },
            new JobRow(5) { Company = "D", TitleType = "QA" });

        var jobsClient = apiFactory.ClientFor<IJobsApi>();

        var jobs = await jobsClient.GetJobs(page: 2, pageSize: 2, titleType: ["QA"], sort: "company");

        jobs.Items.Select(job => job.Id).Should().Equal(5, 1);
        jobs.TotalCount.Should().Be(4);
    }

    private static JobRow RowWithText(long jobId, string sort, string text)
    {
        var job = new JobRow(jobId);

        return sort switch
        {
            "title" => job with { Title = text },
            "company" => job with { Company = text },
            "location" => job with { Location = text },
            _ => throw new ArgumentOutOfRangeException(nameof(sort), sort, "Not a text field."),
        };
    }
}
