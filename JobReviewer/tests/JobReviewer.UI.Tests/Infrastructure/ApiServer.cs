using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc.Testing;
using ServicesTestFramework.WebAppTools.Extensions;

namespace JobReviewer.UI.Tests.Infrastructure;

/// <summary>
/// The API listening on a free port, with its own copy of the test database <c>TestData/JobSearch.test.db</c>.
/// </summary>
public sealed class ApiServer : IAsyncDisposable
{
    private ApiServer(WebApplicationFactory<Program> factory, string databasePath)
    {
        Factory = factory;
        DatabasePath = databasePath;
    }

    public string Url => Factory.ClientOptions.BaseAddress.ToString();

    private static JsonSerializerOptions JsonOptions { get; } = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false) },
    };

    private WebApplicationFactory<Program> Factory { get; }

    private string DatabasePath { get; }

    private Lock ClientCreationLock { get; } = new();

    public static ApiServer Start()
    {
        var testDatabasePath = Path.Combine(AppContext.BaseDirectory, "TestData", "JobSearch.test.db");
        var databasePath = Path.Combine(AppContext.BaseDirectory, "TestData", $"{Guid.NewGuid():N}.db");
        File.Copy(testDatabasePath, databasePath);

        // Without pooling the file is closed when the API stops, so it can be deleted.
        var connectionString = $"Data Source={databasePath};Pooling=False";

        var factory = WebApplicationBuilder<Program>.Create()
            .AddConfiguration("ConnectionStrings:Default", connectionString)
            .AddConfiguration("LogFiles:Folder", string.Empty)
            .Build();

        const int AnyFreePort = 0;
        factory.UseKestrel(options => options.Listen(IPAddress.Loopback, AnyFreePort));
        factory.StartServer();

        return new ApiServer(factory, databasePath);
    }

    public TClient ClientFor<TClient>()
        where TClient : class
    {
        HttpClient httpClient;

        // Tests run in parallel, and the factory keeps its clients in a list that is not thread-safe.
        lock (ClientCreationLock)
            httpClient = Factory.CreateClient();

        return httpClient.ClientFor<TClient>(JsonOptions);
    }

    public async ValueTask DisposeAsync()
    {
        await Factory.DisposeAsync();
        File.Delete(DatabasePath);
    }
}
