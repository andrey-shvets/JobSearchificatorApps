using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace JobSearch.Data.Tests.Infrastructure;

/// <summary>
/// An empty SQLite database file with the services of the data project. The file is deleted at the end of the test.
/// </summary>
public sealed class TestDatabase : IAsyncDisposable
{
    public TestDatabase()
    {
        // SQLite treats an empty file as an empty database.
        File.WriteAllBytes(FilePath, []);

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

    private string FilePath { get; } = Path.Combine(AppContext.BaseDirectory, $"{Guid.NewGuid():N}.db");

    private ServiceProvider Services { get; }

    public TService Get<TService>()
        where TService : notnull => Services.GetRequiredService<TService>();

    public DatabaseMigrator MigratorWith(params MigrationScript[] scripts) => new(Get<SqliteConnectionFactory>(), scripts);

    public async Task<IReadOnlyList<string>> GetTablesAsync()
    {
        await using var connection = await Get<SqliteConnectionFactory>().OpenAsync(CancellationToken.None);

        return await SqliteSchema.GetExistingTablesAsync(connection, CancellationToken.None);
    }

    public async ValueTask DisposeAsync()
    {
        await Services.DisposeAsync();
        File.Delete(FilePath);
    }
}
