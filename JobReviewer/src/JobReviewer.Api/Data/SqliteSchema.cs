using System.Data.Common;
using Dapper;

namespace JobReviewer.Api.Data;

/// <summary>
/// Tables the API uses, and creation of the missing ones.
/// </summary>
internal static class SqliteSchema
{
    // jobs first: evaluation references it.
    private static IReadOnlyList<string> Tables { get; } = ["jobs", "evaluation", "review"];

    /// <summary>
    /// Returns the tables the API uses that do not exist in the database.
    /// </summary>
    public static async Task<IReadOnlyList<string>> GetMissingTablesAsync(DbConnection connection, CancellationToken cancellationToken)
    {
        const string ExistingTablesSql = "SELECT name FROM sqlite_master WHERE type = 'table'";
        var existingTables = await connection.QueryAsync<string>(new CommandDefinition(ExistingTablesSql, cancellationToken: cancellationToken));

        return [.. Tables.Except(existingTables)];
    }

    /// <summary>
    /// Creates the missing tables; existing tables and their data stay unchanged.
    /// </summary>
    public static async Task CreateMissingTablesAsync(DbConnection connection, CancellationToken cancellationToken)
    {
        foreach (var table in Tables)
        {
            var createTableSql = await ReadScriptAsync($"{table}.sql", cancellationToken);
            await connection.ExecuteAsync(new CommandDefinition(createTableSql, cancellationToken: cancellationToken));
        }
    }

    private static async Task<string> ReadScriptAsync(string name, CancellationToken cancellationToken)
    {
        await using var script = typeof(SqliteSchema).Assembly.GetManifestResourceStream(name)
            ?? throw new InvalidOperationException($"Embedded resource '{name}' not found.");
        using var reader = new StreamReader(script);

        return await reader.ReadToEndAsync(cancellationToken);
    }
}
