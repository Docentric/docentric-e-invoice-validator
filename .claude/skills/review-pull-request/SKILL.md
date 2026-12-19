---
name: review-pull-request
description: Review an existing GitHub pull request by number using the Code Review checklist and report findings without submitting a review. For local changes use review-implementation.
argument-hint: "[PR number]"
---
Review the pull request given as the argument (ask for the number if missing) using the GitHub MCP tools (details, diff, files, check runs, existing review comments).

Apply the "Code Review" checklist in `.github/copilot-instructions.md`. Review new or changed text (comments, XML documentation, documents, UI strings, error and log messages, PR title and description) with the `doc-avoid-writing-slop` skill in review mode and use its rule IDs.

Output:
1. Short summary of the change.
2. Findings grouped as Blocking / Suggestions / Nits, each with file, line and a concrete fix.
3. CI status and missing tests/docs.
4. Recommendation: approve, comment or request changes.

Do not submit the review unless asked.
