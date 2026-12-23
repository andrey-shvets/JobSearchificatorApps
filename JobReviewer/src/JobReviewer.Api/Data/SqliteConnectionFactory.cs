using Microsoft.Data.Sqlite;

namespace JobReviewer.Api.Data;

/// <summary>
/// Opens connections to the database named by the <c>Default</c> connection string.
/// </summary>
internal sealed class SqliteConnectionFactory(IConfiguration configuration)
{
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
        await connection.OpenAsync(cancellationToken);

        return connection;
    }
}
