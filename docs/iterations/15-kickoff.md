# Kickoff prompt: design cleanup, clipboard message, logging, mock Evaluator

## Goal
- First: `design.md` is cleaned up. It has grown to about 2,500 words.
- The user sees a message when the browser refuses `Copy link` access to the clipboard.
- The apps have a minimal logging integration: the dependencies, and a couple of log messages, for example that something started.
- A minimal Evaluator exists: a new project that reads the database, runs the CV or other context with the job description against a mock evaluator, and updates the database with a fake evaluation. The user sees this evaluation in the UI.

## Read
- `design.md`: the document to clean up. "Evaluator" holds the decisions for the Evaluator, "Deferred" the backlog items about logs and `Copy link`.
- `JobSearchificatorApps/docs/plan-2-evaluator-ui.md`, "Evaluator": the planned full version, of which this is a first part.
- `JobSearchificatorApps/docs/GLOSSARY.md`: the project's terms.

## Current state
- `Copy link` does not handle a refused clipboard; nothing visible happens.
- The Collector and the API already write a few messages with `ILogger`. No separate logging library is referenced.
- There is no Evaluator project. The `evaluation` table exists, and the API and the UI already show evaluations. No code outside the tests saves one.

## Not in this iteration
- Calls to a real model.
- The full log strategy.

## When done
- The backlog in `design.md` no longer contains the item about `Copy link`, and the item about logs names only what is left.
