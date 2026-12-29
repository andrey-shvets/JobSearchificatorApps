---
name: start-iteration
description: Runs one development iteration with approval gates - questions, spec, contracts, tests, implementation, independent review and mutation tests.
argument-hint: "[kickoff file or goal]"
disable-model-invocation: true
---

# Start an iteration

Kickoff file or goal from the developer, if given: $ARGUMENTS

Respond in ISO 24495-1:2023 plain language.

You are the orchestrator. The developer decides at every gate. **GATE** means: show the result, stop, and wait for an explicit answer. A question, a comment or silence is not an approval.

## Repository and state

- Start folder: `${CLAUDE_PROJECT_DIR}`. It is the repository root or a parent folder of it.
- Find the repository first: `git rev-parse --show-toplevel` in the start folder; if that fails, look for folders with `.git` below it. If there are several, ask which one.
- Run every git, build and test command in the repository. Read its instruction file (`CLAUDE.md`, `AGENTS.md` or similar), and those of the folders you work in. Its rules apply and are not repeated here.
- State, spec and diffs are in `${CLAUDE_PROJECT_DIR}/.claude/iteration/`. Its format, and all commands of the state script, are in [state-format.md](references/state-format.md). Read it before the first use.
- State script, called `STATE` below: `node "${CLAUDE_SKILL_DIR}/scripts/iteration.mjs" "${CLAUDE_PROJECT_DIR}"`.
- After every stage and every gate, update `stage` and `approvals` in `state.json`.
- If `state.json` exists, an iteration is active: report its stage and step, and continue there.

## Once per iteration

1. **Context.** Read the given kickoff file. Without an argument, read `kickoff-prompt.md` in the start folder; if it is missing, ask for the goal. Read what it names, then the relevant code. If it contradicts the code or the documents, list the problems and wait for an answer. Run `STATE start <repository> <name> [<kickoff file>]`. Find the build, test and mutation test commands in the instruction file or the repository, and save them in the state.
2. **Questions.** Run `grill-with-docs`, or ask the user to run it. If it is not installed, use `grill-me` the same way. Ask what the code and the documents cannot answer, and recommend an answer for each question. The kickoff prompt says what is wanted; how to build it is decided here.
3. **Spec.** Write `spec.md` in the state folder from [spec-template.md](references/spec-template.md), with numbered acceptance criteria. **GATE**
4. **Steps.** Only now split the spec into small steps. One goal of the kickoff prompt can need several steps. Each one names its criteria and leaves the solution buildable. Save them in the state. **GATE**

## For each step

Begin with `STATE step <number>`. It takes the snapshot for the diffs of this step, and ends the protection of the previous step's tests.

5. **Contracts and test list.** Create contracts and skeletons that throw `NotImplementedException`, or the equivalent of the language. The solution builds. Suggest tests, each mapped to a criterion and named `UnitOfWork_StateUnderTest_ExpectedBehavior`.
6. **Review of the design.** Start a new `iteration-reviewer` and save its agent ID in the state. Send it the contracts and the test list. Adjust.
7. **Approval of the design.** Two separate gates:
   - the contracts. **GATE**
   - then the tests. **GATE**
8. **Tests.** Write the approved tests. Run them and confirm that the new ones fail for the expected reason, not because of a build or setup error. Then run `STATE protect <files>` for all files with approved tests. From here until the next step starts, a hook blocks edits to these files.
9. **Implementation.** Implement until the build, the analyzers and the tests pass. Whenever a complete check passes, here or later, run `STATE passed <check>`, for example `build`, `tests` or `mutation-<project>`.
10. **Review of the code.** Run `STATE diff step` and send the diff to the same reviewer. Fix the findings.
11. **Mutation tests.** Run them on the changes of this step. Close reasonable gaps, and explain each survivor you leave. If the repository has no mutation testing tool, propose one and ask. If the developer declines it, or it cannot run, say so in the report. Never skip this stage silently.
12. **Review of the rest.** Run `STATE diff review` and send everything changed since the last review to the same reviewer. Fix the findings.
13. **Report.**
    1. Run the build and the tests, and `STATE verify`.
    2. Report with [step-report-template.md](references/step-report-template.md). If extra tests are in a new file, propose merging them into the main test file; this needs an exception for that file. **GATE**
    3. Apply requested changes, verify again, and report again until approved. The tests stay protected during this. If code changed after the last review, send it to the reviewer as in stage 12.
    4. Suggest a commit message, or several if the step should be split into several commits. Commit only what the developer approves; the approval of the step is not an approval of a commit.
14. **Cosmetic feedback.** For feedback about style, propose a matching rule for `.editorconfig`, an analyzer or the instruction file. Apply it only if approved.
15. **Next step.** Describe it. Run `grill-with-docs`, or ask the user to run it, only if there are new unknowns. If the finished step used much context, suggest `/compact` with a short text that says what to keep. Update the state before. After it, read this file and the state again. Wait until the developer tells you to continue.

## After all steps

16. **Full test suite.** Run `STATE checks`. Run the suite if a relevant file changed since it passed.
17. **Final review.** Start a new `iteration-reviewer`. Run `STATE diff iteration` and send it the whole diff with the spec. Fix the findings.
18. **Final approval.** Show the result, the fixes and the open findings to the developer. **GATE** Suggest commit messages for the fixes, as in stage 13. Then ask the developer to run `/close-iteration`.

## Reviews

- Send only what [review-request.md](references/review-request.md) lists, without your reasons or a defense of the work.
- Keep one reviewer per step: continue it with `SendMessage` and the saved agent ID. Start a new one for the next step and for the final review.
- At most 2 rounds per review: findings, then a check of the fixes. Count them in `reviewRounds`, and set it to 0 for the next review. Show remaining disagreements to the developer.

## Approved tests

- Never change, delete or disable an approved test, by any tool, without stating why and getting approval. This also applies to tests of earlier steps.
- After the approval: `STATE except <file> <reason>`, make the change, run the tests, then `STATE protect <file>`. The exception applies only to the named file.
- Adding tests is allowed. While the files are protected, put extra tests into a new file.
- If the hook reports a file changed by a shell command, tell the developer. Then run `STATE restore <file>`, or ask for approval of the change.

## Git

Allowed: commands that only read, `git add`, and `git commit -m` after the developer approved this commit. Never push. Never use another git command, an alias or a script to get around this. A hook enforces it; if another command is needed, ask the developer to run it.

## Rules

- Never pass a gate without an explicit answer.
- If the spec proves wrong, stop, update it and get approval again.
- After 3 failed attempts to get a green build or green tests, stop and report what was tried.
- Report failed and skipped checks as such.
