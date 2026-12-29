using Microsoft.Extensions.Configuration;
using Serilog;
using Serilog.Core;
using SerilogTracing;
using SerilogTracing.Configuration;

namespace JobSearch.Logging;

/// <summary>
/// Writes the finished activities of the process to the trace file until it is disposed. Its logger is separate from the logger of the app, so traces and log
/// messages never reach the same output.
/// </summary>
internal sealed class TraceWriter : IDisposable
{
    public TraceWriter(IConfiguration configuration, string appName, Action<ActivityListenerInstrumentationConfiguration>? instrument)
    {
        var loggerConfiguration = new LoggerConfiguration();

        if (!DailyJsonFile.TryAdd(loggerConfiguration, configuration, $"{appName}-traces"))
            return;

        var listenerConfiguration = new ActivityListenerConfiguration();
        instrument?.Invoke(listenerConfiguration.Instrument);

        // An activity can finish after the listener was disposed. Serilog would then open a file that nothing closes.
        Logger = loggerConfiguration.Filter.ByExcluding(_ => IsDisposed).CreateLogger();
        Listener = listenerConfiguration.TraceTo(Logger);
    }

    private Logger? Logger { get; }

    private IDisposable? Listener { get; }

    private bool IsDisposed { get; set; }

    public void Dispose()
    {
        IsDisposed = true;
        Listener?.Dispose();
        Logger?.Dispose();
    }
}
