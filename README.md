# JobSearchificator

Finds jobs on LinkedIn, evaluates how well they fit you, and lets you review them in a local web app. It is a personal tool for one user: everything runs on your computer, and the jobs are stored in one SQLite file.

## How it works

Three separate apps share the database:

| App | What it does |
|---|---|
| [Collector](JobCollector/src/JobCollector/README.md) | Opens a LinkedIn search in a browser, without login, and saves the jobs that are not saved yet |
| [Evaluator](JobEvaluator/src/JobEvaluator.Console/README.md) | Gives each saved job a score, a verdict (strong, stretch, weak or skip) and reasons, based on your own files, such as your CV |
| Reviewer: [API](JobReviewer/src/JobReviewer.Api/README.md) and [UI](JobReviewer/src/JobReviewer.UI/README.md) | Shows the jobs with filters and sorting. You shortlist a job, mark it as applied, or skip it with a reason |

You start the Collector and the Evaluator when you need them. They are console apps.

## Status

The project is in development.

**Works today**
- The Collector runs one search from its settings and reads a few jobs of the first result page.
- The Evaluator processes all waiting jobs, but **its evaluations are fake**: a random score and fixed texts.
- The Reviewer shows, filters and sorts jobs, and saves your reviews.

**Planned**
- Collector: filters for title, company and location, several searches, and all result pages.
- Evaluator: real evaluations by an LLM, either Anthropic's API or a local model.

## Requirements

- Windows. The commands below use its `TEMP` folder, and other systems are not tested
- .NET 11 SDK
- Node.js `^22.22.3`, `^24.15.0` or `>=26.0.0`, for the UI
- PowerShell 7.4 or newer, for the commands below and the scripts
- Microsoft Edge, for the Collector. Another browser can be set

## Try it with sample data

The repository has a test database with 55 sample jobs. Run all commands in the root folder of the repository.

1. In a first terminal, copy the test database and start the API:

   ```powershell
   Copy-Item JobReviewer/tests/JobReviewer.UI.Tests/TestData/JobSearch.test.db $env:TEMP
   $env:ConnectionStrings__Default = "Data Source=$env:TEMP\JobSearch.test.db"
   dotnet run --project JobReviewer/src/JobReviewer.Api
   ```

2. In a second terminal, install the UI packages (needed once) and start the UI:

   ```powershell
   npm ci --prefix JobReviewer/src/JobReviewer.UI
   npm start --prefix JobReviewer/src/JobReviewer.UI
   ```

3. Open `http://127.0.0.1:63181`.

To collect and evaluate real jobs, follow the README of the [Collector](JobCollector/src/JobCollector/README.md#run) and then of the [Evaluator](JobEvaluator/src/JobEvaluator.Console/README.md#run). Use the same database file for all apps.

## Repository

| Folder | Content |
|---|---|
| `JobCollector` | Collector |
| `JobEvaluator` | Evaluator: a library, and the console app that runs it |
| `JobReviewer` | Reviewer: ASP.NET Core API and Angular UI |
| [`Core`](Core/README.md) | Shared code: database access, logging, code analyzers and a test framework |
| `scripts` | Scripts for the full check and the mutation tests |

In each of the first four folders, `src` holds the code and `tests` the tests.

## Build and test

The UI packages and Playwright's Chromium are needed once. Install Chromium after a build:

```powershell
npm ci --prefix JobReviewer/src/JobReviewer.UI
dotnet build JobSearchificatorApps.slnx
./JobCollector/src/JobCollector/bin/Debug/net11.0/playwright.ps1 install chromium
```

Then build everything and run all tests with one command:

```powershell
./scripts/check.ps1
```

## License

[MIT](LICENSE).
