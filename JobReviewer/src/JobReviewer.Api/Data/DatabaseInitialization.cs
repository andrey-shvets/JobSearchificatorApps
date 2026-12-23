namespace JobReviewer.Api.Data;

/// <summary>
/// Startup creation of the tables the API uses.
/// </summary>
internal static partial class DatabaseInitialization
{
    /// <summary>
    /// Creates the missing tables the API uses when the database file exists; otherwise logs a warning and skips.
    /// </summary>
    public static async Task InitializeDatabaseAsync(this WebApplication app)
    {
        var connectionFactory = app.Services.GetRequiredService<SqliteConnectionFactory>();

        if (!connectionFactory.DatabaseFileExists())
        {
            LogDatabaseFileMissing(app.Logger, connectionFactory.DatabasePath);
            return;
        }

        await using var connection = await connectionFactory.OpenAsync(app.Lifetime.ApplicationStopping);
        await SqliteSchema.CreateMissingTablesAsync(connection, app.Lifetime.ApplicationStopping);
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Database file '{DatabasePath}' not found; tables not created. Restart the API after the file exists.")]
    private static partial void LogDatabaseFileMissing(ILogger logger, string databasePath);
}
