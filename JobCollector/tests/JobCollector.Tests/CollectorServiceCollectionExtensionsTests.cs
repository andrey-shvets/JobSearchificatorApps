using JobCollector.Collecting;
using JobCollector.Tests.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace JobCollector.Tests;

public class CollectorServiceCollectionExtensionsTests
{
    [Test]
    public async Task AddCollector_RealServices_CreatesRun()
    {
        await using var services = new ServiceCollection()
            .AddSingleton<IConfiguration>(CollectorSettings.Collector)
            .AddCollector(CollectorSettings.Collector)
            .BuildServiceProvider();

        await using var scope = services.CreateAsyncScope();

        // The browser starts only when a page is loaded.
        var run = scope.ServiceProvider.GetService<CollectRun>();

        run.Should().NotBeNull();
    }
}
