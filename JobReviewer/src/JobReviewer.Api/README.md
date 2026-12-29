# JobReviewer.Api

ASP.NET Core API over the SQLite job database: lists jobs, shows one job, and saves reviews and title types. The data access code is in the shared project `Core/src/JobSearch.Data`. Requires the .NET 11 SDK.

All commands run from the solution root (`JobSearchificatorApps`).

## Build

```
dotnet build JobReviewer/src/JobReviewer.Api
```

Each build also writes `openapi.json` in the project folder: the API contract that the UI's API code is generated from (see the [UI README](../JobReviewer.UI/README.md#api-code)). Commit it together with the change in the API. For this the build starts the API without opening the database.

The build also sets the version of the app, which `GET /api/version` returns and the UI shows. [Nerdbank.GitVersioning](https://github.com/dotnet/Nerdbank.GitVersioning) takes the major and minor numbers from `version.json` in the solution root and counts the commits for the patch number. To raise the minor version, change `version` in that file; the patch number then starts again. Uncommitted changes do not change the patch number.

Every endpoint needs a name, for example `.WithName("getJobs")`: it becomes the name of the generated UI function.

## Run

```
dotnet run --project JobReviewer/src/JobReviewer.Api
```

The API listens on `http://localhost:5224`. `GET /health` returns 200 when the database is ready, 503 otherwise.

### Database

The API does not create the database file. Without it the API starts, but database requests return 503. An empty file is enough: at startup the API migrates the database with the numbered scripts in `Core/src/JobSearch.Data/Schema` and stores the version in the file. Restart the API after adding the file.

- A table that is deleted after the migration is not created again; `/health` reports it as missing.
- A file that has tables but no version is not supported: the API stops with an error. Create the file again.
- When the database has a newer schema version than the API supports, the API opens it read-only: jobs are shown, saving returns 503, and `/health` returns 503. Update the API.

The default is `JobSearch.db` in the API project folder. To use another file, set the connection string (PowerShell):

```
$env:ConnectionStrings__Default = "Data Source=C:\path\to\JobSearch.db"
```

### Run with the test database

`JobSearch.test.db` holds 55 fixed jobs that cover the cases the UI displays. The UI tests use it too, so run the API on a copy (PowerShell):

```
Copy-Item JobReviewer/tests/JobReviewer.UI.Tests/TestData/JobSearch.test.db $env:TEMP
$env:ConnectionStrings__Default = "Data Source=$env:TEMP\JobSearch.test.db"
dotnet run --project JobReviewer/src/JobReviewer.Api
```

The connection string stays set until the terminal is closed.

### Configuration

| Key | Purpose | Default |
|---|---|---|
| `ConnectionStrings:Default` | SQLite database | `Data Source=JobSearch.db` |
| `LogFiles:Folder` | Folder of the log files `JobReviewer.Api-logs-{date}.json` and the trace files `JobReviewer.Api-traces-{date}.json`; the newest 14 of each are kept. A relative path starts at the folder of the program. Empty: no files | `logs` |
| `Serilog:MinimumLevel` | Lowest level that is logged, as a default and for single sources (`Override`) | See `appsettings.json` |
| `TitleTypes` | Title types a job can be set to, in the order used by the menu, the filter and the sorting | See `appsettings.json` |
| `Review:SkipReasons` | Reasons allowed when a job is skipped, in display order | See `appsettings.json` |

## Test

```
dotnet test --project JobReviewer/tests/JobReviewer.Api.Tests
```

The tests run the API in memory, each on its own SQLite file. To run one class:

```
dotnet test --project JobReviewer/tests/JobReviewer.Api.Tests --treenode-filter "/*/*/JobsTests/*"
```

## Coverage

```
dotnet test --project JobReviewer/tests/JobReviewer.Api.Tests --coverage --coverage-output-format cobertura --coverage-settings coverage.settings.xml
```

This writes `TestResults/<id>.cobertura.xml`. For an HTML report, install ReportGenerator once:

```
dotnet tool install -g dotnet-reportgenerator-globaltool
```

Then run it with the file name from the test output:

```
reportgenerator -reports:TestResults/<id>.cobertura.xml -targetdir:TestResults/coverage "-assemblyfilters:+JobReviewer.Api;+JobSearch.Data"
```

Open `TestResults/coverage/index.html`.

## Mutation tests

[Stryker.NET](https://stryker-mutator.io/docs/stryker-net/introduction/) makes small modifications (mutants) in the API and runs the tests against each one. A mutant is killed when a test fails, and survives when all tests pass. A survived mutant shows a missing test or code that is not needed.

The mutation tests are not part of `scripts/check.ps1`. Run them when needed, for example after adding a feature and its tests.

### Run

1. Make sure that all tests pass.
2. Stop an API that runs in the Release configuration, and do not run `check.ps1` at the same time: they use the same build output. An API started with `dotnet run` as described above can stay open.
3. Start the script (PowerShell 7.4 or newer). It takes the project to test: `Api`, `Collector`, `Data`, `Evaluator` or `Logging`:

   ```
   ./scripts/mutation-tests.ps1 Api
   ```

It installs the Stryker version from `dotnet-tools.json`, tests the whole API in about 3 minutes, and lists the mutants that survived. `Data` is the shared project `JobSearch.Data`: the script runs its own tests and those of the API, the Collector and the Evaluator in about 4 minutes; its settings and reports are in `Core/src/JobSearch.Data`. Survived mutants do not fail the run, and there is no minimum score.

To test one file only, for example after adding a test:

```
./scripts/mutation-tests.ps1 Api -File JobsQuery.cs
```

### Read the report

Stryker prints the address of the HTML report at the end. Each run has its own folder: `JobReviewer/tests/JobReviewer.Api.Tests/StrykerOutput/<date and time>/reports/mutation-report.html`. Git ignores these folders; delete old ones at any time.

Open a file in the report and select a mutant to see the modified code.

| Status | Meaning |
|---|---|
| Killed | At least one test failed |
| Timeout | The tests did not finish in time; counts as killed |
| Survived | All tests that run this code passed |
| No coverage | No test runs this code |
| Ignored | Excluded in the settings, or a duplicate of another mutant; not tested |
| Compile error | The modified code does not compile; not tested |

The mutation score is the share of killed mutants among the killed, survived and not covered ones.

### Handle a survived mutant

- **The behavior matters:** add a test that fails with the mutant, then test that file again.
- **The code is not needed:** remove it.
- **The mutant does not change the behavior,** for example `ASC` removed from `ORDER BY`: leave it in the report.
- **Mutants of this kind are never of interest:** exclude them in the settings, not with comments in the code.

SQL is checked only in part: Stryker replaces a string as a whole, so it does not try `>` instead of `>=`, and it skips `const` strings.

### Settings

The settings are in `stryker-config.json` in the test project. `concurrency` is the number of test processes; lower it if the computer becomes too slow during a run.

`ignore-methods` and `mutate` exclude the following code:

| Setting | Excluded |
|---|---|
| `Invalid`, `InvalidTitleType`, `errors.Add`, `ParseDate`, `Dictionary*.ctor`, `TypedResults.Problem`, `HealthCheckResult.Unhealthy`, `*Exception.ctor` | Texts of error messages, and names of invalid parameters |
| `LogDatabaseFileMissing`, `LogSchemaVersionNotSupported`, `AddCheck` | Startup messages, and name of the health check |
| `WithName`, `AddOpenApiContract`, `OpenApiContract.cs` | API contract: `check.ps1` fails when `openapi.json` changes |

Three of these settings exclude more than the texts. The report does not show whether a test notices that one of the following is missing:

- `WithName`: an endpoint, or its address
- `AddCheck`: the database health check
- `errors.Add`: the error for an invalid parameter
