# Core

In-memory test host for the solution's ASP.NET Core services. `ServicesTestFramework.WebAppTools` wraps `WebApplicationFactory` with a fluent builder that swaps services, configuration, logging and authentication. API test projects (e.g. `JobReviewer.Api.Tests`) reference it by project reference. User-facing docs: `README.md`.

`src/CodeRules.Analyzers` and `tests/CodeRules.Tests` are separate from the test host: they check the code rules of the whole solution.

## Layout
- `tests/ServicesTestFramework.ExampleApi` — minimal API that exists only as the system under test for the library's tests. Do not reference it from other apps.
- `src/CodeRules.Analyzers` — our analyzers, rules `JSA0001` and up. `Directory.Build.props` applies them to every C# project.
- `tests/CodeRules.Tests` — tests of the analyzers, and architecture tests (ArchUnitNET). The architecture tests read the built files of the projects listed in its `.csproj`; add each new project there.

## Build configuration
- Exception to the root build files: `CodeRules.Analyzers` targets `netstandard2.0`, and its compiler package has a fixed version.
- Runtime-bound packages (ASP.NET Core, Microsoft.Extensions.*) stay on `11.*`.

## Commands (from the solution root)
- Test, one class, coverage: see `README.md`.
- Whole solution: `dotnet build JobSearchificatorApps.slnx`; `./check.ps1` builds everything and runs all tests.

## Conventions
- Tests: TUnit + AwesomeAssertions + NSubstitute. `BaseTest` enables `ExceptionInterceptor` and prints `ApiException` content after each test.
- A consuming test project must reference `Microsoft.AspNetCore.Mvc.Testing` directly (see README, Known issues).
