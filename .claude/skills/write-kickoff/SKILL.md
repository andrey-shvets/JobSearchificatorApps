---
name: write-kickoff
description: Writes the kickoff prompt for a development iteration from a template, and archives the prompt of the finished one. Use only when the developer or the close-iteration skill asks for it.
argument-hint: "[goal] [file name]"
---

# Write a kickoff prompt

Goal and file name, if given: $ARGUMENTS

Respond in ISO 24495-1:2023 plain language.

The prompt says **what** the developer wants and why. **How** to build it is decided in the iteration, after its questions.

1. **Goal.** If it is not given, ask for it. You may name candidates from the backlog. Ask only when the goal, its reason or its limits are unclear. Never ask about the implementation.
2. **Archive.** Only if an iteration was just finished with a kickoff file: run `node "${CLAUDE_SKILL_DIR}/scripts/archive-kickoff.mjs" <repository> <kickoff file> <number>`, with the same number as its spec.
3. **Write** the file from [kickoff-template.md](references/kickoff-template.md), by default `kickoff-prompt.md` in `${CLAUDE_PROJECT_DIR}`. If the file exists, it belongs to an iteration that has not started: ask, and never overwrite it.
4. **Check** each statement about the code in the code, and that each named file exists.
5. **Show** the prompt. Name everything in it that the developer did not say, and ask for confirmation.

## Not allowed in the prompt

- Size, number or order of steps, or whether goals depend on each other, unless the developer said so.
- Open questions, suggested solutions and names for new code.
- Limits that the developer did not state or confirm.
- Source files to read. The agent finds them.
