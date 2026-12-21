# Core

In-memory test host for the solution's ASP.NET Core services. `ServicesTestFramework.WebAppTools` wraps `WebApplicationFactory` with a fluent builder that swaps services, configuration, the EF Core `DbContext`, logging and authentication. API test projects (e.g. `JobReviewer.Api.Tests`) reference it by project reference. User-facing docs: `README.md`.

## Layout
- `src/ServicesTestFramework.WebAppTools` — the library. Entry point: `Extensions/WebApplicationBuilder.cs`.
- `tests/ServicesTestFramework.ExampleApi` — minimal API that exists only as the system under test for the library's tests. Do not reference it from other apps.
- `tests/ServicesTestFramework.WebAppTools.Tests` — TUnit tests. `Controllers/` holds RestEase interfaces for ExampleApi endpoints.

## Build configuration
- No `Directory.Build.props` / `Directory.Packages.props` in this folder: both live in the solution root and apply to every project (net11.0, Nullable, ImplicitUsings, analyzers with `EnforceCodeStyleInBuild`, `GenerateDocumentationFile`, central package management with floating versions).
- Package references carry no `Version`; add new packages to the root `Directory.Packages.props`. Runtime-bound packages (ASP.NET Core, EF Core, Microsoft.Extensions.*) stay on `11.*`.
- `Microsoft.Bcl.Cryptography` is a transitive pin for a vulnerability; restore shows NU1903 without it.
- Builds must stay at 0 warnings.

## Commands (from the solution root)
- Build: `dotnet build Core/tests/ServicesTestFramework.WebAppTools.Tests`
- Test: `dotnet run --project Core/tests/ServicesTestFramework.WebAppTools.Tests`
- One class: append `-- --treenode-filter "/*/*/<ClassName>/*"`
- Coverage: append `-- --coverage --coverage-output-format cobertura --coverage-settings coverage.settings.xml`
- `dotnet test` fails (no MTP opt-in in `global.json`). `dotnet build` of the whole `.slnx` fails on `JobReviewer.UI.esproj` (NU1012); build individual projects.

## Conventions
- Tests: TUnit + AwesomeAssertions + NSubstitute. `BaseTest` enables `ExceptionInterceptor` and prints `ApiException` content after each test.
- Database tests use SQLite in-memory through `SwapDbContext` with a test-owned open `SqliteConnection`. The EF InMemory provider was removed on purpose; do not reintroduce it.
- A consuming test project must reference `Microsoft.AspNetCore.Mvc.Testing` directly (see README, Known issues).
