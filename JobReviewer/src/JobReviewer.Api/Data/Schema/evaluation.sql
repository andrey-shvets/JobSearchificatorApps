-- Owned by the Evaluator (design.md, "Evaluator"); created here at startup when missing.
CREATE TABLE IF NOT EXISTS evaluation (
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
