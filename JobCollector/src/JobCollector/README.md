# JobCollector

Opens a LinkedIn search without login and saves the jobs that are not saved yet. Requires the .NET 11 SDK.

All commands run from the solution root (`JobSearchificatorApps`).

## Run

The Collector uses the installed Edge (`Browser:Channel`). The tests, and an empty `Browser:Channel`, need Playwright's Chromium. Install it once, after a build (PowerShell):

```
dotnet build JobCollector/src/JobCollector
./JobCollector/src/JobCollector/bin/Debug/net11.0/playwright.ps1 install chromium
```

The database has no default. The Collector creates the file when it does not exist; its folder must exist:

```
$env:ConnectionStrings__Default = "Data Source=C:\path\to\JobSearch.db"
dotnet run --project JobCollector/src/JobCollector
```

Exit code: 0 when the run completed, 1 when it stopped. The message on the console and in the log file gives the reason. An unexpected error ends the app with another code that is not 0; the log has the details. Jobs saved before that stay saved.

## Settings

`appsettings.json`:

| Setting | Meaning |
|---|---|
| `Search:Name` | Unique name of the search, saved with each job |
| `Search:Link` | LinkedIn search link, with its filters |
| `Collecting:BatchSize`, `Collecting:MaxBatches` | How many jobs of the search page are handled; saved jobs count too |
| `Collecting:MinPause`, `Collecting:MaxPause` | Limits of the random pause before each job page |
| `Browser:Headless` | Whether the browser runs without a window |
| `Browser:Channel` | Installed browser to use: `chrome` or `msedge`. Empty: Playwright's Chromium |
| `Browser:UserDataFolder` | Folder where the browser keeps cookies and logins between runs; not the folder of your normal browser. Empty: each run starts without any |
| `LogFiles:Folder` | Folder of the log files `JobCollector-logs-{date}.json`; the newest 14 are kept. A relative path starts at the folder of the program. Empty: no files |
| `Serilog:MinimumLevel` | Lowest level that is logged, as a default and for single sources (`Override`) |
| `TitleTypeRules` | Title types with a regular expression for the job title. The first match wins, otherwise `Other`. The title types must also be in `TitleTypes` of the Reviewer |

`selectors.json`: CSS selectors for LinkedIn's pages, and for the button that closes the login popup.

## Test

```
dotnet test --project JobCollector/tests/JobCollector.Tests
dotnet test --project JobCollector/tests/JobCollector.UI.Tests
```

The second project opens a browser. It is separate, so that the mutation tests do not run it.

`Run_RealSearch_SavesCompleteJobs` opens LinkedIn and runs only on request:

```
dotnet test --project JobCollector/tests/JobCollector.UI.Tests --treenode-filter "/*/*/RealSearchTests/*"
```
