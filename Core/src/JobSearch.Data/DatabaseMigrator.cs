using System.Data.Common;
using Dapper;

namespace JobSearch.Data;

/// <summary>
/// Migrates the database with <paramref name="scripts"/>. The database file stores its schema version in <c>PRAGMA user_version</c>.
/// </summary>
public sealed class DatabaseMigrator(SqliteConnectionFactory connectionFactory, IReadOnlyList<MigrationScript> scripts)
{
    private int SupportedVersion { get; } = scripts.Max(script => script.Version);

    /// <summary>
    /// Runs the missing scripts in one transaction: when one fails, the database stays unchanged. A database newer than the scripts also
    /// stays unchanged; the calling app decides what to do with it.
    /// </summary>
    /// <returns>The versions after the migration.</returns>
    public async Task<SchemaVersions> MigrateAsync(CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        var databaseVersion = await ReadVersionAsync(connection, transaction, cancellationToken);

        foreach (var script in scripts.Where(script => script.Version > databaseVersion))
        {
            // A PRAGMA takes no parameters.
            var sql = $"{script.Sql}; PRAGMA user_version = {script.Version};";
            await connection.ExecuteAsync(new CommandDefinition(sql, transaction: transaction, cancellationToken: cancellationToken));
        }

        await transaction.CommitAsync(cancellationToken);

        return new SchemaVersions(Math.Max(databaseVersion, SupportedVersion), SupportedVersion);
    }

    /// <summary>
    /// Reads the versions without changing the database.
    /// </summary>
    public async Task<SchemaVersions> GetVersionsAsync(CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        var databaseVersion = await ReadVersionAsync(connection, transaction: null, cancellationToken);

        return new SchemaVersions(databaseVersion, SupportedVersion);
    }

    private static Task<int> ReadVersionAsync(DbConnection connection, DbTransaction? transaction, CancellationToken cancellationToken) =>
        connection.ExecuteScalarAsync<int>(new CommandDefinition("PRAGMA user_version", transaction: transaction, cancellationToken: cancellationToken));
}
