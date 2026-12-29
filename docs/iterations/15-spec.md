# Spec: iteration 15, design cleanup, clipboard message, logging, mock Evaluator

## Goal
- The developer has a short `design.md`, stored in the repository.
- The user sees when `Copy link` could not copy.
- The Collector, the API and the Evaluator write logs, and the API and the Evaluator write traces, to files that can be searched.
- The user can run an Evaluator that saves fake evaluations, and sees them in the UI.

## Acceptance criteria

### Documents
- **AC1:** `design.md` is in `JobSearchificatorApps/docs/`, and no copy is left in the parent folder. References to it in the current documents and in the code lead to the new place. Archived prompts and earlier changelog entries stay as they are.
- **AC2:** `design.md` has about 1,200 to 1,500 words. It holds decisions with their reasons, the backlog, rejected options and unverified facts. It does not repeat column lists, behavior described by tests, or finished work. The developer approved the list of removed decisions before their removal.
- **AC3:** The "Evaluator" section no longer says that the Evaluator selects jobs by filter result. Filtering belongs only to the Collector.
- **AC4:** The backlog no longer has the item about `Copy link`. The item about logs names only what is left: the full strategy, Angular logs and metrics. New items: marking a job for re-evaluation with an optional reason, and several context folders or a selection of files.
- **AC5:** The iteration plans say that this is iteration 15, and that the class library and simple filters of the Collector are iteration 16.

### Copy link
- **AC6:** When the browser refuses to copy, "Could not copy the link." appears below the buttons, in the theme's error color and announced to screen readers. The button does not show "Copied".
- **AC7:** The message disappears when a copy succeeds and when another job opens.
- **AC8:** When another job was opened before the refusal arrived, that job shows no message.

### Logging
- **AC9:** The Collector, the API and the Evaluator write their `ILogger` messages as readable text to the console and as JSON, one entry per line, to a log file.
- **AC10:** Each app writes to its own file per day and keeps its last 14 log files. The folder is a setting; by default it is `logs` next to the started program.
- **AC11:** Each of the three apps logs that it started, with its version.
- **AC12:** The Collector and the Evaluator log that they finished: the Collector with the number of saved jobs, the Evaluator with the numbers of completed and failed evaluations.
- **AC13:** All three apps use the setup from `Core/src/JobSearch.Logging`. Log levels are set in `appsettings.json`.

### Evaluator
- **AC14:** `JobEvaluator.Console` evaluates, one after another, every job that has no evaluation or a `failed` one. Jobs with a completed evaluation do not change.
- **AC15:** The evaluator receives the job with its description, and the Evaluation Context: the names and contents of all `.md` and `.txt` files directly in the configured folder, sorted by name.
- **AC16:** The mock returns a random score from 0 to 10, a verdict that follows from it (8–10 `strong`, 5–7 `stretch`, 2–4 `weak`, 0–1 `skip`), and fixed reasons and missing requirements. The texts say that the evaluation is fake.
- **AC17:** A completed evaluation is saved with score, verdict, reasons, missing requirements, raw response, backend `mock`, model `mock`, input hash, status and time. It replaces a `failed` one.
- **AC18:** The input hash is the same for the same context files, and differs when a file name or a content differs.
- **AC19:** The existing API returns a saved evaluation, and the UI shows it in the job list and the job details, without changes to the API contract or the UI.

### Traces
- **AC20:** The API writes one trace for each request. The Evaluator writes one for each run, with a part for each job.
- **AC21:** Traces are written as JSON to their own files, with the same folder, daily files and limit of 14 as the logs. A log file holds no traces, and a trace file holds no log messages.
- **AC22:** A log message written during a traced operation holds the ID of its trace.

## Failure and edge cases
- The evaluation of one job fails: it is saved as `failed` with the error, the run continues, and the next run tries it again (AC14).
- The context folder is not set, does not exist, or has no `.md` or `.txt` file with text: the run stops with a message that names the setting, before the database is opened (AC15).
- Other files in the context folder are skipped with a warning. Subfolders are not read. Empty files are skipped with a warning (AC15).
- The database path is not set, the file does not exist, or its schema version is newer than supported: the Evaluator stops with a message. It never creates the database (AC14).
- There is no job to evaluate: the run finishes normally with zero counts (AC12).
- A stopped run ends with exit code 1, a finished run with 0, also when single jobs failed (AC14).
- The log folder cannot be written: the app keeps working and logs to the console (AC9).

- The Collector stops early: the reason is logged as an error, so it is also in the log file (AC12).

## Not included
- Calls to a real model, a prompt template, and special roles for single context files.
- `--rescore`, parallel requests, updating `salary`, and a limit on jobs per run.
- Logs from the Angular app, metrics, the OpenTelemetry SDK, and the full log strategy.
- Traces in the Collector, and any other change to the Collector except logging.

## Decisions
- `design.md` moves into the repository, so that its history and its review work like those of the code. The move is committed before the cleanup, so that git keeps the full text.
- Serilog behind `ILogger`: the smallest setup for console and files. NLog is equal in ability but has its own rule format. The built-in logging has no general file output. ZLogger is built for a very high volume, and OpenTelemetry needs another running program.
- Traces use SerilogTracing, because the search found no official file output in the OpenTelemetry .NET SDK. Our code uses only .NET's `Activity` types, so a later change to the SDK affects only the setup.
- Logs and traces go to separate files, as the developer asked.
- The Evaluator is a class library with a separate console project, so that another app can start it later.
- The score of the mock is random and its texts are fixed. The verdict follows from the score, so that the two do not contradict each other.
- Fake evaluations need no cleanup rule: the real Evaluator starts with a new database.
- When a copy is refused again while the error is shown, the error stays as it is, because it is still true.
