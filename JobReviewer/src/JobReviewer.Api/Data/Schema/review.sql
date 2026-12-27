-- Owned by JobReviewer (design.md, "UI app"). Created at startup when the database file exists.
CREATE TABLE IF NOT EXISTS review (
    job_id     INTEGER PRIMARY KEY,
    status     TEXT    NOT NULL CHECK (status IN ('new', 'shortlisted', 'applied', 'skipped')),
    reason     TEXT    NULL CHECK ((status = 'skipped') = (reason IS NOT NULL)),
    note       TEXT    NULL,
    updated_at TEXT    NOT NULL CHECK (updated_at IS strftime('%Y-%m-%dT%H:%M:%SZ', updated_at))
);
