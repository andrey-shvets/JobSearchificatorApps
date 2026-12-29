using JobEvaluator.Context;
using JobEvaluator.Evaluating;
using JobSearch.Data;
using JobSearch.Data.Evaluations;
using JobSearch.Data.Jobs;
using JobSearch.Logging;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Time.Testing;

namespace JobEvaluator.Tests.Infrastructure;

/// <summary>
/// The Evaluator with one context file and a real database file, which does not exist until the test creates it. All files are deleted at the end of the test.
/// </summary>
public sealed class TestEvaluator : IAsyncDisposable
{
    /// <summary>
    /// Initializes a new instance of the <see cref="TestEvaluator"/> class. Without <paramref name="jobEvaluator"/> it uses the registered one.
    /// </summary>
    public TestEvaluator(IJobEvaluator? jobEvaluator = null, params (string Key, string? Value)[] settings)
        : this(services => AddIfSet(services, jobEvaluator), settings)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="TestEvaluator"/> class, in which <paramref name="replaceServices"/> can replace registered services.
    /// </summary>
    public TestEvaluator(Action<IServiceCollection> replaceServices, params (string Key, string? Value)[] settings)
    {
        ContextFolder.AddFile(ContextFile.Name, ContextFile.Content);

        // Without pooling the file is closed after each use, so it can be deleted.
        var connectionString = new SqliteConnectionStringBuilder { DataSource = DatabasePath, Pooling = false }.ToString();

        var defaultSettings = new Dictionary<string, string?>
        {
            ["LogFiles:Folder"] = string.Empty,
            ["ConnectionStrings:Default"] = connectionString,
            ["EvaluationContext:Folder"] = ContextFolder.FolderPath,
        };

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(defaultSettings)
            .AddInMemoryCollection(settings.ToDictionary(setting => setting.Key, setting => setting.Value))
            .Build();

        Arguments = [.. configuration.AsEnumerable().Where(setting => setting.Value is not null).Select(setting => $"--{setting.Key}={setting.Value}")];

        var services = new ServiceCollection()
            .AddSingleton<IConfiguration>(configuration)
            .AddEvaluator(configuration)
            .AddSingleton<TimeProvider>(Time)
            .AddSingleton<ILogger<EvaluationRun>>(RunLogger);

        replaceServices(services);
        Services = services.BuildServiceProvider();
    }

    /// <summary>
    /// The only file of the Evaluation Context.
    /// </summary>
    public static ContextFile ContextFile { get; } = new("cv.md", "Ten years of .NET.");

    public FakeTimeProvider Time { get; } = new(new DateTimeOffset(2026, 12, 29, 9, 30, 0, TimeSpan.Zero));

    /// <summary>
    /// The log messages of the runs.
    /// </summary>
    public FakeLogCollector Log => RunLogger.Collector;

    /// <summary>
    /// The settings as command-line arguments, for a start of the console app.
    /// </summary>
    public string[] Arguments { get; }

    public bool DatabaseExists => File.Exists(DatabasePath);

    private ContextFolder ContextFolder { get; } = new();

    private string DatabasePath { get; } = Path.Combine(AppContext.BaseDirectory, $"{Guid.NewGuid():N}.db");

    private FakeLogger<EvaluationRun> RunLogger { get; } = new();

    private ServiceProvider Services { get; }

    /// <summary>
    /// Creates a database with all tables and adds <paramref name="jobs"/>. Returns their IDs.
    /// </summary>
    public async Task<IReadOnlyList<long>> CreateDatabaseAsync(params Job[] jobs)
    {
        await CreateDatabaseFileAsync(string.Empty);
        await Services.GetRequiredService<DatabaseMigrator>().MigrateAsync(CancellationToken.None);
        await using var scope = Services.CreateAsyncScope();
        var jobsRepository = scope.ServiceProvider.GetRequiredService<IJobsRepository>();
        var metadata = new JobMetadata { TitleType = "Software Developer", Salary = null };
        var jobIds = new List<long>();

        foreach (var job in jobs)
            jobIds.Add(await jobsRepository.AddAsync(job, metadata, CancellationToken.None));

        return jobIds;
    }

    /// <summary>
    /// Creates the database file with <paramref name="content"/>. SQLite treats an empty file as an empty database.
    /// </summary>
    public Task CreateDatabaseFileAsync(string content) => File.WriteAllTextAsync(DatabasePath, content);

    /// <summary>
    /// Creates a database with a newer schema version than the Evaluator supports.
    /// </summary>
    public async Task CreateNewerDatabaseAsync()
    {
        await CreateDatabaseFileAsync(string.Empty);
        var newerScript = new MigrationScript(MigrationScript.All.Max(script => script.Version) + 1, "CREATE TABLE newer (value TEXT)");
        var newerMigrator = new DatabaseMigrator(Services.GetRequiredService<SqliteConnectionFactory>(), [.. MigrationScript.All, newerScript]);
        await newerMigrator.MigrateAsync(CancellationToken.None);
    }

    public async Task RunAsync(CancellationToken cancellationToken = default)
    {
        await using var scope = Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<EvaluationRun>().RunAsync(cancellationToken);
    }

    public void StartTracing() => Services.StartTracing();

    /// <summary>
    /// Stops the Evaluator, which closes its files.
    /// </summary>
    public ValueTask StopAsync() => Services.DisposeAsync();

    public async Task<JobDetail?> GetJobAsync(long jobId)
    {
        await using var scope = Services.CreateAsyncScope();

        return await scope.ServiceProvider.GetRequiredService<IJobsRepository>().GetByIdAsync(jobId, CancellationToken.None);
    }

    public async Task<Evaluation?> GetEvaluationAsync(long jobId)
    {
        await using var scope = Services.CreateAsyncScope();

        return await scope.ServiceProvider.GetRequiredService<IEvaluationRepository>().GetAsync(jobId, CancellationToken.None);
    }

    public async Task SaveEvaluationAsync(Evaluation evaluation)
    {
        await using var scope = Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IEvaluationRepository>().SaveAsync(evaluation, CancellationToken.None);
    }

    public async ValueTask DisposeAsync()
    {
        await Services.DisposeAsync();
        ContextFolder.Dispose();
        File.Delete(DatabasePath);
    }

    private static void AddIfSet(IServiceCollection services, IJobEvaluator? jobEvaluator)
    {
        if (jobEvaluator is not null)
            services.AddSingleton(jobEvaluator);
    }
}
