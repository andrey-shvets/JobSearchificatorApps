-- Owned by the Evaluator (design.md, "Evaluator"); created here at startup when missing.
CREATE TABLE IF NOT EXISTS evaluation (
    job_id               INTEGER PRIMARY KEY REFERENCES jobs (job_id),
    evaluation_score     INTEGER NULL,
    verdict              TEXT    NULL,
    reasons              TEXT    NULL,
    missing_requirements TEXT    NULL,
    raw_response         TEXT    NULL,
    backend              TEXT    NOT NULL,
    model                TEXT    NOT NULL,
    input_hash           TEXT    NOT NULL,
    status               TEXT    NOT NULL,
    error                TEXT    NULL,
    evaluated_at         TEXT    NOT NULL
);
