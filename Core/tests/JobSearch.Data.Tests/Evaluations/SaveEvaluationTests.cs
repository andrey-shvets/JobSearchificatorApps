using JobSearch.Data.Evaluations;
using JobSearch.Data.Jobs;
using JobSearch.Data.Tests.Infrastructure;

namespace JobSearch.Data.Tests.Evaluations;

public class SaveEvaluationTests
{
    [Test]
    public async Task Save_CompletedEvaluation_SavesAllFields()
    {
        await using var database = await TestDatabase.CreateMigratedAsync();
        var jobId = await AddJobAsync(database);
        var evaluationRepository = database.Get<IEvaluationRepository>();
        var localTime = new DateTimeOffset(2026, 12, 11, 1, 30, 15, 750, TimeSpan.FromHours(2));
        var savedTime = new DateTimeOffset(2026, 12, 10, 23, 30, 15, TimeSpan.Zero);
        var evaluation = TestEvaluation.CompletedFor(jobId) with { EvaluatedAt = localTime };

        await evaluationRepository.SaveAsync(evaluation, CancellationToken.None);

        var savedEvaluation = await evaluationRepository.GetAsync(jobId, CancellationToken.None);
        await ShouldBeAsync(savedEvaluation, evaluation with { EvaluatedAt = savedTime });
    }

    [Test]
    public async Task Save_FailedEvaluation_SavesAllFields()
    {
        await using var database = await TestDatabase.CreateMigratedAsync();
        var jobId = await AddJobAsync(database);
        var evaluationRepository = database.Get<IEvaluationRepository>();
        var evaluation = TestEvaluation.FailedFor(jobId);

        await evaluationRepository.SaveAsync(evaluation, CancellationToken.None);

        var savedEvaluation = await evaluationRepository.GetAsync(jobId, CancellationToken.None);
        await Assert.That(savedEvaluation).IsEqualTo(evaluation);
    }

    [Test]
    public async Task Save_CompletedAfterFailed_ReplacesFailed()
    {
        await using var database = await TestDatabase.CreateMigratedAsync();
        var jobId = await AddJobAsync(database);
        var evaluationRepository = database.Get<IEvaluationRepository>();
        var evaluation = TestEvaluation.CompletedFor(jobId);
        await evaluationRepository.SaveAsync(TestEvaluation.FailedFor(jobId), CancellationToken.None);

        await evaluationRepository.SaveAsync(evaluation, CancellationToken.None);

        var savedEvaluation = await evaluationRepository.GetAsync(jobId, CancellationToken.None);
        await ShouldBeAsync(savedEvaluation, evaluation);
    }

    [Test]
    public async Task Save_FailedAfterFailed_ReplacesFailed()
    {
        await using var database = await TestDatabase.CreateMigratedAsync();
        var jobId = await AddJobAsync(database);
        var evaluationRepository = database.Get<IEvaluationRepository>();
        var firstFailure = TestEvaluation.FailedFor(jobId);
        var secondFailure = firstFailure with { Error = "Another error.", EvaluatedAt = firstFailure.EvaluatedAt.AddHours(1) };
        await evaluationRepository.SaveAsync(firstFailure, CancellationToken.None);

        await evaluationRepository.SaveAsync(secondFailure, CancellationToken.None);

        var savedEvaluation = await evaluationRepository.GetAsync(jobId, CancellationToken.None);
        await Assert.That(savedEvaluation).IsEqualTo(secondFailure);
    }

    [Test]
    public async Task Save_FailedAfterCompleted_KeepsCompleted()
    {
        await using var database = await TestDatabase.CreateMigratedAsync();
        var jobId = await AddJobAsync(database);
        var evaluationRepository = database.Get<IEvaluationRepository>();
        var evaluation = TestEvaluation.CompletedFor(jobId);
        await evaluationRepository.SaveAsync(evaluation, CancellationToken.None);

        await evaluationRepository.SaveAsync(TestEvaluation.FailedFor(jobId), CancellationToken.None);

        var savedEvaluation = await evaluationRepository.GetAsync(jobId, CancellationToken.None);
        await ShouldBeAsync(savedEvaluation, evaluation);
    }

    [Test]
    public async Task Save_TwoJobs_SavesBoth()
    {
        await using var database = await TestDatabase.CreateMigratedAsync();
        var firstJobId = await AddJobAsync(database);
        var secondJobId = await AddJobAsync(database);
        var evaluationRepository = database.Get<IEvaluationRepository>();
        var firstEvaluation = TestEvaluation.FailedFor(firstJobId);
        var secondEvaluation = TestEvaluation.CompletedFor(secondJobId);

        await evaluationRepository.SaveAsync(firstEvaluation, CancellationToken.None);
        await evaluationRepository.SaveAsync(secondEvaluation, CancellationToken.None);

        var savedFirst = await evaluationRepository.GetAsync(firstJobId, CancellationToken.None);
        var savedSecond = await evaluationRepository.GetAsync(secondJobId, CancellationToken.None);
        await Assert.That(savedFirst).IsEqualTo(firstEvaluation);
        await ShouldBeAsync(savedSecond, secondEvaluation);
    }

    [Test]
    public async Task Save_CompletedEvaluation_IsReturnedWithJob()
    {
        await using var database = await TestDatabase.CreateMigratedAsync();
        var jobId = await AddJobAsync(database);
        var evaluation = TestEvaluation.CompletedFor(jobId);

        await database.Get<IEvaluationRepository>().SaveAsync(evaluation, CancellationToken.None);

        var expectedDetail = new EvaluationDetail
        {
            Status = EvaluationStatus.Completed,
            Verdict = evaluation.Verdict,
            Score = evaluation.Score,
            Reasons = evaluation.Reasons,
            MissingRequirements = evaluation.MissingRequirements,
            Model = evaluation.Model,
            EvaluatedAt = evaluation.EvaluatedAt,
            Error = null,
        };

        var savedJob = await database.Get<IJobsRepository>().GetByIdAsync(jobId, CancellationToken.None);
        await Assert.That(savedJob!.Evaluation).IsEquivalentTo(expectedDetail);
    }

    [Test]
    public async Task Get_JobWithoutEvaluation_ReturnsNull()
    {
        await using var database = await TestDatabase.CreateMigratedAsync();
        var jobId = await AddJobAsync(database);

        var evaluation = await database.Get<IEvaluationRepository>().GetAsync(jobId, CancellationToken.None);

        await Assert.That(evaluation).IsNull();
    }

    private static Task<long> AddJobAsync(TestDatabase database) =>
        database.Get<IJobsRepository>().AddAsync(TestJob.Job, TestJob.Metadata, CancellationToken.None);

    // Records compare their lists by reference, so the values are compared one by one.
    private static async Task ShouldBeAsync(Evaluation? savedEvaluation, CompletedEvaluation expectedEvaluation)
    {
        var completedEvaluation = await Assert.That(savedEvaluation).IsTypeOf<CompletedEvaluation>();
        await Assert.That(completedEvaluation).IsEquivalentTo(expectedEvaluation);
    }
}
