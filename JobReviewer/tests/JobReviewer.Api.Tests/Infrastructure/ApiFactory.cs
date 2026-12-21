using Microsoft.AspNetCore.Mvc.Testing;
using ServicesTestFramework.WebAppTools.Extensions;

namespace JobReviewer.Api.Tests.Infrastructure;

/// <summary>
/// The API running in memory on a SQLite database file. By default a new database is created at a new path in
/// <see cref="TestDatabase.Folder"/>; configure the database before the first call to <see cref="Factory"/> or <see cref="ClientFor{TClient}"/>.
/// </summary>
public sealed class ApiFactory : IAsyncDisposable
{
    private ApiFactory()
    {
    }

    public string DatabasePath { get; private set; } = TestDatabase.NewPath();

    public WebApplicationFactory<Program> Factory => field ??= Build();

    private bool CreatesDatabase { get; set; } = true;

    private WebApplicationBuilder<Program> Builder { get; } = new();

    public static ApiFactory Create() => new();

    /// <summary>
    /// Uses the database file at <paramref name="path"/> as it is; the file is not created.
    /// </summary>
    public ApiFactory WithDatabase(string path)
    {
        DatabasePath = path;
        CreatesDatabase = false;

        return this;
    }

    /// <summary>
    /// Creates a new database file at <paramref name="path"/>.
    /// </summary>
    public ApiFactory WithNewDatabase(string path)
    {
        DatabasePath = path;
        CreatesDatabase = true;

        return this;
    }

    /// <summary>
    /// Sets a configuration value over the API's own configuration.
    /// </summary>
    public ApiFactory WithConfiguration(string key, string? value)
    {
        Builder.AddConfiguration(key, value);

        return this;
    }

    public TClient ClientFor<TClient>()
        where TClient : class => Factory.CreateClient().ClientFor<TClient>();

    public ValueTask DisposeAsync() => Factory.DisposeAsync();

    private WebApplicationFactory<Program> Build()
    {
        if (CreatesDatabase)
            TestDatabase.Create(DatabasePath);

        return Builder
            .AddConfiguration("ConnectionStrings:Default", TestDatabase.ConnectionString(DatabasePath))
            .Build();
    }
}
