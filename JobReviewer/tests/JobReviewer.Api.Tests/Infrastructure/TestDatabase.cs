using Microsoft.Data.Sqlite;

namespace JobReviewer.Api.Tests.Infrastructure;

/// <summary>
/// SQLite database files used by tests. They live in the test run directory and are removed at the start of each test session,
/// except in a mutation run, where several test processes use the folder at the same time.
/// </summary>
public static class TestDatabase
{
    public const string FolderName = "TestDatabases";

    public static string Folder { get; } = Path.Combine(AppContext.BaseDirectory, FolderName);

    // Stryker.NET sets this variable in every test process it starts.
    private static bool IsMutationRun => Environment.GetEnvironmentVariable("STRYKER_MUTANT_FILE") is not null;

    public static string NewPath() => Path.Combine(Folder, $"{Guid.NewGuid():N}.db");

    public static string ConnectionString(string path) => new SqliteConnectionStringBuilder { DataSource = path }.ToString();

    /// <summary>
    /// Creates an empty database file.
    /// </summary>
    public static void Create(string path)
    {
        using var connection = new SqliteConnection(ConnectionString(path));
        connection.Open();
    }

    public static void ResetFolder()
    {
        if (!IsMutationRun && Directory.Exists(Folder))
        {
            SqliteConnection.ClearAllPools();
            Directory.Delete(Folder, recursive: true);
        }

        Directory.CreateDirectory(Folder);
    }
}
