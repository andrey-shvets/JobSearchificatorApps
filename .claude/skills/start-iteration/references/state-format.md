# Iteration state

Folder: `<start folder>/.claude/iteration/`. It excludes itself from git with its own `.gitignore`.

| Path | Content |
|---|---|
| `state.json` | The state, described below |
| `spec.md` | The approved spec. `save-spec` copies it to the repository |
| `reviews/` | Diffs for the reviewer |
| `approved-tests/` | Copies of the protected tests, for `restore` |

## Fields you edit

| Field | Meaning |
|---|---|
| `commands` | `build`, `test` and `mutation` commands, as run in the repository |
| `steps` | `{ "number", "title", "criteria", "approved" }`; `approved` is `false` until the developer approves the finished step |

## Fields the script writes

`iteration`, `repository`, `kickoff`, `stage`, `step`, `approvals`, `reviewer`, `reviewRounds`, `steps[].approved`, `iterationBase`, `stepBase`, `lastReviewedTree`, `protectedTests`, `exceptions`, `passedChecks`, `savedSpec`. Do not edit them by hand.

The bases are IDs of snapshots: all files of the repository at that moment, with new files and without ignored ones. Git keeps them in its object storage, outside all branches, and deletes them during its cleanup, by default after two weeks.

## Commands

`node iteration.mjs <start folder> <command>`. File paths are absolute or relative to the repository.

| Command | Effect |
|---|---|
| `start <repository> <name> [<kickoff file>]` | Creates the state and takes the first snapshot |
| `step <number>` | Starts a step: takes its snapshot, clears the reviewer, and ends the protection of the previous step's tests. Refused if one of them was changed without an exception |
| `stage <1 to 18>\|closing` | Sets the current stage |
| `approve <gate> <answer>` | Records an approval, with the developer's answer word for word. The gate `step` also marks the current step as approved |
| `review <agent ID> 1\|2` | Records the reviewer and the round, before each review request |
| `diff step` | Everything since the step started |
| `diff review` | Everything since the last diff that was created |
| `diff iteration` | Everything since the iteration started |
| `protect <file> ...` | Records the checksums and protects the files. Ends their exceptions |
| `except <file> <reason>` | Allows changes to one protected file, after the developer approved them |
| `restore <file>` | Brings back the approved content |
| `verify` | Fails when a protected file was changed without an exception |
| `passed <check>` | Records that a check passed on the current files |
| `checks` | Shows for each recorded check which files changed since it passed |
| `save-spec <number>` | Copies the spec to `docs/iterations/<NN>-spec.md`. Never overwrites the spec of another iteration |
| `finish` | Deletes the state folder. Refused until the current spec is saved |

`diff` prints the path of the diff file and the changed files. Diffs contain new untracked files, but no ignored ones. The real git index is not changed.
