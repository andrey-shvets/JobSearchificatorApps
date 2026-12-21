# Change history

One entry per iteration, newest first. Kickoff prompts: current one in `../kickoff-prompt.md`, earlier ones in `../prompts/kickoff-prompt-iterationN.md`. Each entry records the goal, the decisions taken, what changed, and what was left open. Details of the code are in git history; this file keeps the reasons and decisions.

## Iteration 2 (2026-12-21): Core test framework cleanup

**Goal:** clean up `Core/` (copied from another solution): remove references to absent projects, share build configuration with the rest of the solution, clean up the README, add `Core/CLAUDE.md`. `Core` will host the in-memory integration tests of the solution's ASP.NET Core APIs.

**Decisions**
- All projects target `net11.0`; runtime-bound packages (ASP.NET Core, EF Core, Microsoft.Extensions.*) float on `11.*`.
- One `Directory.Build.props` and one `Directory.Packages.props` in the solution root, shared by all projects (Nullable, ImplicitUsings, analyzers, `EnforceCodeStyleInBuild`, central package management). Per-project csproj files carry no shared settings and no package versions.
- Coverage: Microsoft.Testing.Platform code coverage (`Microsoft.Testing.Extensions.CodeCoverage`, shipped with TUnit) with `coverage.settings.xml` in the solution root. `coverlet.collector` removed (VSTest-only).
- `SwapDbContextWithInMemoryDatabase` and the EF InMemory provider removed; database tests use in-memory SQLite via `SwapDbContext`.
- Kept: JWT mock authentication (`AddMockAuthentication`, `FakeToken`), the `ServicesTestFramework.*` names.
- `WebAppTools` is not packable; it is used by project reference only.

**Changes**
- Removed MySQL/Docker/Evolve leftovers: packages, ExampleApi `TestDao`, `DatabaseEndpoints`, `DatabaseOptions`, config section.
- Fixed nullable and analyzer warnings; build is at 0 warnings. CA1848 suppressed in the Core test project only.
- `.gitignore`: `coverage.settings.xml` excluded from the `coverage*.xml` ignore rule.
- Rewrote `Core/README.md`; added `Core/CLAUDE.md`.

**Verified:** Core tests 25/25 pass on net11.0; coverage reports only `ServicesTestFramework.WebAppTools` (80.1% line); `JobReviewer.Api.Tests` builds with 0 warnings.

**Open**
- `dotnet test` fails: no `global.json` opting in to Microsoft.Testing.Platform; tests run with `dotnet run --project`.
- Full `.slnx` build fails with NU1012 in `JobReviewer.UI.esproj`.
- `Directory.Build.Props` → `Directory.Build.props` rename not recorded in git (`git mv -f` needed).

**Next iteration (3):** JobReviewer API: agree on project structure, health check endpoint with integration test, then the other endpoints test-first. Later: mutation testing (Stryker.NET), coverage review.
