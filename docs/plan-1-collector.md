# Plan 1: Collector (C# console app)

1. Solution setup: .NET console project, Playwright for .NET, Microsoft.Data.Sqlite, config loading (JSON).
2. Config model: database path, Chrome executable and profile directory, searches (name + URL), card rules, description rules, `title_type` map, "skip Viewed" flag, per-run cap, pacing ranges.
3. Schema and migrations owned by the Collector: `jobs`, `visited`, `runs`; WAL mode and busy timeout on open.
4. Browser Session: start Chrome with the dedicated profile and a debugging port, attach over CDP, close on exit.
5. `login` command: open the login page, wait for a logged-in signal, record success; `collect` refuses to run without it.
6. Selector file (JSON) and Extractor: card fields (job ID, title, company, location, workplace type, "Viewed") and pane fields (description, employment type, salary, Easy Apply).
7. Required-field check: missing job ID, title or description stops the run with status `error` and names the selector; "no matching jobs" counts as a valid empty page.
8. Guard: detect login, checkpoint and CAPTCHA pages; stop the run with status `stopped_guard`.
9. Notifier interface with a console implementation; called by the Guard and on errors.
10. Rule Engine as a chain of checks: `ICheck` (returns pass, or fail with the matching rule), built from config into two ordered chains (card, description); the first failing check stops the chain and its rule is recorded in `visited`. Initial checks: regex include/exclude per field, case-insensitive, and "Viewed". The chain is an ordered list run in a loop, without handlers linked by `next`.
10a. `title_type` mapper: a separate component, not a check (it classifies, never rejects); regex map with `Other` fallback.
11. Navigator: open each search URL, iterate cards and pages, skip known IDs and Viewed cards, open the pane only for jobs that pass the card check, apply pacing between actions.
12. Persistence: insert into `jobs` for passing jobs (insert only), write a `visited` row for every checked job with stage and rule, update `runs` with counts and status.
13. Per-run cap: stop with `completed_limit` once the number of opened descriptions reaches the limit.
14. Tests: Rule Engine and `title_type` mapping as unit tests; Extractor against saved HTML snapshots of a search page.
15. Manual verification: one real run against a small search, then a rerun to confirm known IDs are skipped.
