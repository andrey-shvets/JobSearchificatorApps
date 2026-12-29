using JobSearch.Data.Evaluations;
using JobSearch.Data.Jobs;
using JobSearch.Data.Tests.Infrastructure;
using TUnit.Assertions.Enums;

namespace JobSearch.Data.Tests.Evaluations;

public class WaitingJobsTests
{
    [Test]
    public async Task GetWaitingJobIds_NewFailedAndCompletedJobs_ReturnsNewAndFailedInOrder()
    {
        await using var database = await TestDatabase.CreateMigratedAsync();
        var evaluationRepository = database.Get<IEvaluationRepository>();
        var firstFailedId = await AddJobAsync(database);
        var firstNewId = await AddJobAsync(database);
        var completedId = await AddJobAsync(database);
        var secondFailedId = await AddJobAsync(database);
        var secondNewId = await AddJobAsync(database);
        await evaluationRepository.SaveAsync(TestEvaluation.FailedFor(secondFailedId), CancellationToken.None);
        await evaluationRepository.SaveAsync(TestEvaluation.CompletedFor(completedId), CancellationToken.None);
        await evaluationRepository.SaveAsync(TestEvaluation.FailedFor(firstFailedId), CancellationToken.None);

        var waitingJobIds = await evaluationRepository.GetWaitingJobIdsAsync(CancellationToken.None);

        long[] expectedIds = [firstFailedId, firstNewId, secondFailedId, secondNewId];
        await Assert.That(waitingJobIds).IsEquivalentTo(expectedIds, CollectionOrdering.Matching);
    }

    [Test]
    public async Task GetWaitingJobIds_AllCompleted_ReturnsNothing()
    {
        await using var database = await TestDatabase.CreateMigratedAsync();
        var evaluationRepository = database.Get<IEvaluationRepository>();
        var jobId = await AddJobAsync(database);
        await evaluationRepository.SaveAsync(TestEvaluation.CompletedFor(jobId), CancellationToken.None);

        var waitingJobIds = await evaluationRepository.GetWaitingJobIdsAsync(CancellationToken.None);

        await Assert.That(waitingJobIds).IsEmpty();
    }

    private static Task<long> AddJobAsync(TestDatabase database) =>
        database.Get<IJobsRepository>().AddAsync(TestJob.Job, TestJob.Metadata, CancellationToken.None);
}
