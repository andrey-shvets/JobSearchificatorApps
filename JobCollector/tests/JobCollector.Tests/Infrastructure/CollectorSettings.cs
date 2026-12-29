using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace JobCollector.Tests.Infrastructure;

/// <summary>
/// The settings files of the apps, copied next to the tests.
/// </summary>
public static class CollectorSettings
{
    public static IConfiguration Collector { get; } = Read("appsettings.json", "selectors.json");

    public static IConfiguration Reviewer { get; } = Read("reviewer.appsettings.json");

    /// <summary>
    /// Returns a service of the Collector that uses its real settings.
    /// </summary>
    public static TService Get<TService>()
        where TService : notnull =>
        new ServiceCollection()
            .AddCollector(Collector)
            .BuildServiceProvider()
            .GetRequiredService<TService>();

    private static IConfiguration Read(params string[] fileNames)
    {
        var builder = new ConfigurationBuilder().SetBasePath(AppContext.BaseDirectory);

        foreach (var fileName in fileNames)
            builder.AddJsonFile(fileName);

        return builder.Build();
    }
}
