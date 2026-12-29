# LinkedIn Job Filter: design decisions

Decisions and their reasons. Order of work: `plan-1-collector.md`, `plan-2-evaluator-ui.md`. Terms: `GLOSSARY.md`. Settings: the README of each app. Existing tables: `Core/src/JobSearch.Data/Schema`. Behavior: the tests.

## Goal

Collect LinkedIn search results automatically, keep the jobs that pass configured checks, evaluate them with an LLM, and review them in a local UI. Volume: hundreds of jobs per day, as many as the user browses by hand. Main constraint: limited load on LinkedIn, with a cap on opened jobs per run and pauses between pages.

## System overview

Three separate C# apps share one SQLite file in WAL mode. All database access is in `Core/src/JobSearch.Data`, with one repository per subject. A written rule says which app writes which table:

| App | Started | Writes |
|---|---|---|
| Collector | On demand | `jobs` and `job_metadata` (insert only), `visited`, `runs`, searches, filter results |
| Evaluator | On demand, console | `evaluation`, `job_metadata.salary` |
| Reviewer: API and UI | Local web app | `review`, `job_metadata.title_type` |

- The Collector never updates existing rows, so changes made by the user are safe.
- Each app migrates the database at startup. When the database is newer than the app supports, the Reviewer opens it read-only, and the other apps stop. Only the Collector creates the file.
- Timestamps are `TEXT` in ISO 8601 UTC with seconds, e.g. `2026-12-22T10:15:00Z`, so text order equals time order. Rows of the same second need a second sort key.
- Lists such as `reasons` and `missing_requirements` are `TEXT` holding a JSON array of strings.
- Dapper, because EF Core is more than this needs.
- Logging: Serilog behind `ILogger`, set up in `Core/src/JobSearch.Logging`. Readable text goes to the console; logs and traces go as JSON to separate daily files. Traces use .NET's `Activity` types, so the OpenTelemetry SDK can replace SerilogTracing later.

## Collector

**Browser access**
- Public pages without login, because handling the login is harder. Limitations: no workplace type, salary or LinkedIn match; only part of the results on the first page; some job cards show an area without a country.
- Playwright for .NET, as a library. Rejected: Selenium (Playwright is already used for the UI tests), PuppeteerSharp (slow to follow the original), LinkedIn's internal API with cookies (undocumented), Playwright MCP (needs an AI call for every job).

**Searches**
- Planned: searches in the database, each with a unique name and a LinkedIn link that includes the filters. `add-search <name> <link>` adds one, `collect` runs all, `collect <name>` runs one.
- A repeated search asks only for jobs newer than the start of its last completed run, plus about an hour. The first run uses the link unchanged. An incomplete run does not count, so its period is read again.
- The same job with a new external ID is a new job; the user skips it as `Duplicate`.
- A rerun starts from page 1 and skips cards whose external ID is in `visited`.

**Filters**
- Checks run in order; the first failing one ends the list, and its rule is recorded.
- First checks: regex `include` and `exclude` lists for title, company, location and description, ignoring case. A field passes if it matches any `include` (or there is none) and no `exclude`.
- Title, company and location are checked on the job card, before the job is opened, to reject obvious mismatches.
- Every opened job is saved, except when its link leads to another job. The description checks run on saved jobs and mark each as passed or rejected. A job without a result has not been filtered yet, so an interrupted run loses nothing.
- Changed rules apply only to newly saved jobs. The user can accept a rejected job in the UI.
- The title type is set by a separate component, which never rejects a job.

**Stored data**
- LinkedIn's match label is stored as shown, because the labels differ by account type. The number of applicants is not stored.
- Salary is free text; amounts and currencies are not calculated.
- `visited` (to be revised with the table design): every checked external ID with its time, stage (`card`, `description`, `saved`), rejecting rule and title. No size limit.
- `runs`: start, end, status (`running`, `completed`, `completed_limit`, `stopped_guard`, `error`), stop reason, and the numbers of cards seen, passed and saved.

**Safety**
- Selectors are in a JSON file, so that changed pages need no rebuild. A missing required field stops the run and names the selector. LinkedIn's "no matching jobs" message is a valid empty result.
- Planned: login, checkpoint, CAPTCHA and unusual-activity pages stop the run, with a notification and no automatic retry. The first notifier writes to the console.
- The number of opened jobs per run is limited, and the pauses between pages are configurable.

## Evaluator

- A class library, `JobEvaluator`, with a separate console app, so that another app can start it later.
- It evaluates every job that has no evaluation or a `failed` one. Filtering belongs only to the Collector.
- Input: the job and the Evaluation Context, which is all `.md` and `.txt` files of one configured folder. The real Evaluator adds a prompt template.
- Now: a mock with random scores and fixed texts, saved as backend and model `mock`. The real Evaluator starts with a new database.
- Planned: a client with a structured-output call and two implementations; the settings choose one and its model:
  - Anthropic: official C# SDK, with prompt caching of the context.
  - OpenAI-compatible: LM Studio (default `http://localhost:1234/v1`) or similar.
- A Claude Pro subscription does not cover API calls.
- Requests are synchronous; the number of parallel requests will be configurable.
- The score (0–10) comes from the AI and sorts jobs within a verdict. The verdict `skip` means a hard stop.
- A new evaluation replaces the old one; there is no history. The input hash shows which context an evaluation used.
- A job that fails (API error after the SDK's retries, answer that does not match the schema, refusal) is saved as `failed`; the run continues, and the next run tries it again. An unreachable backend or a refused login stops the run.

## Reviewer

- ASP.NET Core serves the Angular build and the API in one process, bound to localhost, without authentication. Today the Angular development server serves the UI.
- Angular, because its structure resembles ASP.NET Core, and tables, forms, HTTP and routing are built in.
- The API sorts and filters the jobs, because the UI loads only the first 50.
- A review without a row counts as `new`. The skip reason is stored by name.
- Planned screens: rejected jobs with their rule, and the Collector's runs. Rejected jobs are hidden in the job list by default.
- One version for the whole repository, made by Nerdbank.GitVersioning.

## Backlog

**Collector**
- Logged-in browser, if public pages are not enough, with its own profile. `login` opens the login page and records success; `collect` needs it. Skip cards marked "Viewed" (configurable, default on).
- UI page for searches; until then `add-search`.
- `JobCollector.API`, to start runs and manage searches from the UI: background runs, progress, stopping, only one run at a time.
- Command that applies changed filter rules to saved jobs.
- Database backup before a run, when the last one is older than 24 hours; it replaces that one.
- A column for the source, before a second source is added: external IDs could be equal.
- Low priority: store events, for example "the job was already saved".

**Evaluator**
- Mark a job for re-evaluation, with an optional reason such as "updated CV". The Evaluator then takes new and marked jobs. This replaces `--rescore`.
- Several context folders, a filter for the files, or a model that chooses them.
- Analyze skipped jobs and their reasons to propose better criteria.

**Reviewer**
- Rejected jobs and runs: API endpoints and screens.
- Filter by the search that found the job, with the search names in `/api/options`.
- Skip reasons in the database, so that renaming one also applies to existing reviews.

**All apps**
- Replace AwesomeAssertions with TUnit's own assertions in all C# tests, and remove the package. New tests already use TUnit's assertions.
- Logs: the full strategy, logs from the Angular app (needs an API endpoint that receives them), and metrics.
- Separate databases for trials and real data, the real one outside the repository.
- GitHub Actions: build and run the tests, only if it is free. Checked 2026-12-29: public repositories are free on standard runners; private ones on GitHub Free have $12 of compute per month, about 1,200 minutes on Windows or 2,000 on Linux. Without a payment method, runs stop at the limit.
- Undecided: a `dev` command that starts the API and the UI with a copy of the test database. Check .NET Aspire and existing tools first.
- Undecided: move the test database generator (`prompts/make-test-db.py`) into the repository, in Python or C#. It replaces `JobSearch.test.db` without asking.

## Rejected options (do not propose again)

- LinkedIn job alert emails; a browser extension that captures pages.
- Manual steps during a run, except the one-time login. Scheduled runs.
- Stopping a search by date order; LinkedIn's own filter for newer jobs is used.
- Python for any app; Streamlit; Blazor; React.
- Separate `applied` and `skipped` flags; storing the user's title type next to the original.
- Message Batches API; review decisions in the Evaluator's prompt (for now).
- Development tools: a `new-filter` skill, a separate test strength check (mutation tests cover it), contract tests while the API has no outside clients, `@hey-api/openapi-ts` (vulnerable dependencies, 2026-12-25), before and after screenshots of the UI.

## Unverified facts

- LinkedIn's pages when logged in: 25 job cards per page on the left, loaded while scrolling; details on the right, without a new page (`currentJobId` in the address). Also the "Viewed" label, the "no matching jobs" message, and challenge pages.
- Which periods LinkedIn accepts in a search link (`f_TPR`). Seven days (`r604800`) works.
- How the `login` command can detect a successful login.
- Whether LM Studio also offers an Anthropic-compatible endpoint, and how well the chosen local model keeps to the schema.
