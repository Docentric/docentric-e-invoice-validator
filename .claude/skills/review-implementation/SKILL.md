---
name: review-implementation
description: Review local uncommitted and unpushed changes against the Code Review checklist before a pull request exists. For an existing pull request use review-pull-request.
---
Review the uncommitted and unpushed changes on the current branch (diff against `main`).

1. Apply the Code Review checklist in `.github/copilot-instructions.md`. Review new or changed text (comments, XML documentation, documents, UI strings, error and log messages) with the `doc-avoid-writing-slop` skill in review mode and use its rule IDs.
2. Run the build and tests; report failures.
3. Report only actionable findings ordered by severity (security/correctness > contracts > tests > style), with a concrete fix for each.
4. Fix findings the user approves.

Do not commit, push or open a PR.
