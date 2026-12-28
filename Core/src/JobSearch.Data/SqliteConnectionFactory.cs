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

    // ReadWrite, not the default ReadWriteCreate: creating the file belongs to the Collector.
    private SqliteOpenMode OpenMode { get; set; } = SqliteOpenMode.ReadWrite;

    public bool DatabaseFileExists() => File.Exists(DatabasePath);

    /// <summary>
    /// Opens all further connections read-only.
    /// </summary>
    public void UseReadOnly() => OpenMode = SqliteOpenMode.ReadOnly;

    public async Task<SqliteConnection> OpenAsync(CancellationToken cancellationToken)
    {
        var connectionString = new SqliteConnectionStringBuilder(configuration.GetConnectionString("Default"))
        {
            Mode = OpenMode,
        };

        var connection = new SqliteConnection(connectionString.ToString());
        connection.CreateCollation(TextCollation, StringComparer.InvariantCultureIgnoreCase.Compare);
        await connection.OpenAsync(cancellationToken);

        return connection;
    }
}
