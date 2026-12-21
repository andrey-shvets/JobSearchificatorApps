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
    public async Task Health_DatabaseFileMissing_ReturnsServiceUnavailable()
    {
        var missingDatabasePath = TestDatabase.NewPath();
        await using var apiFactory = ApiFactory.Create().WithDatabase(missingDatabasePath);
        var healthClient = apiFactory.ClientFor<IHealthApi>();

        var response = await healthClient.GetHealth();

        response.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
    }
}
