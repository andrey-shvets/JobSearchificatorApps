# JobEvaluator.Console

Evaluates, one after another, all saved jobs without an evaluation or with a failed one. Requires the .NET 11 SDK. The code of the evaluation is in the library `JobEvaluator`.

The evaluations are fake for now: a random score, the verdict that follows from it, and fixed texts. They are saved with backend and model `mock`.

All commands run from the solution root (`JobSearchificatorApps`).

## Run

The run needs a database that exists; the Collector creates it. An older database is migrated. It also needs a folder with at least one `.md` or `.txt` file with text, for example your CV (PowerShell):

```
$env:ConnectionStrings__Default = "Data Source=C:\path\to\JobSearch.db"
$env:EvaluationContext__Folder = "C:\path\to\context"
dotnet run --project JobEvaluator/src/JobEvaluator.Console
```

Exit code: 0 when the run finished, also when single jobs failed; 1 when it stopped. The message on the console and in the log file gives the reason. An unexpected error ends the app with another code that is not 0; the log has the details. Evaluations saved before that stay saved. The next run tries failed jobs again.

## Settings

`appsettings.json`:

| Setting | Meaning |
|---|---|
| `ConnectionStrings:Default` | SQLite database. Empty by default |
| `EvaluationContext:Folder` | Folder with the `.md` and `.txt` files for the evaluation. Its subfolders are not read; empty files and files of other types are skipped with a warning. Empty by default |
| `LogFiles:Folder` | Folder of the log files `JobEvaluator-logs-{date}.json` and the trace files `JobEvaluator-traces-{date}.json`; the newest 14 of each are kept. A relative path starts at the folder of the program. Empty: no files |
| `Serilog:MinimumLevel` | Lowest level that is logged, as a default and for single sources (`Override`) |

A trace file has one entry for each run and one for each job. `TraceId` connects them with the messages in the log file.

## Test

```
dotnet test --project JobEvaluator/tests/JobEvaluator.Tests
```
