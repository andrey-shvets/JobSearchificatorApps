using JobReviewer.Api.Tests.Infrastructure;
using JobSearch.Data.Jobs;

namespace JobReviewer.Api.Tests.Features.Jobs;

/// <summary>
/// Jobs evaluated by a run of the Evaluator on the same database.
/// </summary>
public class EvaluatedJobTests
{
    private const long JobId = 4012345678;

    [Test]
    public async Task GetJob_EvaluatedByEvaluator_ReturnsSavedEvaluation()
    {
        await using var apiFactory = ApiFactory.Create().WithJobs(new JobRow(JobId));
        var jobsClient = apiFactory.ClientFor<IJobsApi>();
        var savedEvaluation = await EvaluatorRunner.RunAsync(apiFactory.DatabasePath, JobId);

        var expectedEvaluation = new EvaluationDetail
        {
            Status = EvaluationStatus.Completed,
            Verdict = savedEvaluation.Verdict,
            Score = savedEvaluation.Score,
            Reasons = savedEvaluation.Reasons,
            MissingRequirements = savedEvaluation.MissingRequirements,
            Model = "mock",
            EvaluatedAt = savedEvaluation.EvaluatedAt,
            Error = null,
        };

        var job = await jobsClient.GetJob(JobId);

        await Assert.That(job.Evaluation).IsEquivalentTo(expectedEvaluation);
    }

    [Test]
    public async Task GetJobs_EvaluatedByEvaluator_ReturnsScoreVerdictAndStatus()
    {
        await using var apiFactory = ApiFactory.Create().WithJobs(new JobRow(JobId));
        var jobsClient = apiFactory.ClientFor<IJobsApi>();
        var savedEvaluation = await EvaluatorRunner.RunAsync(apiFactory.DatabasePath, JobId);

        var jobs = await jobsClient.GetJobs();

        var job = jobs.Items.Single();
        await Assert.That(job.EvaluationScore).IsEqualTo(savedEvaluation.Score);
        await Assert.That(job.Verdict).IsEqualTo(savedEvaluation.Verdict);
        await Assert.That(job.EvaluationStatus).IsEqualTo(EvaluationStatus.Completed);
    }
}
