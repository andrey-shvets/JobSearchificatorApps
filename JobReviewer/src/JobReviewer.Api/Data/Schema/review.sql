-- Owned by JobReviewer (design.md, "UI app"). Created at startup when the database file exists.
CREATE TABLE IF NOT EXISTS review (
    job_id     INTEGER PRIMARY KEY,
    status     TEXT    NOT NULL,
    reason     TEXT    NULL,
    note       TEXT    NULL,
    updated_at TEXT    NOT NULL
);
