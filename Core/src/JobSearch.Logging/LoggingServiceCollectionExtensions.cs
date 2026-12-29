using System.Globalization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Serilog;
using Serilog.Debugging;
using Serilog.Events;
using Serilog.Formatting.Json;

namespace JobSearch.Logging;

public static class LoggingServiceCollectionExtensions
{
    private const int KeptFiles = 14;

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
        // Serilog keeps problems of its outputs to itself by default.
        SelfLog.Enable(problem => Console.Error.WriteLine(problem));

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

        var logFiles = configuration.GetSection(LogFileOptions.SectionKey).Get<LogFileOptions>() ?? new LogFileOptions();

        if (string.IsNullOrWhiteSpace(logFiles.Folder))
            return;

        // Serilog adds the date before the extension.
        var filePath = Path.Combine(AppContext.BaseDirectory, logFiles.Folder, $"{appName}-logs-.json");
        loggerConfiguration.WriteTo.File(new JsonFormatter(renderMessage: true), filePath, rollingInterval: RollingInterval.Day, retainedFileCountLimit: KeptFiles);
    }
}
