using Microsoft.Data.Sqlite;

namespace JobReviewer.Api.Tests.Infrastructure;

/// <summary>
/// SQLite database files used by tests. They live in the test run directory and are removed at the start of each test session.
/// </summary>
public static class TestDatabase
{
    public const string FolderName = "TestDatabases";

    public static string Folder { get; } = Path.Combine(AppContext.BaseDirectory, FolderName);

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
        SqliteConnection.ClearAllPools();

        if (Directory.Exists(Folder))
            Directory.Delete(Folder, recursive: true);

        Directory.CreateDirectory(Folder);
    }
}
