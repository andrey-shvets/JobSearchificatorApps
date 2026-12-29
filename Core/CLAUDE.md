# Core

In-memory test host for the solution's ASP.NET Core services. `ServicesTestFramework.WebAppTools` wraps `WebApplicationFactory` with a fluent builder that swaps services, configuration, logging and authentication. API test projects (e.g. `JobReviewer.Api.Tests`) reference it by project reference. User-facing docs: `README.md`.

`src/CodeRules.Analyzers` and `tests/CodeRules.Tests` are separate from the test host: they check the code rules of the whole solution.

`src/JobSearch.Data` and `src/JobSearch.Logging` are also separate: the database access and the logging that all apps share.

## Layout
- `src/JobSearch.Data` — connection, migrations, repositories and their types. It never depends on an app.
- `src/JobSearch.Data/Schema` — migration scripts, `0001_<name>.sql` and up. A script that was used on a real database is never edited; a change is a new script. A new table is also added to `SqliteSchema.Tables`.
- `src/JobSearch.Logging` — Serilog setup behind `ILogger`, for the console and the log files, and the trace files. Apps log only through `ILogger`, and create traces only with .NET's `ActivitySource`.
- `tests/ServicesTestFramework.ExampleApi` — minimal API that exists only as the system under test for the library's tests. Do not reference it from other apps.
- `src/CodeRules.Analyzers` — our analyzers, rules `JSA0001` and up. `Directory.Build.props` applies them to every C# project.
- `tests/CodeRules.Tests` — tests of the analyzers, and architecture tests (ArchUnitNET). The architecture tests read the built files of the projects listed in its `.csproj`; add each new project there.

## Build configuration
- Exception to the root build files: `CodeRules.Analyzers` targets `netstandard2.0`, and its compiler package has a fixed version.
- Runtime-bound packages (ASP.NET Core, Microsoft.Extensions.*) stay on `11.*`.

## Commands (from the solution root)
- Test, one class, coverage: see `README.md`.
- Whole solution: `dotnet build JobSearchificatorApps.slnx`; `./scripts/check.ps1` builds everything and runs all tests.

## Conventions
- Tests: TUnit with its own assertions (`await Assert.That(...)`) + NSubstitute. Older tests still use AwesomeAssertions; do not use it in new tests. `BaseTest` enables `ExceptionInterceptor` and prints `ApiException` content after each test.
- A consuming test project must reference `Microsoft.AspNetCore.Mvc.Testing` directly (see README, Known issues).
