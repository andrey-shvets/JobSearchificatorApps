using JobSearch.Data;

namespace JobReviewer.Api.Data;

/// <summary>
/// Migration of the database at startup.
/// </summary>
internal static partial class DatabaseInitialization
{
    /// <summary>
    /// Migrates the database when its file exists; otherwise logs a warning and skips. A database with a newer schema version than the app supports is opened read-only.
    /// </summary>
    public static async Task InitializeDatabaseAsync(this WebApplication app)
    {
        var connectionFactory = app.Services.GetRequiredService<SqliteConnectionFactory>();

        if (!connectionFactory.DatabaseFileExists())
        {
            LogDatabaseFileMissing(app.Logger, connectionFactory.DatabasePath);
            return;
        }

        var databaseMigrator = app.Services.GetRequiredService<DatabaseMigrator>();
        var schemaVersions = await databaseMigrator.MigrateAsync(app.Lifetime.ApplicationStopping);

        if (schemaVersions.IsDatabaseNewer)
        {
            connectionFactory.UseReadOnly();
            LogSchemaVersionNotSupported(app.Logger, schemaVersions.Database, schemaVersions.Supported);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Database file '{DatabasePath}' not found; tables not created. Restart the API after the file exists.")]
    private static partial void LogDatabaseFileMissing(ILogger logger, string databasePath);

    [LoggerMessage(Level = LogLevel.Error, Message = "The database has schema version {DatabaseVersion}, but this app supports only versions up to {SupportedVersion}. The database is opened read-only. Update the app.")]
    private static partial void LogSchemaVersionNotSupported(ILogger logger, int databaseVersion, int supportedVersion);
}
