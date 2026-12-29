using Microsoft.Extensions.Configuration;
using Serilog;
using Serilog.Debugging;
using Serilog.Formatting.Json;

namespace JobSearch.Logging;

/// <summary>
/// The files for logs and for traces have the same format, folder and limit.
/// </summary>
internal static class DailyJsonFile
{
    private const int KeptFiles = 14;

    /// <summary>
    /// Writes one JSON object per line to <c>{name}-{date}.json</c> in the folder from <see cref="LogFileOptions"/>. Returns false, and writes no files, when
    /// the folder is empty.
    /// </summary>
    public static bool TryAdd(LoggerConfiguration loggerConfiguration, IConfiguration configuration, string name)
    {
        var logFiles = configuration.GetSection(LogFileOptions.SectionKey).Get<LogFileOptions>() ?? new LogFileOptions();

        if (string.IsNullOrWhiteSpace(logFiles.Folder))
            return false;

        // Serilog keeps problems of its outputs to itself by default.
        SelfLog.Enable(problem => Console.Error.WriteLine(problem));

        // Serilog adds the date before the extension.
        var filePath = Path.Combine(AppContext.BaseDirectory, logFiles.Folder, $"{name}-.json");
        loggerConfiguration.WriteTo.File(new JsonFormatter(renderMessage: true), filePath, rollingInterval: RollingInterval.Day, retainedFileCountLimit: KeptFiles);

        return true;
    }
}
