using Microsoft.Data.Sqlite;

namespace JobReviewer.Api.Data;

/// <summary>
/// Opens connections to the database named by the <c>Default</c> connection string.
/// </summary>
internal sealed class SqliteConnectionFactory(IConfiguration configuration)
{
    /// <summary>
    /// Collation for sorting text: ignores letter case and places <c>Ł</c> next to <c>L</c>. SQLite's <c>NOCASE</c> knows only the letters A–Z.
    /// </summary>
    public const string TextCollation = "TEXT_ORDER";

    public string DatabasePath => new SqliteConnectionStringBuilder(configuration.GetConnectionString("Default")).DataSource;

    public bool DatabaseFileExists() => File.Exists(DatabasePath);

    public async Task<SqliteConnection> OpenAsync(CancellationToken cancellationToken)
    {
        // ReadWrite, not the default ReadWriteCreate: creating the file belongs to the Collector.
        var connectionString = new SqliteConnectionStringBuilder(configuration.GetConnectionString("Default"))
        {
            Mode = SqliteOpenMode.ReadWrite,
        };

        var connection = new SqliteConnection(connectionString.ToString());
        connection.CreateCollation(TextCollation, StringComparer.InvariantCultureIgnoreCase.Compare);
        await connection.OpenAsync(cancellationToken);

        return connection;
    }
}
