using JobReviewer.Api.Features.Review;
using JobReviewer.Api.Tests.Features.Jobs;
using JobReviewer.Api.Tests.Infrastructure;
using JobSearch.Data.Jobs;
using JobSearch.Data.Review;

namespace JobReviewer.Api.Tests.Data;

public class DatabaseInitializationTests
{
    [Test]
    public async Task Startup_DatabaseWithoutTables_CreatesAllTables()
    {
        var databasePath = TestDatabase.NewPath();
        TestDatabase.Create(databasePath);
        await using var apiFactory = ApiFactory.Create().WithDatabase(databasePath);
        var jobsClient = apiFactory.ClientFor<IJobsApi>();
        var jobsSeeder = new JobsSeeder(databasePath);

        jobsSeeder.InsertJobs([new JobRow(1)]);
        jobsSeeder.InsertEvaluations([new EvaluationRow(1) { Verdict = "strong" }]);
        await jobsClient.UpdateReview(1, new UpdateReviewRequest(ReviewStatus.Applied, null, null));

        var job = await jobsClient.GetJob(1);
        job.Evaluation.Should().NotBeNull();
        job.Evaluation.Verdict.Should().Be(Verdict.Strong);
        job.Review.Status.Should().Be(ReviewStatus.Applied);
    }
}
