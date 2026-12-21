using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace JobReviewer.Api.Data;

/// <summary>
/// Reports unhealthy when the SQLite file named by the <c>JobSearch</c> connection string does not exist.
/// </summary>
internal sealed class DatabaseFileHealthCheck(IConfiguration configuration) : IHealthCheck
{
    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        var path = new SqliteConnectionStringBuilder(configuration.GetConnectionString("JobSearch")).DataSource;

        if (File.Exists(path))
            return Task.FromResult(HealthCheckResult.Healthy());

        return Task.FromResult(HealthCheckResult.Unhealthy($"Database file not found: '{path}'."));
    }
}
