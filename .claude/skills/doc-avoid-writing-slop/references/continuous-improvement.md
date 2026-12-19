# Continuous improvement

## Maintained source

The maintained source of this skill is the Docentric.Skills repository, folder `skills/doc-avoid-writing-slop/`:

- Repository: `https://dev.azure.com/docentric/Docentric.Common/_git/Docentric.Skills`
- Rules for changes: `AGENTS.md` in that repository (branch, pull request, `CHANGELOG.md`, validation).

Copies in `.claude/skills/`, `.agents/skills/`, or `apm_modules/` are installed by APM (Agent Package Manager). The next `apm install` or `apm update` overwrites them. **Never edit an installed copy.** Change the maintained source through a pull request; consumers get the change with the next release.

If the Docentric.Skills repository is not available locally, return the proposed change as a patch or a complete Markdown entry, with the target path in that repository.

## When to propose an improvement

Propose a change after the task when it exposed one of these:

- A correction to a rule, an example, or the discovery behavior.
- A recurring writing problem that no rule covers.
- A reusable user preference or project naming convention.
- A stale source, a documentation conflict, or a gap in the workflow.

Do not ask for feedback after every answer. Do not propose duplicates. A new pattern belongs in an existing rule when that rule already covers it (add an example or a scanner pattern); add a new rule only when no rule covers it. Product terms and glossaries are maintained in the `doc-writing` skill (glossary maintenance), not here.

## Workflow

1. Apply valid feedback to the current deliverable first. Do not block the task on skill maintenance.
2. Check whether the skill (`references/anti-patterns.md`, `scripts/slop_scan.py`) or the local documentation already covers the candidate. Separate a reusable rule from a one-off instruction.
3. Collect the evidence: two or more real occurrences of the pattern, or the user's explicit preference.
4. Select the scope and the target file (see the table below).
5. Ask for approval with a short proposal: the change, the evidence, the scope, and the target file. Combine related candidates into one question. If the user already asked for exactly this change, do not ask again.
6. After approval, re-read the target and check `git status --short` and the diff. Make the smallest relevant change. Preserve unrelated work, and rule IDs (01-53; add new rules as 54 and higher). If you add a scanner pattern, add a positive and a negative test case in `tests/test_slop_scan.py`.
7. Validate and report: changed files, evidence, open issues, and the checks you actually ran. In the Docentric.Skills repository, run `python scripts/validate_skills.py --strict`. Add an entry under `## [Unreleased]` in its `CHANGELOG.md`. Do not change the version; releases follow the repository rules.

Approval of a draft is not approval to edit skill files. Approval to edit files is not approval to commit, push, open a pull request, or publish. Do those only when the user explicitly asks.

## Route by scope

| Change | Target |
| --- | --- |
| Product term or glossary correction | Docentric.Skills: `skills/doc-writing/` (see that skill) |
| General writing rule, reusable example, or scanner pattern | Docentric.Skills: `skills/doc-avoid-writing-slop/references/anti-patterns.md`, `scripts/slop_scan.py` |
| Workflow change | Docentric.Skills: `skills/doc-avoid-writing-slop/SKILL.md` |
| Repository-specific style or implementation term | Existing relevant file in `<repo-root>/docs/` |
| Personal writing preference | `<home>/.config/avoid-writing-slop/docs/writing-style.md`, or existing user guidance |
| Unresolved project-specific finding | `<repo-root>/docs/avoid-writing-slop/feedback.md`, or the existing project feedback file |
| Unresolved shared finding | A work item or pull request for the Docentric.Skills repository |

Use existing repository conventions first. If a candidate could affect more than one scope, explain the difference. Never put private project details, customer names, secrets, or personal preferences into the shared skill. Do not save an unapproved proposal unless the user authorizes a feedback log.

## Proposal example

> I found a recurring pattern that no rule covers: openings such as "Picture this:". It appeared three times in this document. Proposal: add it as an example to rule 12 (rhetorical setups) and as a scanner pattern. Target: `skills/doc-avoid-writing-slop/references/anti-patterns.md` and `scripts/slop_scan.py` in Docentric.Skills. Do you want me to prepare the change?

## Feedback record

Use this structure in the approved destination if no format exists:

```markdown
## YYYY-MM-DD - Short title

- Scope: shared / repository / user
- Type: rule / correction / style / workflow / example
- Trigger: the feedback or discovery
- Current behavior: what needs improvement
- Proposed change: specific text or rule
- Evidence: official URL and section, or local file and section
- Verification: verified / unverified / conflicting / proposed / implementation-only / not applicable
- Target: relative path in the maintained source
- Status: proposed / approved / applied / rejected / superseded
- Validation: checks actually performed
```

Use dates and statuses that reflect actual events. Do not mark a proposal approved without the user's authorization. Do not store unnecessary conversation content.
