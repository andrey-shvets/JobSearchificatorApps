# Change history

One entry per iteration, newest first. Kickoff prompts: current one in `../../kickoff-prompt.md`, those of iterations 1 to 14 in `../../prompts/kickoff-prompt-iterationN.md`, later ones with their specs in `iterations/`. Each entry records the goal, the decisions taken, what changed, and what was left open. Details of the code are in git history; this file keeps the reasons and decisions.

## Iteration 15 (2026-12-29): design cleanup, logs and traces, mock Evaluator

**Goal:** a short `design.md` in the repository, a message when `Copy link` fails, logs and traces in files, and an Evaluator that saves fake evaluations which the UI shows. Spec: [15-spec.md](iterations/15-spec.md).

**Decisions**
- `design.md` holds only decisions, reasons, the backlog, rejected options and unverified facts. It is a reference, and may be outdated.
- Filtering belongs only to the Collector. The Evaluator evaluates every job without a completed evaluation.
- Serilog behind `ILogger`. NLog is equal in ability but has its own rule format; the built-in logging has no general file output; ZLogger is built for a very high volume; OpenTelemetry needs another running program.
- Traces use SerilogTracing and .NET's `Activity` types, so the OpenTelemetry SDK can replace it later. Logs and traces go to separate files.
- The log files have the name of the project, not an own short name.
- The Evaluator is a class library with a separate console app. Its context is a folder of `.md` and `.txt` files. The mock's score is random, its texts are fixed, and the verdict follows from the score.
- Marking single jobs for re-evaluation replaces the planned `--rescore` (backlog).
- New C# tests use TUnit's own assertions. The removal of AwesomeAssertions is in the backlog.
- The Collector and the Evaluator log every error that stops a run, also an unexpected one.

**Changes**
- New projects: `JobSearch.Logging`, `JobEvaluator`, `JobEvaluator.Console`, and the tests `JobSearch.Logging.Tests` and `JobEvaluator.Tests`.
- `JobSearch.Data`: `EvaluationRepository`. The API writes one trace for each request; its contract did not change.
- `JobReviewer.UI`: "Could not copy the link." in the job details.
- Scripts: `check.ps1` moved to `scripts/`. `scripts/mutation-tests.ps1 <project> [-File <name>]` replaces the script of each project and lists the mutants that survived. The run for `Data` now includes the Evaluator tests.
- Workflow: the git hook allows only a commit message that the developer wrote or saw before, and the state script has the commands `stage`, `approve` and `review`.

**Deviations from the spec:** none. Two additions: the Evaluator migrates an older database, like the Collector, and it stops when a waiting job cannot be read.

**Verified:** `check.ps1` passes with 0 warnings: `CodeRules.Tests` 43/43, `JobSearch.Data.Tests` 30/30, `JobSearch.Logging.Tests` 16/16, `WebAppTools.Tests` 23/23, `JobCollector.UI.Tests` 10/10, `JobCollector.Tests` 93/93, `JobEvaluator.Tests` 64/64, `JobReviewer.Api.Tests` 184/184, `JobReviewer.UI.Tests` 102/102, UI component tests 140/140. The real Evaluator and API ran on a copy of the test database.

**Mutation tests**

| Code | Killed | Survived |
|---|---|---|
| `JobSearch.Data` | 135 | 5 |
| `JobSearch.Logging` | 21 | 5 |
| `JobEvaluator`, before the last fixes | 72 | 4 |
| `EvaluationRun.cs` and `CollectRun.cs`, after them | 68 | 0 |
| `Program.cs` of the API and of `JobEvaluator.Console` | 28 | 0 |
| `job-details.ts` | 69 | 11, and 1 not covered |

The rest of the API, the Collector and the UI was not tested with mutants in this iteration.

**Known gaps**
- `JobSearch.Logging`: the survivors concern an empty log folder (no visible difference), the traces of requests (covered by the API tests, which do not run there), and two safeguards for closing the trace file that back each other up.
- `JobSearch.Data`: the survivors are in older code: two sort directions, the check for incomplete evaluations, and the search for migration scripts.
- `JobEvaluator`: the survivors were the default folder, the exception filter for unreadable files and two fixed texts of the mock. A later run of `EvaluationContextReader.cs` had no survivors.
- `job-details.ts`: the survivors are in older code: the browser tab title, `canLeave`, `showReview` and stopping the timer.
- Three browser tests failed once, when they ran in parallel with all other tests. The cause is unknown; all later runs passed.

**Next iteration (16):** class library and simple filters.

## Iteration 14 (2026-12-29): read three jobs from a public search

**Goal:** the Collector opens one LinkedIn search link without login, reads the first three jobs and saves those that are not saved yet. The result includes a list of the limitations of the public pages.

**Decisions**
- Playwright stays. `HttpClient` runs no scripts and does not fit the logged-in search later. Edge is the default browser; without a data folder each run starts without cookies and logins. The logged-in search will use its own data folder, not a profile of the user's normal browser.
- The Collector sends the IDs of a batch to `ExcludeSeenAsync` and opens only the jobs that are not saved. `ExistsAsync` checks one ID; the Collector does not use it.
- Saved jobs count towards the batch (`BatchSize` 3, `MaxBatches` 1). A random pause of 3 to 8 seconds comes before each job page.
- When a link leads to another job, the Collector writes a warning and continues. The first version stopped, so one such job would have blocked every later run. A missing required field still stops the run.
- All settings are checked before the database is created or a page is opened. This is part of the run, not of `Program.cs`, because the type of the app is not decided.
- Only the Collector creates the database file. `external_id` has an index that is not unique.
- Our own migration code stays. Evolve has had no stable release since 2023; DbUp is the first choice if a library is needed later.
- The extractors are named after the kind of page (`LinkedInPublic...`), because other kinds will follow. Choosing between them waits for the second kind.
- New title type `Manual QA`, also in the Reviewer.
- Tests that open a browser are in their own project, so that the mutation tests do not run them. The test that opens LinkedIn runs only on request.
- Orval formats `api.ts` with Prettier. Its raw output has double empty lines, and formatting the file afterwards made `check.ps1` fail.

**Changes**
- `JobCollector`, `JobCollector.Tests` and `JobCollector.UI.Tests` are new. The extractor tests use pages from LinkedIn that are stored in the repository.
- `JobSearch.Data`: `CreateIfNotExistsAsync`, WAL mode, `Schema/0002_index_external_id.sql`, `ExcludeSeenAsync`, `ExistsAsync`. The migrator sorts the scripts by version.
- `Job` and `JobMetadata` have more detailed summaries; `openapi.json` and `api.ts` are generated again.
- `mutation-tests-collector.ps1` has its content; `mutation-tests-data.ps1` also runs the Collector's tests.
- Documents: `design.md`, `plan-1-collector.md` (iteration 15 is new), Collector README (new), API README, `Core/README.md`.

**Limitations of the public pages**
1. Workplace type, salary and LinkedIn match have no field on the job page.
2. The first page showed 60 of 232 jobs. The rest needs scrolling or the "show more" button.
3. 5 of 60 job cards show an area without a country, for example "Warsaw Metropolitan Area".
4. Some job pages load twice. The cause is unknown; the page loader reads the page again.
5. The employment type is found by its English label, so the browser asks for English pages.
6. Job pages show a login popup, which the page loader closes. The search page showed none.

The filters of the link were respected. No login page, CAPTCHA or block appeared in the small number of pages opened.

**Verified:** `check.ps1` passes with 0 warnings: `CodeRules.Tests` 43/43, `JobSearch.Data.Tests` 20/20, `WebAppTools.Tests` 23/23, `JobCollector.Tests` 86/86, `JobCollector.UI.Tests` 10/10, `JobReviewer.Api.Tests` 178/178, `JobReviewer.UI.Tests` 101/101, UI component tests 134/134. On LinkedIn, a first run saved three jobs, and a second run opened no job page. The test that opens LinkedIn passed on request. Mutation score of the Collector: 95.77% (136 of 142), without the browser code and the classes that hold only settings; of the data project: 95.00% (114 of 120). One test was added after each of these two runs, for survived mutants. The API and UI mutation tests were not run.

**Open**
- Whether a LinkedIn login in Edge lasts between runs. This belongs to the logged-in search.
- Low priority: what LinkedIn shows for a removed job.

**Next iteration (15):** class library and simple filters.

## Iteration 13 (2026-12-28): nested job details

**Goal:** `JobDetail` groups the metadata, the evaluation and the review of a job, instead of one flat list of fields. What the user sees, `JobListItem` and the database do not change.

**Decisions**
- The job ID and the fields of the job stay at the top level; `metadata`, `evaluation` and `review` are parts. This replaces the original plan, where the job was a part too: the ID and the job's other fields belong together, and `job.job.title` is avoided.
- `JobDetail` inherits from `Job`, so a new job field is added in one place. The cost: the compiler accepts a `JobDetail` in `AddAsync`.
- `evaluation` is `null` for a job that was not evaluated. A failed evaluation uses the same type as a completed one, with empty fields. A separate type was rejected: it needs a union type in the response, and only one screen reads it.
- `review` is always present, with the status `new` when nothing was saved.
- The fields of a part have no prefix, for example `evaluation.status` and `review.note`.
- The new types are `EvaluationDetail` and `ReviewDetail`. The name `Evaluation` stays free for the type the Evaluator will save.
- `EmploymentType`, `LinkedInMatch` and `Salary` are `required` but can be `null`. The API always sends them, and the compiler reports a field that the Collector forgets.

**Changes**
- `JobSearch.Data`: `EvaluationDetail`, `ReviewDetail`; `JobDetail`, `Job`, `JobMetadata` and `JobsRepository` changed.
- `openapi.json` and `api.ts` are generated again. The UI reads the new fields; `evaluationLabel` takes the status, the verdict and the score.
- Tests read the fields from their new places. The title type tests also check that the salary stays. New component test: the label of a failed evaluation in the job details.
- Documents: `plan-1-collector.md` (iteration 13).

**Verified:** `check.ps1` passes with 0 warnings: `CodeRules.Tests` 43/43, `JobSearch.Data.Tests` 7/7, `WebAppTools.Tests` 23/23, `JobReviewer.Api.Tests` 178/178, `JobReviewer.UI.Tests` 101/101, UI component tests 134/134. The README and `CLAUDE.md` files and `design.md` were compared with the code; nothing to correct. Mutation tests were not run.

**Open:** nothing new.

**Next iteration (14):** read three jobs from a public search.

## Iteration 12 (2026-12-28): shared data project

**Goal:** move the data access code from `JobReviewer.Api` to `Core/src/JobSearch.Data`, which all apps will use. Two additions: adding a job, and database migrations.

**Decisions**
- A row in `jobs` never changes after it was added. Fields that can change later are in the new table `job_metadata`: `title_type` and `salary`. The salary stays free text; the Evaluator will be able to update it.
- The database creates `job_id`. The ID in the source is `external_id`, stored as text, because other sources may not use numbers.
- Adding a job always creates a new row. The Collector skips jobs that are already saved; the repository does not check this. This replaces item 8 of the original plan.
- Migrations: numbered scripts, run in one transaction, with the schema version in `PRAGMA user_version`. The version is a plain number: every script runs in order, and whether a change is harmless cannot be decided reliably.
- With a newer schema version than it supports, the Reviewer opens the database read-only. The other apps will stop.
- `/health` compares the schema versions itself. The connection factory and the error response do not name a reason for read-only mode.
- Script 1 creates the final tables. Existing data is not moved, because there was only test data.
- Reviews are allowed at any time, also while the Evaluator runs: they never write the same fields.
- The tests of the data project add and read through its own methods, without SQL. `JobsSeeder` in the API tests keeps its inserts, because those tests choose the IDs.
- One mutation test script per project.

**Changes**
- `JobSearch.Data`: connection, `DatabaseMigrator`, `Schema/0001_create_tables.sql`, both repositories and their types, `Job`, `JobMetadata`, `AddAsync`. `JobSearch.Data.Tests` is new.
- `JobReviewer.Api`: migrates the database at startup. A change of a read-only database returns 503. `JobDetail` has the new field `externalId`; the UI does not show it.
- `JobSearch.test.db` was created again with the same 55 jobs. Database files from before this iteration are not supported.
- `mutation-tests.ps1` is now `mutation-tests-api.ps1`; `mutation-tests-data.ps1` is new. The permission rules cover all of these scripts.
- Documents: `plan-1-collector.md` (nested job details are iteration 13, the Collector starts in 14), `design.md`, `GLOSSARY.md` (Job ID, External ID), READMEs, `Core/CLAUDE.md`.

**Verified:** `check.ps1` passes with 0 warnings: `CodeRules.Tests` 43/43, `JobSearch.Data.Tests` 7/7, `WebAppTools.Tests` 23/23, `JobReviewer.Api.Tests` 178/178, `JobReviewer.UI.Tests` 101/101, UI component tests 133/133. The move was checked separately, before the other changes. Mutation score of the API: 93.91% (108 of 115), of the data project: 96.30% (104 of 108). The API run took place before `SchemaVersions.App` was renamed to `Supported`.

**Open**
- The order in which migration scripts run has no test that can fail while there is only one script.
- WAL mode is not turned on; it is planned for iteration 14.

**Next iteration (13):** nested job details.

## Iteration 11 (2026-12-27 – 2026-12-28): plan of the Collector

**Goal:** an agreed plan for the Collector. No application code.

**Decisions**
- A shared data project comes first (`Core/src/JobSearch.Data`). The API's repositories move now, not later: the API tests cover them.
- The types the repositories return move out of the API, and the API returns them directly. Separate types with a mapping were rejected: only the Reviewer reads them.
- One repository per subject for all apps. Interfaces per app were rejected for now.
- Database upgrades with numbered SQL scripts from the start.
- The Collector starts with LinkedIn's public pages, without login, because this is easier than handling the login. The logged-in browser is deferred.
- The Playwright library loads the pages, and the data is extracted from the HTML. Rejected: Playwright MCP, which needs an AI call for every job, and extraction from plain text, which loses what is the title, company or location.
- Only the title and company are filtered before a job is opened. Every opened job is saved, and the detailed filter marks it afterwards, so that the user can accept a rejected job. A staging table is not needed.
- Searches are stored in the database, and a repeated run reads only newer jobs.
- LinkedIn's match label is not collected.

**Changes**
- Documents: `plan-1-collector.md` is rewritten; `design.md` (system overview, Collector, Evaluator, UI app, backlog, rejected options, unverified facts); `GLOSSARY.md` (Search).
- `mutation-tests-collector.ps1`: a placeholder.

**Verified:** the README and `CLAUDE.md` files and `design.md` were compared with the code; nothing to correct. `check.ps1` was not run, because no application code changed.

**Open:** nothing. The missing message of `Copy link` moved to "Small additions" in the backlog (`design.md`).

**Next iteration (12):** move the data access code to the shared data project.

## Iteration 10 (2026-12-27): checks instead of written rules

**Goal:** replace as much of the text written for agents as possible with code, analyzers, tests and database constraints.

**Decisions**
- Architecture tests use ArchUnitNET. NetArchTest was rejected: its last release is from 2021. `BannedApiAnalyzers` is not needed next to them.
- Our own analyzers report warnings `JSA0001` to `JSA0005`. Their compiler package has a fixed version, because an analyzer must not reference a newer compiler than the one that loads it.
- `PUT` becomes `PATCH` for the review request; the title type stays `PUT`. `skipped` always needs a reason. A request with only a note keeps the saved reason.
- The database refuses verdicts, statuses, scores and time formats that are not allowed, and a reason without `skipped`. Existing database files keep their old tables.
- Claude Code asks before a commit and before a mutation run. The settings are in the outer folder and in `JobSearchificatorApps` until only the second one is needed.
- Dropped: a trial of the remaining text, a script for the iteration skills, a rules review skill, a separate documentation check.
- Kickoff prompts are short and name only what the next goal needs.

**Changes**
- `Core`: `CodeRules.Analyzers`, `CodeRules.Tests`; `WebApplicationBuilder<T>.Create()` replaces the public constructor.
- `JobReviewer.Api`: `PATCH /api/jobs/{id}/review`; `CHECK` constraints in `Data/Schema`. The test database was created again.
- Existing violations of the new rules are fixed, mostly missing empty lines in tests.
- The unused `ApiFixture` is removed from the API tests.
- Documents: rules that are now checked are removed from the `CLAUDE.md` files. `design.md` points to the tests for the behavior of the UI. `tool-prep.md`, two skill copies and three of Claude's notes are deleted.

**Verified:** `check.ps1` passes with 0 warnings: `CodeRules.Tests` 43/43, `JobReviewer.Api.Tests` 174/174, `JobReviewer.UI.Tests` 101/101, UI component tests 133/133, `WebAppTools.Tests` 23/23. Each architecture test and analyzer was seen to fail on code that breaks its rule. Mutation score of the API: 95.10% (194 of 204); the `updated_at` mutant is killed.

**Open**
- `Copy link` shows no message when the browser refuses access to the clipboard.

**Next iteration (11):** plan the Collector; at most a very small first implementation.

## Iteration 9 (2026-12-27): mutation testing

**Goal:** mutation testing of the API, then of the UI: find mutants that no test kills, and write the tests that are worth having. Added at the end: partial review updates, and the removal of EF Core from the test framework.

**Decisions**
- API: Stryker.NET as a local tool. UI: StrykerJS, which starts Vitest itself; AnalogJS compiles the Angular code for it. Running `ng test` for every mutant was rejected: about an hour per run.
- Mutation tests are separate from `check.ps1` and are started when needed. There is no minimum score.
- Mutants that are never of interest are excluded in the settings, not with comments in the code: error texts, names of invalid parameters, the startup warning, the name of the health check, and code that only affects `openapi.json`. Every other survived mutant stays in the report, including those without an effect on the behavior.
- The SQL is not checked in another way: no mutation testing tool was found that fits SQLite and .NET.
- Test databases: the session setup keeps them when Stryker runs the tests (`STRYKER_MUTANT_FILE`), because several test processes use the folder. `mutation-tests.ps1` deletes the old ones before each run.
- Tests do not read the database directly, so the mutant that changes the text format of `updated_at` survives.
- A behavior that a browser test covers also gets a component test when the component's own logic decides it. Six such tests were added; this is an exception to "each behavior is tested in one place".
- Easy Apply is removed from the database schema, the API, the UI and the test data: nobody needs it.
- A review request contains only what the user changed. The API keeps every field left out, and a blank note removes the saved one. Before, saving in an old browser tab replaced a newer note and status (`audit-report.md`, problem 1).
- The test framework no longer supports EF Core: the solution uses Dapper, and only the framework's own tests used it.

**Changes**
- `JobReviewer.Api`: partial update in `ReviewEndpoints` and `ReviewRepository`; a request that changes nothing returns 400. `errors.Add(...)` in `JobsQuery` and `SqliteSchema.Tables` as a computed property, so that Stryker can exclude or test them. README: guide for the mutation tests.
- `JobReviewer.UI`: Save sends only the changes; `stryker.config.json`, `vitest.mutation.config.mts`, `vitest.mutation.setup.ts`, `npm run test:mutation`, README. Patched versions of `minimatch` and `qs` for Stryker through `overrides`.
- `Core`: `SwapDbContext`, its tests, the example database and two EF Core packages are removed (`audit-report.md`, problem 6).
- Tests: new cases for the API (largest page size, no configured title types, error body, partial review updates) and for the components (filters, sorting, title type, review, unsaved review, job not found). `GoBackWithUnsavedReviewAndStay_KeepsJobChangesAddressAndHistory` also checks the browser history.
- Repository: `dotnet-tools.json`, `mutation-tests.ps1`.
- Documents: `design.md` (review; the backlog item about mutation testing is removed), `JobSearchificatorApps/CLAUDE.md` (tool versions, no comments that only control a tool, test database folder), `Core/CLAUDE.md` and `Core/README.md` (no EF Core), `audit-report.md` (problems 1 and 6 solved).

**Verified:** `check.ps1` passes with 0 warnings: `JobReviewer.Api.Tests` 170/170, `JobReviewer.UI.Tests` 101/101, UI component tests 133/133, Core tests 23/23. Mutation score of the API: 94.76% (199 of 210 mutants killed). Mutation score of the UI: 83.52% (451 of 540). Both runs took place before the partial review update.

**Open**
- The mutation tests were not repeated after the partial review update, so its code has no mutation result yet.
- `Copy link` shows no message when the browser refuses access to the clipboard.
- Whether the review request becomes `PATCH`, and whether the API still accepts `skipped` without a reason, are open questions of iteration 10.

**Next iteration (10):** replace the written rules for agents with architecture tests, analyzers, database constraints, permissions and scripts, then measure which of the remaining text is useful.

## Iteration 8 (2026-12-27): sorting of the job list

**Goal:** the user can sort the job list in the UI. Added during the grilling: the filters and the order survive a page reload.

**Decisions**
- Sort fields: fetch date, verdict with score, title, company, location, title type, review status, LinkedIn match. Each has a natural order that can be reversed. The default stays newest first.
- The API sorts (`sort`, `reverse`), because the UI loads only the first 50 jobs. Loading all jobs and sorting in the UI was rejected: it saves one local request per change of order, and the loaded amount grows with every Collector run.
- `reverse` instead of `asc` / `desc`: best first is ascending by verdict, but descending by score. An unknown `sort` or `reverse` value returns 400. `/api/options` does not return the sort fields; the UI holds the list.
- Verdict: best first, then the higher score. Title type and review status: the order of the filter lists. LinkedIn match: labels A to Z. Jobs without a verdict (failed evaluations included) or without a label are last in both directions.
- Equal values: newest fetch date, then the higher job ID, in both directions.
- Text is compared by language-neutral .NET rules, through a collation on the API's connection; the database file does not change. SQLite's `NOCASE` was rejected: it places `Łódź` after everything that starts with Z. The filters keep their A–Z rule.
- Control: `Sort by` and `Reverse order` above the list, visible while it scrolls. Another field starts in its natural order. A new order shows the list from the top, and the open job stays open.
- After a review or a title type change the job keeps its place until the filters or the order change, or the page is reloaded.
- The page address holds the filters and the order, without empty and default values. This replaces the iteration 7 decision "The link holds no filters". Browser storage was rejected: a bookmark or a copied address would not hold them. `Copy link` still copies the job's address only.
- A change of the filters or the order updates the current step of the browser history, so Back still opens the previous job, with the filters and the order of that step.
- A filter value in a link that is not offered is shown as selected, so that it can be cleared. An unknown sort field or `reverse` value and a malformed date in a link are ignored.

**Changes**
- `JobReviewer.Api`: `JobSortField`, `JobsOrder`, `sort` and `reverse` in `JobsQuery`, the order in `JobsRepository`, the text collation in `SqliteConnectionFactory`; README (`TitleTypes` also sets the order of the menu, the filter and the sorting).
- `JobReviewer.UI`: new `job-sort` and `jobs-query.ts` (reads and writes the link parameters); `jobs-store.ts` keeps the address and the list in step; `job-filters` shows the filters from the address.
- Tests: `JobsSortTests` (API); `JobSortTests` and `JobListAddressTests` (browser), new cases in `JobReviewTests` and `JobLinkTests`; `jobs-query.spec.ts`, `job-sort.spec.ts`. `FilterAndSelectJob_KeepsFilteredList` now expects the filter in the address.
- After a code review: tests for a pause between two typed words of the title filter, and for retyping a part of a date.
- `SortBar.ChooseAsync` waits until the list of sort fields is closed. Without this, `ReturnToDefaultOrder_RemovesOrderFromAddress` failed in 5 of 60 repeated runs; with it, in none.
- Repository: the pin of `Microsoft.Bcl.Cryptography` is removed; restore reports no vulnerability without it.
- Documents: `design.md` (sorting, sort control, filters and order in the address; the backlog item about filters in the link is removed; `runs.status` is `running` until a run ends), `Core/CLAUDE.md`.

**Verified:** `check.ps1` passes with 0 warnings: `JobReviewer.Api.Tests` 161/161, `JobReviewer.UI.Tests` 101/101, UI component tests 113/113, Core tests 25/25. With 30,000 generated jobs, `GET /api/jobs` takes 0.22–0.30 s for every sort field, the same as for the default order.

**Open**
- `Copy link` shows no message when the browser refuses access to the clipboard.

**Next iteration (9):** mutation testing of the API, then of the UI.

## Iteration 7 (2026-12-27): app version, job link, title type

**Goal:** three small UI features: show the app version, show the job ID and give each job a direct link, change the title type of a job.

**Decisions**
- Version: Nerdbank.GitVersioning, one version for the whole repository, starting at `0.1`. Each commit raises the patch number; the minor version is raised in `version.json`. Chosen over GitVersion 7 (one patch per commit needed a preset its docs call experimental) and MinVer (no plain `0.x.x` without a tag on every commit).
- `GET /api/version` returns the version, so the UI shows the version of the running API. Writing it into the UI build was rejected: it needs an extra step before every start of Angular. Uncommitted changes are not marked. When the version cannot be loaded, nothing is shown.
- Link: `/jobs/{id}-{title}` with the Angular router. Only the ID identifies the job; the title part is ignored when a link is opened. A hash or a random ID was rejected: LinkedIn's ID is already unique, and both need a new database column. Job identity that does not depend on LinkedIn is in the backlog.
- The link holds no filters (backlog). A job outside the list opens in the details, and no card is marked. An unknown ID, or text without an ID, shows "Job … not found."; any address outside `/jobs/…` opens `/`.
- Cards are links, so a job can be opened in a new tab. Each selected job is one step in the browser history, and the window for unsaved reviews also covers Back and Forward.
- The details show the job ID as text and a `Copy link` button, which shows "Copied" for two seconds. The browser tab shows the title of the open job.
- Title type: a button with a menu in the row of tags. A choice is saved at once, separately from the review; choosing the current value does nothing. A stored value that is not configured is shown, but not offered.
- While a title type is being saved, another selected job opens after the save succeeds, and closing the page shows the browser's warning. After a failed save the old value returns, with a message.
- After a title type change the job stays in the list until the filters change. The filter offers the new value at once and keeps unused values until the page is reloaded.
- An unsaved review stays in the form when the title type changes.

**Changes**
- Repository: `version.json`; the version package applies to all C# projects through `Directory.Build.props`.
- `JobReviewer.Api`: `Features/Version`, README.
- `JobReviewer.UI`: `@angular/router`; `App` keeps the header, filters and list; the details are the routed component `job-details`; new `title-type`, `job-link.ts`, `app.routes.ts`, and `jobs-store.ts`, which holds the filters, list and choices for both parts. Shared styles moved to `styles.css`. The review form resets only when the saved review changes.
- Tests: `VersionTests` (API and browser), `JobLinkTests`, `JobTitleTypeTests` with its own `Site`, new cases in `JobReviewTests`, `version.spec.ts`, `title-type.spec.ts`, `job-link.spec.ts`. `AddressOf` and `ExpectListShows` are shared through `JobsTestBase`.
- After a code review: `Copy link` uses the job on screen instead of the address bar, and links with a query or a fragment mark the card.
- Documents: `design.md` (behavior, backlog), `GLOSSARY.md` (**Job ID**, **Title Type**), corrected test counts of iteration 6, `Core/CLAUDE.md` (the whole solution builds).

**Verified:** `check.ps1` passes with 0 warnings: `JobReviewer.Api.Tests` 137/137, `JobReviewer.UI.Tests` 79/79, UI component tests 94/94, Core tests 25/25.

**Open**
- The new buttons and the title type menu were not checked in a narrow window (backlog has the same check for the review section).
- `Copy link` shows no message when the browser refuses access to the clipboard.
- `runs.status` has no value for a run in progress.
- `Directory.Build.Props` → `Directory.Build.props` rename still not recorded in git.

**Next iteration (8):** sorting of the job list in the UI.

## Iteration 6 (2026-12-26 – 2026-12-27): review actions

**Goal:** review a job in the UI: mark it as applied, or as skipped with a reason.

**Decisions**
- The user chooses a status or a skip reason, writes a note, and presses one `Save` button; nothing is sent before that. This replaced a first version where each button saved at once.
- New review status `shortlisted`: selected to apply to, not applied yet. Order: `new`, `shortlisted`, `applied`, `skipped`. No schema change.
- Skip reasons stay in the API configuration, now with defaults: `Missing skills`, `Wrong role`, `Spoken language`, `Location`, `Low salary`, `Company`, `Closed`, `Duplicate`, `Other`. `Other` is a plain reason. Moving them to the database with IDs is in the backlog.
- A note is optional for every status and can be changed later.
- `PUT /api/jobs/{id}/review`: `reason` may be left out for a job that is already skipped; its reason is kept, even one that is no longer configured. Skipping any other job without a reason returns 400. A separate endpoint for the note was rejected.
- A reason that is no longer configured is shown, with a message, and `Save` needs a new choice.
- A "Current" line shows the saved review, except for `new`. The saved choice stays marked in a subdued color while another one is chosen. `Reset to new` removes the reason, keeps the note, and also waits for `Save`.
- Selecting another job with unsaved changes opens a window with `Save`, `Discard` and `Back`; closing or reloading the page shows the browser's warning. A job selected while a save is running opens after the save succeeds.
- A reviewed job stays in the list, and the count does not change, until the filters change.
- Job details: title and description on the left, evaluation and then review on the right.
- The note field opens as tall as its text plus one line, 25 lines at most, and can be resized by hand up to the same limit.
- Filters that need choices are disabled until these are loaded; the filter bar has its own loading and error message.
- Tests are not decided during the grilling: the test list is agreed as its own step.
- `docs/GLOSSARY.md` holds the project's terms.

**Changes**
- `JobReviewer.Api`: `shortlisted`, optional `reason` for skipped jobs, default skip reasons, README.
- `JobReviewer.UI`: components `job-review` and `unsaved-review`, new details layout, filter messages. `App` requests `/api/options` once for the filters and the review.
- Tests: `JobReviewTests` with its own `Site`, `ReviewSection`, `job-review.spec.ts`, `ApiFactory.WithSkipReasons`.
- `design.md`: review behavior and layout; new backlog entries (log strategy, job ID and direct link, narrow window check, skip reasons in the database).
- API contract for the UI (separate session, `tool-prep.md` item 6): the UI's API code is generated from `openapi.json` by Orval.

**Verified:** `JobReviewer.Api.Tests` 136/136, `JobReviewer.UI.Tests` 56/56, UI component tests 71/71, Core tests 25/25 pass; full `.slnx` build and UI build 0 errors, 0 warnings.

**Open**
- The review section was not checked in a narrow window (backlog, low priority).
- `runs.status` has no value for a run in progress.
- `Directory.Build.Props` → `Directory.Build.props` rename still not recorded in git.

**Next iteration (7):** app version in the UI, then job ID and direct link, then changing the title type in the UI.

## Iteration 5 (2026-12-24): first UI

**Goal:** the simplest UI with a job board look on top of the API, then user flows and tests.

**Decisions**
- One page: job list on the left, details of the selected job on the right. Always dark, no switch. No router; a selected job has no URL. The list shows the first 50 jobs, without paging.
- Details: job header on top; description on the left, review and evaluation on the right. In a narrow window the right column goes below the description.
- Filters apply as soon as they change, the title after a 300 ms pause in typing. Choices come from `/api/options`. The title field has a clear button. Details of a selected job stay open when the job is filtered out.
- `Fetched from` later than `Fetched to`: the UI shows a message and sends no request.
- New filter `workplaceType` in the API, with the same rules as `titleType`; `/api/options` returns `workplaceTypes` (types present in `jobs`, alphabetically).
- The Angular dev server proxies `/api` to `http://localhost:5224`; `API_URL` overrides the target. Serving the UI build from the API process (`design.md`) comes later.
- UI tests at two levels. Component tests (Vitest, mocked API): display variants, loading and error states. Browser tests (Playwright for .NET, `JobReviewer.UI.Tests`): flows against the real API and Angular server, with expected values taken from the API where possible.
- Browser tests use copies of a fixed database, `TestData/JobSearch.test.db` (55 jobs), which also serves for looking at the UI by hand. A seeded API started as an endless explicit test was rejected and removed.
- UI coverage without a minimum threshold. No mutation testing for the UI; for the API it is in the backlog.
- Initial bundle warning limit raised from 500 kB to 750 kB.

**Changes**
- `JobReviewer.UI`: job list, details, filters, component tests, `npm run test:coverage`, `proxy.conf.mjs`, README.
- `JobReviewer.Api`: `workplaceType` filter and options list, README.
- `JobReviewer.UI.Tests`: new project with `ApiServer`, `UiServer` and the shared `Site`.
- `design.md`: workplace type filter; backlog entries for API mutation testing, the version shown in the UI, and review actions.

**Verified:** `JobReviewer.Api.Tests` 129/129, `JobReviewer.UI.Tests` 30/30, UI component tests 37/37, Core tests 25/25 pass; full `.slnx` build 0 errors, 0 warnings.

**Open**
- `Review:SkipReasons` has no values, so no job can be skipped until it is configured.
- `runs.status` has no value for a run in progress.
- `Directory.Build.Props` → `Directory.Build.props` rename still not recorded in git.

**Next iteration (6):** review actions in the UI (applied, skipped with a reason, including `Other`), tests first. Later: version shown in the UI, API mutation testing (Stryker.NET).

## Iteration 4 (2026-12-23 – 2026-12-24): job list filters

**Goal:** filters for `GET /api/jobs` and the data-based lists in `/api/options` they need, test-first.

**Decisions**
- Verdict values are `strong`, `stretch`, `weak`, `skip` (were `match`, `maybe`, `no`), best first; `skip` = hard stop. A missing verdict is null in the database and in responses.
- Filter parameters: `title`, `verdict`, `titleType`, `reviewStatus`, `fetchedFrom`, `fetchedTo`. `verdict`, `titleType` and `reviewStatus` are repeatable: OR within a filter, AND between filters. An omitted or blank filter does not restrict the list. `totalCount` counts the filtered jobs.
- `title`: one value, contained anywhere in the job title; `%` and `_` are ordinary characters.
- `verdict=none` (filter only, never stored) returns jobs without a verdict, whatever the reason.
- `fetchedFrom` / `fetchedTo`: inclusive UTC days, `yyyy-MM-dd`. The API stores and returns UTC; the UI displays local time. A mismatch near midnight is accepted.
- Letter case is ignored in all filters (A–Z only, SQLite `NOCASE` / `lower`).
- Unknown verdict or review status, malformed date, `fetchedFrom` later than `fetchedTo` → 400 naming the parameter. A title type not in the data → empty list.
- `/api/options`: `verdicts` renamed to `verdictFilters` (verdicts, then `none`); `titleTypes` added (types present in `jobs`, configured ones first in configured order, then alphabetically; case duplicates once). 503 when the database file is missing.
- A missing table is an error, not a normal state (replaces the "partial databases" rule of iteration 3). The API creates missing `jobs`, `evaluation` and `review` tables at startup; `/health` returns 503 when one is missing; endpoints do not check for tables. The owning apps must create theirs with `IF NOT EXISTS` and the same schema.
- All timestamp columns: ISO 8601 UTC text with seconds (`design.md`, "System overview"). `runs.ended_at` is null until the run ends.
- Filter by the search that found the job (`search_name`) moved to the backlog (`design.md`, "Deferred").
- Rejected jobs and runs (endpoints and UI) moved to the backlog until the Collector is implemented (`design.md`, "Deferred").
- Tests: one class per filter in `Features/Jobs/Filters/`; one test covers several cases; combined filters are tested separately.

**Changes**
- API: `JobsQuery` (parsing, validation), `JobsFilter`, `FilterChoices`; `JobsRepository` filters and title type list; `DatabaseHealthCheck` replaces `DatabaseFileHealthCheck`; `ReviewUpdateResult` removed.
- `jobs.sql` and `evaluation.sql` moved from the test project to the API's `Data/Schema`; the tests link them.
- `Directory.Build.props`: analyzer packages apply only to `.csproj` projects; this fixes the NU1012 error of the `.slnx` build.
- Tests: filter classes, `DatabaseInitializationTests`, options and health tests, `null` JSON body tests for both PUT endpoints (400, no API change needed). Tests of the old missing-table behavior removed. A database created by `ApiFactory` always has all tables.

**Verified:** `JobReviewer.Api.Tests` 120/120 pass; Core tests 25/25 pass; full `.slnx` build 0 errors, 0 warnings.

**Open**
- `runs.status` has no value for a run in progress.
- `Directory.Build.Props` → `Directory.Build.props` rename still not recorded in git.

**Next iteration (5):** the simplest possible UI with a job board look; flows and tests are discussed after it. Later: mutation testing (Stryker.NET), coverage review.

## Iteration 3 (2026-12-21 – 2026-12-23): JobReviewer API

**Goal:** agree on the structure of `JobReviewer.Api` and its tests; health check with integration test; then the API endpoints test-first.

**Decisions**
- Layout: one API project, endpoints grouped in `Features/<Feature>/` (Health, Jobs, Options, TitleType, Review); all data access in `Data/` (repository interfaces, Dapper implementations, connection factory, schema). Tests mirror `Features/`; no repository tests.
- Data access with Dapper; EF Core judged overkill. `design.md` no longer treats "no shared code" as a rule: later the apps are expected to use one shared database component (likely in `Core/`).
- Tests run the API in memory (`WebApplicationFactory`) against SQLite files in `bin/.../TestDatabases`, cleared once per test session. `ApiFactory` (fluent, `Create()`) creates the database and seeds it: `WithDatabase`, `WithNewDatabase`, `WithJobs`, `WithEvaluations`, `WithConfiguration`, `WithTimeProvider`. A class fixture only when every test of the class can share one service instance.
- Seeding of tables owned by other apps goes through `JobsSeeder` (test project) with schema copies `jobs.sql` / `evaluation.sql`; it stands in for the future shared repository.
- RestEase clients use System.Text.Json (Core `ClientFor<T>(jsonOptions)`, default `JsonSerializerOptions.Web`). Tests use `ApiJson.Options`: camelCase string enums, numbers rejected. The API also rejects enum numbers (`allowIntegerValues: false`).
- Tests use the API's own request/response types. No concrete values in test names.
- Connection string `ConnectionStrings:Default` (default `Data Source=JobSearch.db`). Connections open with `Mode=ReadWrite`: the API never creates the file. The service starts without the file; database endpoints return 503.
- `/health`: 200 when the database file exists, 503 otherwise.
- `/api/options`: single source of the value lists for the frontend. Now: `reviewStatuses`, `verdicts` (enum declaration order), `skipReasons` (`Review:SkipReasons`, no default), `titleTypeChoices` (`TitleTypes`, default `Software Developer, SDET, QA, Other`). Configured lists are cleaned: blank dropped, trimmed, case-insensitive duplicates dropped. Lists read from data (`titleTypes` present in `jobs`, search names) come with the filters.
- `GET /api/jobs`: fields `id, title, company, location, titleType, verdict, evaluationScore, evaluationStatus, linkedInMatch, reviewStatus, fetchedAt`; sorted `fetched_at DESC, job_id DESC`; offset paging `page` (default 1) / `pageSize` (default 50, max 200), response `{ items, totalCount }`; invalid paging → 400; page past the end → empty items.
- `GET /api/jobs/{id}`: flat `JobDetail` with all `jobs` columns, evaluation fields (verdict, score, reasons, missing requirements only for `completed`; model, evaluated-at for both; error only for `failed`), review fields including `reviewUpdatedAt`. Unknown job or no `jobs` table → 404.
- `PUT /api/jobs/{id}/title-type`: value must be in `TitleTypes` (trimmed, case-insensitive, stored in configured spelling); 204 / 400 / 404.
- `PUT /api/jobs/{id}/review`: `status` required; `reason` required for `skipped`, rejected otherwise, must be a configured skip reason; `note` optional, trimmed, blank → null; `status = new` keeps a row and its note; upsert; `updated_at` from `TimeProvider`. 204 / 400 / 404; 503 when the `review` table is missing.
- `review` table is created by the API at startup when the database file exists (embedded `Data/Schema/review.sql`); missing file → warning, restart needed.
- Partial databases: reads check `sqlite_master`; missing `jobs` → empty list / 404, missing `evaluation` → null evaluation fields, missing `review` → status `new`.
- Schema recorded in `design.md`: `linkedin_match` (nullable `TEXT`, LinkedIn's match label, open set), `evaluation_score` (`INTEGER` 0–10, renamed from `score`), `verdict` / `review.status` / `evaluation.status` (lowercase `TEXT`), `reasons` / `missing_requirements` (`TEXT`, JSON array), `job_id INTEGER PRIMARY KEY`, `fetched_at` ISO 8601 UTC text, title type values and display order.
- `global.json` opts in to Microsoft.Testing.Platform: `dotnet test --project <test project>` works.

**Changes**
- `JobReviewer.Api`: health, options, jobs list and detail, title-type and review endpoints; `Data/` with connection factory, repositories, schema helper, startup table creation, 503 exception handler.
- `JobReviewer.Api.Tests`: infrastructure (`ApiFactory`, `ApiFixture<T>`, `TestDatabase`, `JobsSeeder`, row records, `ApiJson`, session hooks) and tests per feature.
- Core: System.Text.Json RestEase serializers; `ClientFor` uses them by default.
- `JobSearchificatorApps/CLAUDE.md`: C# style rules and API test conventions.

**Verified:** `JobReviewer.Api.Tests` 75/75 pass; Core tests 25/25 pass; both builds 0 warnings.

**Open**
- Review endpoint work (and the review fixes) is not committed; last commit adds the title-type endpoint.
- A JSON body of literal `null` for the PUT endpoints is not tested (400 from binding or 500 from the endpoint is unverified).
- Formats of other timestamp columns (`evaluated_at`, `visited_at`, `runs.*`) are not decided; the API reads `evaluated_at` and `review.updated_at` as ISO 8601 UTC.
- Full `.slnx` build still fails with NU1012 in `JobReviewer.UI.esproj`.
- `Directory.Build.Props` → `Directory.Build.props` rename still not recorded in git.

**Next iteration (4):** filters for `GET /api/jobs`, with the data-based option lists they need. Later: mutation testing (Stryker.NET), coverage review.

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
