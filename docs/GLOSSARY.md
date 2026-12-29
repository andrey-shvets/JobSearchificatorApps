# JobSearchificator

Collects LinkedIn jobs, evaluates them with an LLM, and lets the user review them.

## Language

**Job ID**:
The number the project gives a job when it is added. It identifies the job everywhere in the project.

**External ID**:
The ID a job has in its source, such as the number LinkedIn gives it. The Collector uses it to skip jobs that were already added.

**Search**:
A LinkedIn job search that the Collector runs, saved as a link under a unique name. The link includes the filters set on LinkedIn.

**Title Type**:
The kind of role a job title stands for, such as SDET or QA. The Collector sets it, and the user can change it.

**Evaluation Context**:
The user's files that the Evaluator uses to judge every job, such as the CV.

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
