-- Written once by the Collector; a row never changes afterwards.
CREATE TABLE jobs (
    job_id          INTEGER PRIMARY KEY,
    external_id     TEXT    NOT NULL,
    url             TEXT    NOT NULL,
    title           TEXT    NOT NULL,
    company         TEXT    NOT NULL,
    location        TEXT    NOT NULL,
    workplace_type  TEXT    NOT NULL,
    description     TEXT    NOT NULL,
    employment_type TEXT    NULL,
    linkedin_match  TEXT    NULL,
    search_name     TEXT    NOT NULL,
    fetched_at      TEXT    NOT NULL CHECK (fetched_at IS strftime('%Y-%m-%dT%H:%M:%SZ', fetched_at))
);

-- Fields of a job that can change after it was added. One row per job, added together with the job.
CREATE TABLE job_metadata (
    job_id     INTEGER PRIMARY KEY REFERENCES jobs (job_id),
    title_type TEXT    NOT NULL,
    salary     TEXT    NULL
);

-- Written only by the Evaluator.
CREATE TABLE evaluation (
    job_id               INTEGER PRIMARY KEY REFERENCES jobs (job_id),
    evaluation_score     INTEGER NULL CHECK (evaluation_score BETWEEN 0 AND 10),
    verdict              TEXT    NULL CHECK (verdict IN ('strong', 'stretch', 'weak', 'skip')),
    reasons              TEXT    NULL,
    missing_requirements TEXT    NULL,
    raw_response         TEXT    NULL,
    backend              TEXT    NOT NULL,
    model                TEXT    NOT NULL,
    input_hash           TEXT    NOT NULL,
    status               TEXT    NOT NULL CHECK (status IN ('completed', 'failed')),
    error                TEXT    NULL,
    evaluated_at         TEXT    NOT NULL CHECK (evaluated_at IS strftime('%Y-%m-%dT%H:%M:%SZ', evaluated_at))
);

-- Written only by the Reviewer.
CREATE TABLE review (
    job_id     INTEGER PRIMARY KEY,
    status     TEXT    NOT NULL CHECK (status IN ('new', 'shortlisted', 'applied', 'skipped')),
    reason     TEXT    NULL CHECK ((status = 'skipped') = (reason IS NOT NULL)),
    note       TEXT    NULL,
    updated_at TEXT    NOT NULL CHECK (updated_at IS strftime('%Y-%m-%dT%H:%M:%SZ', updated_at))
);
