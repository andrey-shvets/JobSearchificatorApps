using JobSearch.Data;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace JobReviewer.Api.Data;

/// <summary>
/// Reports unhealthy when the SQLite file named by the <c>Default</c> connection string, or any of its tables, does not exist, and when the app does not support the schema version of the database.
/// </summary>
internal sealed class DatabaseHealthCheck(SqliteConnectionFactory connectionFactory, DatabaseMigrator databaseMigrator) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        if (!connectionFactory.DatabaseFileExists())
            return HealthCheckResult.Unhealthy($"Database file not found: '{connectionFactory.DatabasePath}'.");

        var schemaVersions = await databaseMigrator.GetVersionsAsync(cancellationToken);

        if (schemaVersions.IsDatabaseNewer)
            return HealthCheckResult.Unhealthy($"The database has schema version {schemaVersions.Database}, but this app supports only versions up to {schemaVersions.Supported}.");

        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        var missingTables = await SqliteSchema.GetMissingTablesAsync(connection, cancellationToken);

        if (missingTables.Count > 0)
            return HealthCheckResult.Unhealthy($"Tables not found: {string.Join(", ", missingTables)}.");

        return HealthCheckResult.Healthy();
    }
}
