using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace JobReviewer.Api.Data;

/// <summary>
/// Reports unhealthy when the SQLite file named by the <c>Default</c> connection string, or any of the tables the API uses, does not exist.
/// </summary>
internal sealed class DatabaseHealthCheck(SqliteConnectionFactory connectionFactory) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        if (!connectionFactory.DatabaseFileExists())
            return HealthCheckResult.Unhealthy($"Database file not found: '{connectionFactory.DatabasePath}'.");

        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        var missingTables = await SqliteSchema.GetMissingTablesAsync(connection, cancellationToken);

        if (missingTables.Count > 0)
            return HealthCheckResult.Unhealthy($"Tables not found: {string.Join(", ", missingTables)}.");

        return HealthCheckResult.Healthy();
    }
}
