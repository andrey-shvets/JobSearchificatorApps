using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace JobSearch.Logging.Tests.Infrastructure;

/// <summary>
/// An app with the logging of the solution, a name of its own, and by default a log folder of its own. The files are deleted at the end of the test.
/// </summary>
public sealed class TestApp : IAsyncDisposable
{
    public TestApp(params (string Key, string? Value)[] settings)
    {
        var values = new Dictionary<string, string?> { [FolderSetting] = OwnFolder };

        foreach (var (key, value) in settings)
            values[key] = value;

        // Null means that the setting is missing. A setting with the value null would replace the default value.
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(values.Where(setting => setting.Value is not null))
            .Build();

        Services = new ServiceCollection()
            .AddSingleton<IConfiguration>(configuration)
            .AddJobSearchLogging(Name)
            .AddJobSearchTracing(Name)
            .BuildServiceProvider();
    }

    public static string FolderSetting => $"{LogFileOptions.SectionKey}:{nameof(LogFileOptions.Folder)}";

    public static string DefaultFolder { get; } = Path.Combine(AppContext.BaseDirectory, "logs");

    public string Name { get; } = $"app{Guid.NewGuid():N}";

    public string OwnFolder { get; } = Path.Combine(AppContext.BaseDirectory, $"logs-{Guid.NewGuid():N}");

    public ILogger Logger => Services.GetRequiredService<ILogger<TestApp>>();

    private ServiceProvider Services { get; }

    public string FileNameOf(DateTime day, string content = "logs") => $"{Name}-{content}-{day.ToString("yyyyMMdd", CultureInfo.InvariantCulture)}.json";

    public string[] FileNamesIn(string folder)
    {
        if (!Directory.Exists(folder))
            return [];

        return [.. Directory.GetFiles(folder, $"{Name}*").Select(path => Path.GetFileName(path)).Order(StringComparer.Ordinal)];
    }

    public void StartTracing() => Services.StartTracing();

    /// <summary>
    /// Stops the app, which closes its files, and returns the entries of its only log file.
    /// </summary>
    public Task<LogEntry[]> StopAndReadEntriesAsync() => StopAndReadAsync("logs");

    /// <summary>
    /// Stops the app, which closes its files, and returns the entries of its only trace file. They include activities of tests that run at the same time.
    /// </summary>
    public Task<LogEntry[]> StopAndReadTracesAsync() => StopAndReadAsync("traces");

    public async ValueTask DisposeAsync()
    {
        await Services.DisposeAsync();

        if (Directory.Exists(OwnFolder))
            Directory.Delete(OwnFolder, recursive: true);

        foreach (var fileName in FileNamesIn(DefaultFolder))
            File.Delete(Path.Combine(DefaultFolder, fileName));
    }

    private async Task<LogEntry[]> StopAndReadAsync(string content)
    {
        await Services.DisposeAsync();
        var filePath = Directory.GetFiles(OwnFolder, $"{Name}-{content}-*.json").Single();
        var lines = await File.ReadAllLinesAsync(filePath);

        return [.. lines.Select(line => JsonSerializer.Deserialize<LogEntry>(line)!)];
    }
}
