# JobReviewer.Api

ASP.NET Core API over the SQLite job database: lists jobs, shows one job, and saves reviews and title types. Requires the .NET 11 SDK.

All commands run from the solution root (`JobSearchificatorApps`).

## Build

```
dotnet build JobReviewer/src/JobReviewer.Api
```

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

### Run with sample data

Starts the API on the same port with 60 sample jobs in a new database, until stopped with Ctrl+C:

```
dotnet run --project JobReviewer/tests/JobReviewer.Api.Tests -- --treenode-filter "/*/*/SeededApi/*"
```

Stop it before running the API tests: they clear the folder that holds its database.

### Configuration

| Key | Purpose | Default |
|---|---|---|
| `ConnectionStrings:Default` | SQLite database | `Data Source=JobSearch.db` |
| `TitleTypes` | Title types a job can be set to | `Software Developer`, `SDET`, `QA`, `Other` |
| `Review:SkipReasons` | Reasons allowed when a job is skipped | none, so no job can be skipped |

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
