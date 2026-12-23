using System.Net;
using JobReviewer.Api.Tests.Infrastructure;
using RestEase;

namespace JobReviewer.Api.Tests.Features.Jobs.Filters;

public class VerdictFilterTests
{
    [Test]
    [Arguments(new[] { "strong" }, new long[] { 1 })]
    [Arguments(new[] { "strong", "weak" }, new long[] { 1, 3 })]
    [Arguments(new[] { "none" }, new long[] { 5, 6 })]
    [Arguments(new[] { "none", "skip" }, new long[] { 4, 5, 6 })]
    [Arguments(new[] { "strong", "strong" }, new long[] { 1 })]
    public async Task GetJobs_Verdict_ReturnsJobsWithAnyOfTheVerdicts(string[] verdicts, long[] expectedJobIds)
    {
        await using var apiFactory = CreateApiFactory();
        var jobsClient = apiFactory.ClientFor<IJobsApi>();

        var jobs = await jobsClient.GetJobs(verdict: verdicts);

        jobs.Items.Select(job => job.Id).Should().BeEquivalentTo(expectedJobIds);
        jobs.TotalCount.Should().Be(expectedJobIds.Length);
    }

    [Test]
    [Arguments(new[] { "STRONG" }, new long[] { 1 })]
    [Arguments(new[] { "None" }, new long[] { 5, 6 })]
    public async Task GetJobs_VerdictInDifferentCase_ReturnsMatchingJobs(string[] verdicts, long[] expectedJobIds)
    {
        await using var apiFactory = CreateApiFactory();
        var jobsClient = apiFactory.ClientFor<IJobsApi>();

        var jobs = await jobsClient.GetJobs(verdict: verdicts);

        jobs.Items.Select(job => job.Id).Should().BeEquivalentTo(expectedJobIds);
        jobs.TotalCount.Should().Be(expectedJobIds.Length);
    }

    [Test]
    public async Task GetJobs_BlankVerdict_ReturnsAllJobs()
    {
        await using var apiFactory = CreateApiFactory();
        var jobsClient = apiFactory.ClientFor<IJobsApi>();
        var allJobs = await jobsClient.GetJobs();

        var jobs = await jobsClient.GetJobs(verdict: [string.Empty]);

        jobs.Items.Should().Equal(allJobs.Items);
    }

    [Test]
    [Arguments("unknown")]
    [Arguments("1")]
    public async Task GetJobs_InvalidVerdict_ReturnsBadRequestWithAllowedValues(string invalidVerdict)
    {
        await using var apiFactory = CreateApiFactory();
        var jobsClient = apiFactory.ClientFor<IJobsApi>();

        var getJobs = () => jobsClient.GetJobs(verdict: [invalidVerdict]);

        var exception = await getJobs.Should().ThrowAsync<ApiException>();
        exception.Which.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        exception.Which.Content.Should().ContainAll("verdict", "strong", "stretch", "weak", "skip", "none");
    }

    // Jobs 1-4 have one verdict each; job 5 is not evaluated; the evaluation of job 6 failed.
    private static ApiFactory CreateApiFactory()
    {
        var jobs = Enumerable.Range(1, 6).Select(id => new JobRow(id));

        return ApiFactory.Create()
            .WithJobs([.. jobs])
            .WithEvaluations(
                new EvaluationRow(1) { Verdict = "strong" },
                new EvaluationRow(2) { Verdict = "stretch" },
                new EvaluationRow(3) { Verdict = "weak" },
                new EvaluationRow(4) { Verdict = "skip" },
                new EvaluationRow(6) { Status = "failed", Error = "Schema mismatch" });
    }
}
