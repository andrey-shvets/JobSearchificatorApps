-- Owned by the Collector (design.md, "Stored data — jobs"); created here at startup when missing.
CREATE TABLE IF NOT EXISTS jobs (
    job_id          INTEGER PRIMARY KEY,
    url             TEXT    NOT NULL,
    title           TEXT    NOT NULL,
    company         TEXT    NOT NULL,
    location        TEXT    NOT NULL,
    workplace_type  TEXT    NOT NULL,
    title_type      TEXT    NOT NULL,
    description     TEXT    NOT NULL,
    employment_type TEXT    NULL,
    salary          TEXT    NULL,
    linkedin_match  TEXT    NULL,
    search_name     TEXT    NOT NULL,
    fetched_at      TEXT    NOT NULL CHECK (fetched_at IS strftime('%Y-%m-%dT%H:%M:%SZ', fetched_at))
);
