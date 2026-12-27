# JobReviewer.Api

ASP.NET Core API over the SQLite job database: lists jobs, shows one job, and saves reviews and title types. Requires the .NET 11 SDK.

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

The API does not create the database file. Without it the API starts, but database requests return 503. Missing tables are created at startup, so an empty file is enough; restart the API after adding the file.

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
| `TitleTypes` | Title types a job can be set to, in the order used by the menu, the filter and the sorting | `Software Developer`, `SDET`, `QA`, `Other` |
| `Review:SkipReasons` | Reasons allowed when a job is skipped, in display order | `Missing skills`, `Wrong role`, `Spoken language`, `Location`, `Low salary`, `Company`, `Closed`, `Duplicate`, `Other` |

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
reportgenerator -reports:TestResults/<id>.cobertura.xml -targetdir:TestResults/coverage -assemblyfilters:+JobReviewer.Api
```

Open `TestResults/coverage/index.html`.
