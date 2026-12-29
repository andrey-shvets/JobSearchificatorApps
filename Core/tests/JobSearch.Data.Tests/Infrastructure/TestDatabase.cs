using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace JobSearch.Data.Tests.Infrastructure;

/// <summary>
/// A SQLite database file with the services of the data project. The file is deleted at the end of the test.
/// </summary>
public sealed class TestDatabase : IAsyncDisposable
{
    // Position in the file header, and the values SQLite stores there (https://www.sqlite.org/fileformat.html).
    private const int JournalModePosition = 18;

    private const byte RollbackMode = 1;

    private const byte WalMode = 2;

    /// <summary>
    /// Initializes a new instance of the <see cref="TestDatabase"/> class with an empty database.
    /// </summary>
    public TestDatabase()
        : this(Path.Combine(AppContext.BaseDirectory, NewFileName()))
    {
        // SQLite treats an empty file as an empty database.
        File.WriteAllBytes(FilePath, []);
    }

    private TestDatabase(string filePath)
    {
        FilePath = filePath;

        // Without pooling the file is closed after each use, so it can be deleted.
        var connectionString = new SqliteConnectionStringBuilder { DataSource = FilePath, Pooling = false }.ToString();

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:Default"] = connectionString })
            .Build();

        Services = new ServiceCollection()
            .AddSingleton<IConfiguration>(configuration)
            .AddJobSearchData()
            .BuildServiceProvider();
    }

    public bool UsesWalMode => File.ReadAllBytes(FilePath)[JournalModePosition] == WalMode;

    private string FilePath { get; }

    private ServiceProvider Services { get; }

    /// <summary>
    /// Returns a database whose file does not exist yet.
    /// </summary>
    public static TestDatabase WithoutFile() => new(Path.Combine(AppContext.BaseDirectory, NewFileName()));

    /// <summary>
    /// Returns a database whose file and folder do not exist.
    /// </summary>
    public static TestDatabase WithoutFolder() => new(Path.Combine(AppContext.BaseDirectory, $"{Guid.NewGuid():N}", NewFileName()));

    /// <summary>
    /// Returns a database with all tables and without jobs.
    /// </summary>
    public static async Task<TestDatabase> CreateMigratedAsync()
    {
        var database = new TestDatabase();
        await database.Get<DatabaseMigrator>().MigrateAsync(CancellationToken.None);

        return database;
    }

    public TService Get<TService>()
        where TService : notnull => Services.GetRequiredService<TService>();

    public DatabaseMigrator MigratorWith(params MigrationScript[] scripts) => new(Get<SqliteConnectionFactory>(), scripts);

    public async Task<IReadOnlyList<string>> GetTablesAsync()
    {
        await using var connection = await Get<SqliteConnectionFactory>().OpenAsync(CancellationToken.None);

        return await SqliteSchema.GetExistingTablesAsync(connection, CancellationToken.None);
    }

    /// <summary>
    /// Changes the file to the journal mode a new SQLite database has. No connection may be open.
    /// </summary>
    public async Task TurnOffWalModeAsync()
    {
        var content = await File.ReadAllBytesAsync(FilePath);

        // The mode is stored twice: for writing and for reading.
        content[JournalModePosition] = RollbackMode;
        content[JournalModePosition + 1] = RollbackMode;
        await File.WriteAllBytesAsync(FilePath, content);
    }

    public async ValueTask DisposeAsync()
    {
        await Services.DisposeAsync();

        if (File.Exists(FilePath))
            File.Delete(FilePath);
    }

    private static string NewFileName() => $"{Guid.NewGuid():N}.db";
}
