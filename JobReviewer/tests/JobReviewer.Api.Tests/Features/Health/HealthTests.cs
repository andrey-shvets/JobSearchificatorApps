using System.Net;
using JobReviewer.Api.Tests.Infrastructure;

namespace JobReviewer.Api.Tests.Features.Health;

public class HealthTests
{
    [Test]
    public async Task Health_DatabaseFileExists_ReturnsOk()
    {
        await using var apiFactory = ApiFactory.Create();
        var healthClient = apiFactory.ClientFor<IHealthApi>();

        var response = await healthClient.GetHealth();

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Test]
    [Arguments("jobs")]
    [Arguments("evaluation")]
    [Arguments("review")]
    public async Task Health_TableMissing_ReturnsServiceUnavailable(string table)
    {
        await using var apiFactory = ApiFactory.Create();
        var healthClient = apiFactory.ClientFor<IHealthApi>();
        var jobsSeeder = new JobsSeeder(apiFactory.DatabasePath);
        jobsSeeder.DropTable(table);

        var response = await healthClient.GetHealth();

        response.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
    }

    [Test]
    public async Task Health_DatabaseFileMissing_ReturnsServiceUnavailable()
    {
        var missingDatabasePath = TestDatabase.NewPath();
        await using var apiFactory = ApiFactory.Create().WithDatabase(missingDatabasePath);
        var healthClient = apiFactory.ClientFor<IHealthApi>();

        var response = await healthClient.GetHealth();

        response.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
    }
}
