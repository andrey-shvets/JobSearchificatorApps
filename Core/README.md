# Core: in-memory test host for ASP.NET Core services

`ServicesTestFramework.WebAppTools` starts an ASP.NET Core service in memory (`WebApplicationFactory`) for integration tests, and lets a test replace services, configuration, logging and authentication before the service starts.

Used by the solution's API test projects (e.g. `JobReviewer.Api.Tests`).

## Projects

| Project | Purpose |
|---|---|
| `src/ServicesTestFramework.WebAppTools` | The library. |
| `tests/ServicesTestFramework.ExampleApi` | Minimal API used only as the system under test for the library's own tests. |
| `tests/ServicesTestFramework.WebAppTools.Tests` | TUnit tests of the library. |
| `src/JobSearch.Data` | Database access for all apps: connection, migrations, repositories and their types. |
| `tests/JobSearch.Data.Tests` | Tests of adding jobs, of finding jobs that are already saved, of finding the jobs that wait for an evaluation, of saving evaluations, and of creating and migrating the database. The other queries are tested through `JobReviewer.Api.Tests`. |
| `src/JobSearch.Logging` | Logging and traces for all apps: console, daily log files and trace files. |
| `tests/JobSearch.Logging.Tests` | Tests of the log and trace files, and of the start message. |
| `src/CodeRules.Analyzers` | Our analyzers, applied to every C# project of the solution. |
| `tests/CodeRules.Tests` | Tests of the analyzers, and architecture tests for the whole solution. |

Target framework, analyzers and package versions come from `Directory.Build.props` and `Directory.Packages.props` in the solution root.

## Usage

`TEntryPoint` is any public type in the service's assembly. For minimal hosting, expose the generated `Program` class by adding `public partial class Program;` to `Program.cs`.

```csharp
var factory = WebApplicationBuilder<Program>.Create()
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
var factory = WebApplicationBuilder<Program>.Create()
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

Commands run from the solution root. `global.json` there opts `dotnet test` in to Microsoft.Testing.Platform; `dotnet run --project <test project>` also works.

Run all tests:
```
dotnet test --project Core/tests/ServicesTestFramework.WebAppTools.Tests
```

Run the tests of one class:
```
dotnet test --project Core/tests/ServicesTestFramework.WebAppTools.Tests --treenode-filter "/*/*/ConfigureServicesExtensionsTests/*"
```

Run with code coverage (`Microsoft.Testing.Extensions.CodeCoverage`, included with TUnit; settings in the solution root):
```
dotnet test --project Core/tests/ServicesTestFramework.WebAppTools.Tests --coverage --coverage-output-format cobertura --coverage-settings coverage.settings.xml
```

## Known issues

A test project must reference `Microsoft.AspNetCore.Mvc.Testing` directly, even though `ServicesTestFramework.WebAppTools` references it. Without the direct reference, the `.deps.json` of the service under test is not copied to the test output and `WebApplicationFactory` fails to start the service.
