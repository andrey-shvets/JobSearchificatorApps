# Plan 1: Collector

Agreed in iteration 11 (2026-12-28). `design.md` holds the design decisions; this file holds the order of work. The design of the new tables is a separate, later discussion.

## Iteration 12: shared data project

1. New project `Core/src/JobSearch.Data`, used by all three apps. It never depends on an app.
2. The connection, the table definitions, `JobsRepository` and `ReviewRepository` move there from `JobReviewer.Api/Data`.
3. `JobDetail`, `JobListItem` and the filter, sort order, verdict and status types move out of the API. No new classes and no mapping: the API returns the moved classes directly.
4. The title type order is passed to the repository as a value, because the setting stays in the API.
5. The API keeps the checks of request values, error responses, the health endpoint and the settings. `openapi.json` changes only when a change of the API was agreed.
6. One repository per subject, used by all apps. Which app writes which table stays a written rule.
7. New table `job_metadata` for the fields that can change after a job was added, now `title_type` and `salary` (free text). A row in `jobs` never changes.
8. Adding a job always creates a new row with an ID made by the database. The ID in the source is `external_id`. The repository does not check for duplicates: the Collector does, before it opens a job. `JobsSeeder` keeps its own inserts, because the tests choose the IDs.
9. Database migrations: numbered SQL scripts, with the version stored in the database file (`PRAGMA user_version`). Each app runs the missing scripts at startup, in one transaction. Script 1 creates all tables. The Reviewer still does not create a missing database file. It opens a database with a newer schema version than it supports read-only; the Collector and the Evaluator stop.
10. Mutation tests: one script per project, so that each can run alone: `mutation-tests-api.ps1` and `mutation-tests-data.ps1`. The data script mutates only the shared project, but runs its own tests and those of all apps that use it.

## Iteration 13: nested job details

`JobDetail` keeps the job ID and the fields of the job at the top level. Its metadata, its evaluation (`null` when not evaluated) and its review become parts of their own: `metadata`, `evaluation` and `review`. This changes the API response, `openapi.json` and the UI. `JobListItem` stays flat.

## Iteration 14: read three jobs from a public search

The Collector opens one search link without login, in a private browser session, and reads the first three job descriptions. The search link and the database path are in the config file; the database path has no default.

1. The flow, with a mock extractor: read the first three job links from the search page, ask the repository which of these jobs are not saved yet, open only their pages, pass the HTML to the extractor, save the jobs to a temporary database. The IDs and links are real, the other fields are made up.
2. The real extractor replaces the mock. It takes HTML and returns a job. It is built and tested with pages that the flow loaded; they are stored in the repository.
3. The title type: ordered regex rules in the config, first match wins, otherwise `Other`.
4. The shared project turns on WAL mode, which `design.md` requires but the code does not set yet: from here on, a second app writes to the database.

`mutation-tests-collector.ps1`, now a placeholder, gets its content, and the data script also runs the Collector's tests.

The result includes a list of the limitations found. Expected ones, not verified: a login page instead of results, ignored filters, only part of the results, blocked requests after a number of pages.

## Iteration 15: not a Collector iteration

Cleanup of `design.md`, a message for `Copy link`, logs and traces, and an Evaluator with a mock (`plan-2-evaluator-ui.md`). The Collector changes only for logging.

## Iteration 16: class library and simple filters

1. `JobCollector` becomes a class library. The new project `JobCollector.Console` starts it. An API can be added later without changing the flow.
2. Filters in the config: `include` and `exclude` lists for title, company and location. They use the data on the job cards, so a rejected job is not opened.
3. A rejected job is written to the console with its rule and is not saved, so no new tables are needed. Each run checks it again.
4. The search stays in the config.

## Later iterations, all with public pages

1. Searches in the database, with `add-search` and `collect`, the tables for filter results, and a stop on login or CAPTCHA pages.
2. All result pages, run history, and only newer jobs on repeated runs.
3. The detailed filter, and rejected jobs in the Reviewer. Until then, every opened job appears there unfiltered.
4. Database backup before a run.

Then the real Evaluator (`plan-2-evaluator-ui.md`).
