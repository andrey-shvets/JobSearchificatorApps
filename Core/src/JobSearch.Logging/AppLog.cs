using System.Reflection;
using Microsoft.Extensions.Logging;

namespace JobSearch.Logging;

/// <summary>
/// Log messages that are the same in all apps.
/// </summary>
public static partial class AppLog
{
    /// <summary>
    /// Logs that <paramref name="app"/> started, with its name and its version without the commit, for example "JobCollector 0.1.15 started.".
    /// </summary>
    public static void LogAppStarted(this ILogger logger, Assembly app)
    {
        var appName = app.GetName().Name;

        // The build writes the version as "0.1.15+<commit>".
        var version = app.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0];
        LogStarted(logger, appName, version);
    }

    // "l" is Serilog's format for literal text: without it, the message in the log file has quotation marks around both values.
    [LoggerMessage(Level = LogLevel.Information, Message = "{AppName:l} {Version:l} started.")]
    private static partial void LogStarted(ILogger logger, string? appName, string? version);
}
