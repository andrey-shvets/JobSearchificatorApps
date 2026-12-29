using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SerilogTracing.Configuration;

namespace JobSearch.Logging;

public static class TracingExtensions
{
    /// <summary>
    /// Adds the trace file <c>{appName}-traces-{date}.json</c>, with the folder, the daily files and the limit of the log files. It is written only after
    /// <see cref="StartTracing"/>.
    /// </summary>
    /// <param name="services">Services of the app.</param>
    /// <param name="appName">Name of the app, the first part of the file name.</param>
    /// <param name="instrument">Adds the instrumentation of a framework, for example ASP.NET Core.</param>
    public static IServiceCollection AddJobSearchTracing(
        this IServiceCollection services,
        string appName,
        Action<ActivityListenerInstrumentationConfiguration>? instrument = null)
    {
        return services.AddSingleton(provider => new TraceWriter(provider.GetRequiredService<IConfiguration>(), appName, instrument));
    }

    /// <summary>
    /// Starts to write each finished <see cref="System.Diagnostics.Activity"/> of the process to the trace file, until <paramref name="services"/> is disposed.
    /// Does nothing when no folder is configured.
    /// </summary>
    public static void StartTracing(this IServiceProvider services) => services.GetRequiredService<TraceWriter>();
}
