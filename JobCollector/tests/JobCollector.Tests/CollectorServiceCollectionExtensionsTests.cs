using JobCollector.Collecting;
using JobCollector.Tests.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace JobCollector.Tests;

/// <summary>
/// The services of the Collector with its real settings.
/// </summary>
public partial class CollectorServiceCollectionExtensionsTests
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

    [Test]
    public async Task AddCollector_RealSettings_WritesLogFile()
    {
        var folder = Path.Combine(AppContext.BaseDirectory, $"logs-{Guid.NewGuid():N}");

        var configuration = new ConfigurationBuilder()
            .AddConfiguration(CollectorSettings.Collector)
            .AddInMemoryCollection(new Dictionary<string, string?> { ["LogFiles:Folder"] = folder })
            .Build();

        try
        {
            await using (var services = new ServiceCollection().AddSingleton<IConfiguration>(configuration).AddCollector(configuration).BuildServiceProvider())
            {
                var logger = services.GetRequiredService<ILogger<CollectRun>>();
                LogTestMessage(logger);
            }

            await Assert.That(configuration["Serilog:MinimumLevel:Default"]).IsNotNullOrWhiteSpace();
            var filePath = Directory.GetFiles(folder).Single();
            await Assert.That(Path.GetFileName(filePath)).Matches("^JobCollector-logs-[0-9]{8}[.]json$");
            await Assert.That(await File.ReadAllTextAsync(filePath)).Contains("Test message");
        }
        finally
        {
            if (Directory.Exists(folder))
                Directory.Delete(folder, recursive: true);
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Test message")]
    private static partial void LogTestMessage(ILogger logger);
}
