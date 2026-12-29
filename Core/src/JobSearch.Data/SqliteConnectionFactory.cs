using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;

namespace JobSearch.Data;

/// <summary>
/// Opens connections to the database named by the <c>Default</c> connection string.
/// </summary>
public sealed class SqliteConnectionFactory(IConfiguration configuration)
{
    /// <summary>
    /// Collation for sorting text: ignores letter case and places <c>Ł</c> next to <c>L</c>. SQLite's <c>NOCASE</c> knows only the letters A–Z.
    /// </summary>
    public const string TextCollation = "TEXT_ORDER";

    public string DatabasePath => new SqliteConnectionStringBuilder(configuration.GetConnectionString("Default")).DataSource;

    // ReadWrite, not the default ReadWriteCreate: only CreateDatabaseFileAsync creates the file.
    private SqliteOpenMode OpenMode { get; set; } = SqliteOpenMode.ReadWrite;

    public bool DatabaseFileExists() => File.Exists(DatabasePath);

    /// <summary>
    /// Opens all further connections read-only.
    /// </summary>
    public void UseReadOnly() => OpenMode = SqliteOpenMode.ReadOnly;

    /// <summary>
    /// Creates an empty database file when none exists. Its folder must exist.
    /// </summary>
    public async Task CreateDatabaseFileAsync(CancellationToken cancellationToken)
    {
        await using var connection = await OpenAsync(SqliteOpenMode.ReadWriteCreate, cancellationToken);
    }

    public Task<SqliteConnection> OpenAsync(CancellationToken cancellationToken) => OpenAsync(OpenMode, cancellationToken);

    private async Task<SqliteConnection> OpenAsync(SqliteOpenMode openMode, CancellationToken cancellationToken)
    {
        var connectionString = new SqliteConnectionStringBuilder(configuration.GetConnectionString("Default"))
        {
            Mode = openMode,
        };

        var connection = new SqliteConnection(connectionString.ToString());
        connection.CreateCollation(TextCollation, StringComparer.InvariantCultureIgnoreCase.Compare);
        await connection.OpenAsync(cancellationToken);

        return connection;
    }
}
