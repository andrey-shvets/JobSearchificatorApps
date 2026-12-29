---
name: close-iteration
description: Closes a finished development iteration - checks, documents, rules that can become code, saved spec, changelog and the next kickoff prompt.
argument-hint: "[goal of the next iteration]"
disable-model-invocation: true
---

# Close an iteration

Goal of the next iteration, if given: $ARGUMENTS

Respond in ISO 24495-1:2023 plain language.

**GATE** means: show the result, stop, and wait for an explicit answer. The section "Git" and the rules for approved tests in [start-iteration](../start-iteration/SKILL.md) apply here too.

State script, called `STATE` below: `node "${CLAUDE_SKILL_DIR}/../start-iteration/scripts/iteration.mjs" "${CLAUDE_PROJECT_DIR}"`. Its commands are in [state-format.md](../start-iteration/references/state-format.md).

1. **Start.** Read `${CLAUDE_PROJECT_DIR}/.claude/iteration/state.json`. If it is missing, or a step is not approved, say so and stop. If only stages 16 to 18 of start-iteration are missing, run them first. Run `STATE stage closing`. Read the repository's instruction file.
2. **Checks.** Run `STATE checks` and `STATE verify`. The closing needs a passed build, the full test suite, the mutation tests of the changed code, and the checks that the instruction file requires. Run a check only if it never passed in this iteration, or if a file that can change its result has changed since. Text documents do not count, unless a check reads them. Report which checks you ran, and which you did not repeat and why. If a check fails, stop.
3. **Documents.** Run `STATE diff iteration`. Compare the documents that describe the changed parts with the code. List each statement that is no longer true, with a correction. Planned features are not errors. **GATE** Then apply the approved corrections.
4. **Text to code.** Reliable code is better than instructions for an agent.
   1. Look for:
      - actions that you repeated by hand or by similar commands in this iteration;
      - rules in instruction files, skills or documents that were broken, repeated by the developer, or checked by hand.
   2. For each one, propose the strongest replacement that fits: a type, an analyzer or lint rule, a test, or a script. Name the text it makes unnecessary, and the cost. Describe each proposal with the real case from this iteration, in two sentences. Leave out what happened once and did no harm, and what needs judgment. "Nothing found" is a valid result.
   3. **GATE** Create only what is approved. Prove that each new check fails on a violation. A new `iteration-reviewer` checks new hooks, scripts and tests. Then remove the text it replaces, and repeat the checks of stage 2 that this affects.

   An audit of the whole repository is not part of the closing.
5. **Spec.** `<number>` is the iteration number that the changelog uses, otherwise the next free one in `docs/iterations/`. Run `STATE save-spec <number>`. The spec must be the last approved version, with all approved changes.
6. **Duties.** Do what the instruction file requires at the end of an iteration. If the repository has a changelog, the entry contains the goal, decisions with reasons, deviations from the spec, check results, known gaps with the mutants that survived, and a link to the spec. Mark what you cannot confirm; do not guess.
7. **Next kickoff prompt.** Run the skill `write-kickoff`. The finished kickoff prompt is in `kickoff` in the state.
8. **Approval.** Show the documents. **GATE** Suggest one or more commit messages, and commit only what the developer approves.
9. **End.** Run `STATE finish`. Report what was written, what was checked, and what is open. `/start-iteration` in a new session starts the next iteration.
