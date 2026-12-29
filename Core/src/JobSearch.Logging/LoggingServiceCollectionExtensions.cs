using System.Globalization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Serilog;
using Serilog.Events;

namespace JobSearch.Logging;

public static class LoggingServiceCollectionExtensions
{
    /// <summary>
    /// Writes all <c>ILogger</c> messages as readable text to the console, and as JSON to the file <c>{appName}-logs-{date}.json</c>. Each day has its own
    /// file, and the newest 14 are kept. The levels come from the configuration section <c>Serilog</c>, the folder from <see cref="LogFileOptions"/>;
    /// both are read from the registered <c>IConfiguration</c> when the first logger is created.
    /// When a file cannot be written, the app keeps working, and the problem is written to the error output.
    /// </summary>
    /// <param name="services">Services of the app.</param>
    /// <param name="appName">Name of the app, the first part of the file name.</param>
    public static IServiceCollection AddJobSearchLogging(this IServiceCollection services, string appName)
    {
        services.AddLogging();

        // The static logger stays unchanged: tests run several apps in one process.
        return services.AddSerilog(
            (provider, loggerConfiguration) => Configure(loggerConfiguration, provider.GetRequiredService<IConfiguration>(), appName),
            preserveStaticLogger: true);
    }

    private static void Configure(LoggerConfiguration loggerConfiguration, IConfiguration configuration, string appName)
    {
        loggerConfiguration
            .ReadFrom.Configuration(configuration)
            .Enrich.FromLogContext()
            .WriteTo.Console(formatProvider: CultureInfo.InvariantCulture, standardErrorFromLevel: LogEventLevel.Error);

        DailyJsonFile.TryAdd(loggerConfiguration, configuration, $"{appName}-logs");
    }
}
