# Plan 2: Evaluator and UI app

### Evaluator (C# class library and console app)

Iteration 15 builds a first part with a mock instead of a model: the setup, the context folder, the input hash, the job selection, saving, and the handling of failed jobs. The rest follows with the real model.

1. Project setup; config model: database path, backend, endpoint, model, parallelism, context folder, path to the prompt template.
2. Schema owned by the Evaluator: `evaluation` (job ID, evaluation score, verdict, reasons, missing requirements, raw response, backend, model, input hash, status, error, timestamp).
3. LLM client interface with one structured-output call; Anthropic implementation (C# SDK, prompt caching of the context); OpenAI-compatible implementation (LM Studio).
4. Input hash over the context files and the prompt template.
5. Job selection: unevaluated and `failed` jobs; later also jobs marked for re-evaluation (backlog in `design.md`).
6. Execution: synchronous requests with configurable parallelism; write each result as it arrives.
7. Failure handling: per-job failures recorded as `failed`; unreachable backend or auth failure stops the run.
8. Verification: run against a handful of saved jobs with each backend; check the stored fields.

### UI app (ASP.NET Core + Angular, one process, localhost)

9. API project with its own read models over `jobs`, `evaluation`, `visited`, `runs`; schema for `review` (status, reason, note, updated_at) owned by this app.
10. Endpoints: job list with filters and sort, job detail, review update, `title_type` update, rejected jobs, runs.
11. Config: skip-reason list served to the frontend.
12. Angular app: job list (Material table, filters), job detail with review actions, rejected jobs, runs.
13. Hosting: ASP.NET Core serves the Angular build, bound to localhost.
14. Handle an empty or partly created database (Collector or Evaluator not yet run).
15. Verification: run against a database filled by the Collector and the Evaluator; check filters, review changes and `title_type` edits.

### Deferred
- An analysis of skipped jobs to propose criteria changes.
