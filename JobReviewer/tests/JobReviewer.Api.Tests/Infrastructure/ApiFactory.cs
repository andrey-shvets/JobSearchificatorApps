using Microsoft.AspNetCore.Mvc.Testing;
using ServicesTestFramework.WebAppTools.Extensions;

namespace JobReviewer.Api.Tests.Infrastructure;

/// <summary>
/// The API running in memory on a SQLite database file. By default a new database with all tables is created at a new path in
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

    private List<JobRow> Jobs { get; } = [];

    private List<EvaluationRow> Evaluations { get; } = [];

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

    /// <summary>
    /// Inserts <paramref name="jobs"/> into the new database.
    /// </summary>
    public ApiFactory WithJobs(params JobRow[] jobs)
    {
        Jobs.AddRange(jobs);

        return this;
    }

    /// <summary>
    /// Inserts <paramref name="evaluations"/> into the new database.
    /// </summary>
    public ApiFactory WithEvaluations(params EvaluationRow[] evaluations)
    {
        Evaluations.AddRange(evaluations);

        return this;
    }

    /// <summary>
    /// Replaces the API's clock, e.g. with a <c>FakeTimeProvider</c> for a fixed current time.
    /// </summary>
    public ApiFactory WithTimeProvider(TimeProvider timeProvider)
    {
        Builder.Swap(timeProvider);

        return this;
    }

    public TClient ClientFor<TClient>()
        where TClient : class => Factory.CreateClient().ClientFor<TClient>(ApiJson.Options);

    /// <summary>
    /// Starts the API on <c>http://localhost:port</c> instead of in memory, so other processes can call it. Call it before <see cref="ClientFor{TClient}"/>.
    /// </summary>
    public void StartServer(int port)
    {
        // UseKestrel(int) ignores the port here: the API listens on 5000 instead.
        Factory.UseKestrel(options => options.ListenLocalhost(port));
        Factory.StartServer();
    }

    public ValueTask DisposeAsync() => Factory.DisposeAsync();

    private WebApplicationFactory<Program> Build()
    {
        if (CreatesDatabase)
            CreateDatabase();

        return Builder
            .AddConfiguration("ConnectionStrings:Default", TestDatabase.ConnectionString(DatabasePath))
            .Build();
    }

    // The review table is created by the API at startup.
    private void CreateDatabase()
    {
        TestDatabase.Create(DatabasePath);

        var seeder = new JobsSeeder(DatabasePath);
        seeder.CreateJobsTable();
        seeder.InsertJobs(Jobs);
        seeder.CreateEvaluationTable();
        seeder.InsertEvaluations(Evaluations);
    }
}
