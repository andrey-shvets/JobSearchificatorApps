using System.Net;
using JobReviewer.Api.Features.Review;
using JobReviewer.Api.Features.TitleType;
using JobReviewer.Api.Tests.Features.Health;
using JobReviewer.Api.Tests.Features.Jobs;
using JobReviewer.Api.Tests.Infrastructure;
using JobSearch.Data;
using JobSearch.Data.Review;
using RestEase;

namespace JobReviewer.Api.Tests.Data;

public class NewerSchemaVersionTests
{
    private const long JobId = 4012345678;

    [Test]
    public async Task GetJob_NewerSchemaVersion_ReturnsJob()
    {
        await using var apiFactory = CreateApiFactoryWithNewerSchemaVersion();
        var jobsClient = apiFactory.ClientFor<IJobsApi>();

        var job = await jobsClient.GetJob(JobId);

        job.Id.Should().Be(JobId);
    }

    [Test]
    public async Task UpdateReview_NewerSchemaVersion_ReturnsServiceUnavailableWithReadOnlyMessage()
    {
        await using var apiFactory = CreateApiFactoryWithNewerSchemaVersion();
        var jobsClient = apiFactory.ClientFor<IJobsApi>();

        var updateReview = () => jobsClient.UpdateReview(JobId, new UpdateReviewRequest(ReviewStatus.Applied));

        await ShouldBeRefusedAsync(updateReview);
    }

    [Test]
    public async Task UpdateTitleType_NewerSchemaVersion_ReturnsServiceUnavailableWithReadOnlyMessage()
    {
        await using var apiFactory = CreateApiFactoryWithNewerSchemaVersion();
        var jobsClient = apiFactory.ClientFor<IJobsApi>();

        var updateTitleType = () => jobsClient.UpdateTitleType(JobId, new UpdateTitleTypeRequest("QA"));

        await ShouldBeRefusedAsync(updateTitleType);
    }

    [Test]
    public async Task Health_NewerSchemaVersion_ReturnsServiceUnavailable()
    {
        await using var apiFactory = CreateApiFactoryWithNewerSchemaVersion();
        var healthClient = apiFactory.ClientFor<IHealthApi>();

        var response = await healthClient.GetHealth();

        response.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
    }

    private static ApiFactory CreateApiFactoryWithNewerSchemaVersion()
    {
        var databasePath = TestDatabase.NewPath();
        var newerVersion = MigrationScript.All[^1].Version + 1;
        TestDatabase.Create(databasePath);
        var jobsSeeder = new JobsSeeder(databasePath);
        jobsSeeder.CreateTables();
        jobsSeeder.InsertJobs([new JobRow(JobId)]);
        jobsSeeder.SetVersion(newerVersion);

        return ApiFactory.Create().WithDatabase(databasePath);
    }

    private static async Task ShouldBeRefusedAsync(Func<Task<HttpResponseMessage>> save)
    {
        var exception = await save.Should().ThrowAsync<ApiException>();
        exception.Which.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
        exception.Which.Content.Should().Contain("read-only");
    }
}
