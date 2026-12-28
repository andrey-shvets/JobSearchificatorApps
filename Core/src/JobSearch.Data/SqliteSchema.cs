using System.Data.Common;
using Dapper;

namespace JobSearch.Data;

/// <summary>
/// Tables of a migrated database.
/// </summary>
public static class SqliteSchema
{
    public static IReadOnlyList<string> Tables => ["jobs", "job_metadata", "evaluation", "review"];

    /// <summary>
    /// Returns the tables that do not exist in the database.
    /// </summary>
    public static async Task<IReadOnlyList<string>> GetMissingTablesAsync(DbConnection connection, CancellationToken cancellationToken)
    {
        var existingTables = await GetExistingTablesAsync(connection, cancellationToken);

        return [.. Tables.Except(existingTables)];
    }

    /// <summary>
    /// Returns all tables in the database.
    /// </summary>
    public static async Task<IReadOnlyList<string>> GetExistingTablesAsync(DbConnection connection, CancellationToken cancellationToken)
    {
        const string ExistingTablesSql = "SELECT name FROM sqlite_master WHERE type = 'table'";
        var existingTables = await connection.QueryAsync<string>(new CommandDefinition(ExistingTablesSql, cancellationToken: cancellationToken));

        return [.. existingTables];
    }
}
