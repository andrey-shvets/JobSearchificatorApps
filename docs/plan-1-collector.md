# Plan 1: Collector

Agreed in iteration 11 (2026-12-28). `design.md` holds the design decisions; this file holds the order of work. The design of the new tables is a separate, later discussion.

## Iteration 12: shared data project

1. New project `Core/src/JobSearch.Data`, used by all three apps. It never depends on an app.
2. The connection, the table definitions, `JobsRepository` and `ReviewRepository` move there from `JobReviewer.Api/Data`.
3. `JobDetail`, `JobListItem` and the filter, sort order, verdict and status types move out of the API. No new classes and no mapping: the API returns the moved classes directly.
4. The title type order is passed to the repository as a value, because the setting stays in the API.
5. The API keeps the checks of request values, error responses, the health endpoint and the settings. Its behavior and `openapi.json` do not change.
6. One repository per subject, used by all apps. Which app writes which table stays a written rule.
7. The inserts in the test class `JobsSeeder` move to the repositories, until the Collector brings something more suitable.
8. Adding a job that is already saved changes nothing and reports that it is already saved.
9. Database upgrades: numbered SQL scripts, with the version stored in the database file (`PRAGMA user_version`). Each app runs the missing scripts at startup. Script 1 creates today's tables. The Reviewer still does not create a missing database file.
10. Mutation tests: one script per project, so that each can run alone: `mutation-tests-api.ps1` and `mutation-tests-data.ps1`. The data script mutates only the shared project, but runs the tests of all apps that use it.

## Iteration 13: read three jobs from a public search

The Collector opens one search link without login, in a private browser session, and reads the first three job descriptions. The search link and the database path are in the config file; the database path has no default.

1. The flow, with a mock extractor: read the first three job links from the search page, open each page, pass its HTML to the extractor, save the jobs to a temporary database. The IDs and links are real, the other fields are made up.
2. The real extractor replaces the mock. It takes HTML and returns a job. It is built and tested with pages that the flow loaded; they are stored in the repository.
3. The title type: ordered regex rules in the config, first match wins, otherwise `Other`.

`mutation-tests-collector.ps1`, now a placeholder, gets its content, and the data script also runs the Collector's tests.

The result includes a list of the limitations found. Expected ones, not verified: a login page instead of results, ignored filters, only part of the results, blocked requests after a number of pages.

## Later iterations, all with public pages

1. `add-search` and `collect` for the first results page, with the title and company filter, pacing, a limit on opened jobs, and a stop on login or CAPTCHA pages.
2. All result pages, run history, and only newer jobs on repeated runs.
3. The detailed filter, and rejected jobs in the Reviewer. Until then, every opened job appears there unfiltered.
4. Database backup before a run.

Then the Evaluator (`plan-2-evaluator-ui.md`).
