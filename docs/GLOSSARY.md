# JobSearchificator

Collects LinkedIn jobs, evaluates them with an LLM, and lets the user review them.

## Language

**Verdict**:
The Evaluator's conclusion about how well a job fits: strong, stretch, weak or skip. A job without a completed evaluation has none.

**Review**:
The user's own decision about a job: a **Review Status**, with a **Skip Reason** when skipped and an optional **Review Note**.

**Review Status**:
The state of a **Review**: new (no decision yet), shortlisted (selected to apply to, not applied yet), applied or skipped.

**Skip Reason**:
Why the user skipped a job, chosen from a fixed list. `Other` is a complete reason and needs no explanation.

**Review Note**:
Optional free text the user attaches to a **Review**, at the time of the decision or later.
