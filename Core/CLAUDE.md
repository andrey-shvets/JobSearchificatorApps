# Core

In-memory test host for the solution's ASP.NET Core services. `ServicesTestFramework.WebAppTools` wraps `WebApplicationFactory` with a fluent builder that swaps services, configuration, logging and authentication. API test projects (e.g. `JobReviewer.Api.Tests`) reference it by project reference. User-facing docs: `README.md`.

`tests/CodeRules.Tests` is separate from the test host: it checks the code rules of the whole solution.

## Layout
- `src/ServicesTestFramework.WebAppTools` — the library. Entry point: `Extensions/WebApplicationBuilder.cs`.
- `tests/ServicesTestFramework.ExampleApi` — minimal API that exists only as the system under test for the library's tests. Do not reference it from other apps.
- `tests/ServicesTestFramework.WebAppTools.Tests` — TUnit tests. `Controllers/` holds RestEase interfaces for ExampleApi endpoints.
- `tests/CodeRules.Tests` — architecture tests (ArchUnitNET). They read the built files of the projects listed in its `.csproj`; add each new project there.

## Build configuration
- No `Directory.Build.props` / `Directory.Packages.props` in this folder: both live in the solution root and apply to every project (net11.0, Nullable, ImplicitUsings, analyzers with `EnforceCodeStyleInBuild`, `GenerateDocumentationFile`, central package management with floating versions).
- Package references carry no `Version`; add new packages to the root `Directory.Packages.props`. Runtime-bound packages (ASP.NET Core, Microsoft.Extensions.*) stay on `11.*`.
- Builds must stay at 0 warnings.

## Commands (from the solution root)
- Build: `dotnet build Core/tests/ServicesTestFramework.WebAppTools.Tests`
- Test: `dotnet test --project Core/tests/ServicesTestFramework.WebAppTools.Tests` (MTP opt-in in root `global.json`)
- One class: append `--treenode-filter "/*/*/<ClassName>/*"`
- Coverage: append `--coverage --coverage-output-format cobertura --coverage-settings coverage.settings.xml`
- Whole solution: `dotnet build JobSearchificatorApps.slnx`; `./check.ps1` builds everything and runs all tests.

## Conventions
- Tests: TUnit + AwesomeAssertions + NSubstitute. `BaseTest` enables `ExceptionInterceptor` and prints `ApiException` content after each test.
- A consuming test project must reference `Microsoft.AspNetCore.Mvc.Testing` directly (see README, Known issues).
