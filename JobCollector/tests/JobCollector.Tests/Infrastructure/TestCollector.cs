using JobCollector.Browser;
using JobCollector.Collecting;
using JobCollector.Extraction;
using JobSearch.Data;
using JobSearch.Data.Jobs;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Time.Testing;

namespace JobCollector.Tests.Infrastructure;

/// <summary>
/// The Collector with <see cref="FakeLinkedIn"/> and a real database file, which does not exist until the first run. The file is deleted at the end of the test.
/// </summary>
public sealed class TestCollector : IAsyncDisposable
{
    public const string SearchName = "Test search";

    public TestCollector(params (string Key, string? Value)[] settings)
    {
        LinkedIn = new FakeLinkedIn(Time);

        // Without pooling the file is closed after each use, so it can be deleted.
        var connectionString = new SqliteConnectionStringBuilder { DataSource = DatabasePath, Pooling = false }.ToString();

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(DefaultSettings)
            .AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:Default"] = connectionString })
            .AddInMemoryCollection(settings.ToDictionary(setting => setting.Key, setting => setting.Value))
            .Build();

        Services = new ServiceCollection()
            .AddSingleton<IConfiguration>(configuration)
            .AddCollector(configuration)
            .AddSingleton<TimeProvider>(Time)
            .AddSingleton<ILogger<CollectRun>>(RunLogger)
            .AddSingleton<IPageLoader>(LinkedIn)
            .AddSingleton<ISearchPageExtractor>(LinkedIn)
            .AddSingleton<IJobPageExtractor>(LinkedIn)
            .BuildServiceProvider();
    }

    public FakeLinkedIn LinkedIn { get; }

    public FakeTimeProvider Time { get; } = new(new DateTimeOffset(2026, 12, 29, 9, 30, 0, TimeSpan.Zero));

    /// <summary>
    /// The log messages of the runs.
    /// </summary>
    public FakeLogCollector Log => RunLogger.Collector;

    public bool DatabaseExists => File.Exists(DatabasePath);

    private static Dictionary<string, string?> DefaultSettings { get; } = new()
    {
        ["LogFiles:Folder"] = string.Empty,
        ["Search:Name"] = SearchName,
        ["Search:Link"] = FakeLinkedIn.SearchLink,
        ["Collecting:BatchSize"] = "3",
        ["Collecting:MaxBatches"] = "1",
        ["Collecting:MinPause"] = "00:00:00",
        ["Collecting:MaxPause"] = "00:00:00",
        ["TitleTypeRules:0:TitleType"] = "Software Developer",
        ["TitleTypeRules:0:Pattern"] = "software",
    };

    private string DatabasePath { get; } = Path.Combine(AppContext.BaseDirectory, $"{Guid.NewGuid():N}.db");

    private FakeLogger<CollectRun> RunLogger { get; } = new();

    private ServiceProvider Services { get; }

    public async Task RunAsync()
    {
        await using var scope = Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<CollectRun>().RunAsync(CancellationToken.None);
    }

    /// <summary>
    /// Returns all saved jobs, in the order they were added.
    /// </summary>
    public async Task<IReadOnlyList<JobDetail>> GetSavedJobsAsync()
    {
        await using var scope = Services.CreateAsyncScope();
        var jobsRepository = scope.ServiceProvider.GetRequiredService<IJobsRepository>();
        var noFilter = new JobsFilter(Title: null, Verdicts: [], TitleTypes: [], WorkplaceTypes: [], ReviewStatuses: [], FetchedFrom: null, FetchedTo: null);
        var order = new JobsOrder(JobSortField.FetchedAt, IsReversed: false);
        var page = await jobsRepository.GetPageAsync(noFilter, order, titleTypeOrder: [], page: 1, pageSize: 100, CancellationToken.None);
        var savedJobs = new List<JobDetail>();

        foreach (var jobId in page.Items.Select(item => item.Id).Order())
        {
            var savedJob = await jobsRepository.GetByIdAsync(jobId, CancellationToken.None);
            savedJobs.Add(savedJob!);
        }

        return savedJobs;
    }

    /// <summary>
    /// Creates a database with a newer schema version than the Collector supports.
    /// </summary>
    public async Task CreateNewerDatabaseAsync()
    {
        // SQLite treats an empty file as an empty database.
        await File.WriteAllBytesAsync(DatabasePath, []);

        var newerScript = new MigrationScript(MigrationScript.All.Max(script => script.Version) + 1, "CREATE TABLE newer (value TEXT)");
        var newerMigrator = new DatabaseMigrator(Services.GetRequiredService<SqliteConnectionFactory>(), [.. MigrationScript.All, newerScript]);
        await newerMigrator.MigrateAsync(CancellationToken.None);
    }

    public void DeleteDatabase() => File.Delete(DatabasePath);

    public async ValueTask DisposeAsync()
    {
        await Services.DisposeAsync();
        DeleteDatabase();
    }
}
