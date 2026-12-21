# Core: in-memory test host for ASP.NET Core services

`ServicesTestFramework.WebAppTools` starts an ASP.NET Core service in memory (`WebApplicationFactory`) for integration tests, and lets a test replace services, configuration, the EF Core `DbContext`, logging and authentication before the service starts.

Used by the solution's API test projects (e.g. `JobReviewer.Api.Tests`).

## Projects

| Project | Purpose |
|---|---|
| `src/ServicesTestFramework.WebAppTools` | The library. |
| `tests/ServicesTestFramework.ExampleApi` | Minimal API used only as the system under test for the library's own tests. |
| `tests/ServicesTestFramework.WebAppTools.Tests` | TUnit tests of the library. |

Target framework, analyzers and package versions come from `Directory.Build.props` and `Directory.Packages.props` in the solution root.

## Usage

`TEntryPoint` is any public type in the service's assembly. For minimal hosting, expose the generated `Program` class by adding `public partial class Program;` to `Program.cs`.

```csharp
var factory = new WebApplicationBuilder<Program>()
    .Swap<IJobRepository>(jobRepositoryMock)
    .Swap<IClock, FixedClock>()
    .AddConfiguration("appsettings.test.json", optional: true)
    .AddConfiguration("ConnectionStrings:Jobs", "DataSource=:memory:")
    .AddMockAuthentication()
    .Build();

var client = factory.CreateClient();
```

`Build()` returns a `WebApplicationFactory<TEntryPoint>`; `CreateClient()` builds it and returns an `HttpClient`.

### Swap

Removes every registration of `TService` and registers the replacement with the original lifetime. Throws if `TService` is not registered.

- `Swap<TService>(TService implementationInstance)`
- `Swap<TService, TImplementation>()`
- `Swap<TService>(Func<IServiceProvider, TService> implementationFactory)`

### SwapDbContext

`SwapDbContext<TContext>(Action<DbContextOptionsBuilder> dbContextConfiguration)`

Replaces the registered `TContext` configuration. To run against an in-memory SQLite database, the test owns an open connection, because the database lives only while its connection is open:

```csharp
await using var connection = new SqliteConnection("DataSource=:memory:");
await connection.OpenAsync();

await using var factory = new WebApplicationBuilder<Program>()
    .SwapDbContext<JobsContext>(options => options.UseSqlite(connection))
    .Build();

await using (var scope = factory.Services.CreateAsyncScope())
    await scope.ServiceProvider.GetRequiredService<JobsContext>().Database.EnsureCreatedAsync();
```

### ConfigureServices

`ConfigureServices(Action<IServiceCollection> servicesConfiguration)` applies arbitrary changes after the service's own registrations.

### AddConfiguration

Applied after the service's `appsettings.json` and environment variables; later calls win.

- `AddConfiguration(string path, bool optional = false, bool reloadOnChange = false)`: JSON file, path relative to the test output directory.
- `AddConfiguration(string key, string? value)`
- `AddConfiguration(Dictionary<string, string> configCollection)`
- `AddConfiguration(Action<IConfigurationBuilder> configureAppConfiguration)`

### ConfigureLogging, AddFakeLogging

- `ConfigureLogging(Action<ILoggingBuilder> loggingConfiguration)`
- `AddFakeLogging()`
- `AddFakeLogging(Action<FakeLogCollectorOptions> configureCollector)`

`AddFakeLogging` captures the service's log records in memory (`Microsoft.Extensions.Diagnostics.Testing`):

```csharp
var factory = new WebApplicationBuilder<Program>()
    .AddFakeLogging(options => options.OutputSink = Console.WriteLine)
    .Build();

// ... call the service ...

var logs = factory.Services.GetFakeLogCollector();
logs.GetSnapshot().Should().Contain(r => r.Level == LogLevel.Error);
```

### AddMockAuthentication, FakeToken

`AddMockAuthentication()` replaces the service's authentication with a mock `Bearer` scheme. Claims are passed per request with `FakeToken`:

```csharp
var token = FakeToken.WithClaim("customClaim").AndClaim("additionalClaim", "42").AndJwtId();
var response = await client.GetSomething(request, token);
```

The mock uses the `Bearer` scheme, so it does not apply to endpoints that require another scheme, e.g. `[Authorize(CookieAuthenticationDefaults.AuthenticationScheme)]`.

### Typed clients and exceptions

- `HttpClient.ClientFor<TController>()` creates a RestEase client for an interface that describes the service's endpoints (see `tests/ServicesTestFramework.WebAppTools.Tests/Controllers`).
- `ExceptionInterceptor.InitializeExceptionCapture()` records the last first-chance exception per thread; `ExceptionInterceptor.LastCapturedException` exposes it, e.g. to print `ApiException.Content` after a failed test (see `BaseTest.cs`).

## Tests

Tests use TUnit on Microsoft.Testing.Platform. No external dependencies (no Docker, no database server).

Commands run from the solution root. `dotnet test` does not work yet: on the .NET 10+ SDK it requires opting in to Microsoft.Testing.Platform in `global.json`.

Run all tests:
```
dotnet run --project Core/tests/ServicesTestFramework.WebAppTools.Tests
```

Run the tests of one class:
```
dotnet run --project Core/tests/ServicesTestFramework.WebAppTools.Tests -- --treenode-filter "/*/*/ConfigureServicesExtensionsTests/*"
```

Run with code coverage (`Microsoft.Testing.Extensions.CodeCoverage`, included with TUnit; settings in the solution root):
```
dotnet run --project Core/tests/ServicesTestFramework.WebAppTools.Tests -- --coverage --coverage-output-format cobertura --coverage-settings coverage.settings.xml
```

## Known issues

A test project must reference `Microsoft.AspNetCore.Mvc.Testing` directly, even though `ServicesTestFramework.WebAppTools` references it. Without the direct reference, the `.deps.json` of the service under test is not copied to the test output and `WebApplicationFactory` fails to start the service.
