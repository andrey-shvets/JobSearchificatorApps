namespace JobSearch.Data;

/// <summary>
/// Schema version of the database, and the newest one the app supports.
/// </summary>
/// <param name="Database">Version stored in the database file.</param>
/// <param name="Supported">Version of the newest migration script in the app.</param>
public sealed record SchemaVersions(int Database, int Supported)
{
    public bool IsDatabaseNewer => Database > Supported;
}
