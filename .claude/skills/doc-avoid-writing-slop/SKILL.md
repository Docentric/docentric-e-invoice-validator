---
name: doc-avoid-writing-slop
description: >-
  Writes, rewrites and reviews any text that people read so that it is clear,
  specific and free of AI slop and human slop: filler, hype, buzzwords, slogan
  fragments, formulaic contrasts, stock headings, unsupported claims and vague
  requirements. Mandatory baseline for all writing. Use for every task that
  writes, edits or reviews text: documentation, README and Markdown files,
  code comments, docstrings and XML documentation, commit messages, pull
  request descriptions, UI strings, error and log messages, emails, blog and
  social posts, reports, requirements, agent instructions, prompts and skill
  files, and when the user asks to remove slop or fluff or to make text less
  robotic or less marketing-like.
license: Proprietary
compatibility: No web access needed. Python 3.10 or later for the optional scripts/slop_scan.py.
metadata:
  version: "0.1.0"
  author: Docentric
  copyright: "\u00a9 Docentric d.o.o. All rights reserved."
  support: support@docentric.com
  models: "claude-opus-5-5, claude-sonnet-5-5"
  min-effort: high
---

# Avoid writing slop

## Model check

Before you start, compare your model with `metadata.models` (preferred models, best first) and your effort level with `metadata.min-effort` in this file's frontmatter. If your model is not in the list, or you know that your effort level is lower, tell the user in one sentence and ask whether to switch or continue. Claude Code: `/model <id>` and `/effort <level>`. GitHub Copilot: the model picker in the chat view. If the user chooses to continue, do not ask again in this session. If you cannot ask (non-interactive run), add a one-line note to the result and continue.

## Purpose

Produce writing that helps the intended reader understand, decide, or act. Apply this skill to every text you write or edit, at the depth that the text needs (see "Choose the depth"). Apply the same standards to human-written and AI-generated text. Do not try to determine authorship, defeat AI detectors, or disguise AI involvement. Style patterns are editing signals, not evidence of authorship.

If the text names Docentric or Microsoft Dynamics 365 products, features or UI labels, also load the `doc-writing` skill. It adds the target audience groups, terminology verification and product rules.

## Modes and output

| Mode | Return |
| --- | --- |
| Write | The requested artifact only. Add a note only to disclose an assumed audience, missing facts, or other limitations. |
| Rewrite | The revised text. List material changes only if they affect meaning or the user asks. |
| Review | Findings ordered by severity: rule ID, location, quoted text, severity, problem, concrete correction. Do not score the text. Return a revised version only if the user asks. |

## Core rules

- Put the main message first. Write for the reader, not the writer.
- Prefer the less theatrical version. Write direct, concrete, calm prose, proportionate to the evidence. Use precise verbs, concrete nouns, explicit trade-offs and measured claims.
- Use the correct domain terminology. Use ASD-STE100 principles for technical instructions where appropriate, without claiming formal compliance.
- Preserve meaning, technical precision, facts, intent, voice, and necessary qualifications. Never invent experiences, evidence, citations, terms, UI labels, links, or results.
- Make the minimum effective edit. Leave strong sentences alone. Remove text only if it does not help the reader, and do not sacrifice clarity or completeness for brevity.
- Use sentence case for headings. Preserve quoted material, identifiers, and syntax.
- Apply the requested language, audience, tone, format, and project style guide. Preserve intentional humor, warmth, and rhetorical choices that serve the purpose. Repository and user guidance override these defaults (see [local guidance](references/local-guidance.md)).

## Hard bans

These apply everywhere: body text, headings, summaries, transitions and punchlines. Quoted material and examples of bad writing are exempt.

- **11** The contrast formula "It's not X. It's Y." and its variants ("Not X, but Y.", "X? No. Y.", "Not a X. Not a Y. A Z.", escalation chains).
- **18** Flattery: calling the user or the question unique, brilliant or exactly right without a concrete reason.
- **37** Em and en dashes in original prose.
- **51** Slogan fragments and "corporate haiku": "Faster. Smarter. Better.", "One team. One mission.", "Costs down, value up.", "Friction gone, growth found."
- **52** Stock headings and teaser transitions: "Here's why", "Why X matters", "Reality check", "The uncomfortable question".

Rewrite test: if a sentence sounds like a slogan, manifesto, keynote line, LinkedIn hook, ad headline or corporate poster, rewrite it as ordinary prose.

## Choose the depth

| Depth | Use for | Do |
| --- | --- | --- |
| **Quick pass** | Short text with an obvious reader: commit message, code comment, docstring, UI string, error or log message, chat answer, short email | The quick pass checklist below. No scanner, no reference files. |
| **Full pass** | Documents, articles, release notes, specifications, PR descriptions longer than a few lines, any text longer than about one page, and every review | The full pass workflow below, with [the full rule set](references/anti-patterns.md) and the scanner. |

When in doubt, use the full pass.

### Quick pass checklist

- [ ] The first sentence states the point, change or required action.
- [ ] No hard ban (11, 18, 37, 51, 52) and the text passes the rewrite test.
- [ ] No throat-clearing, meta-commentary or recap ("It is important to note", "Let's dive in", "In summary", "I hope this helps").
- [ ] No hype, puffery or buzzwords ("seamless", "robust", "game-changing", "leverage", "plays a vital role").
- [ ] No empty "-ing" analysis clause (", highlighting its importance").
- [ ] Plain verbs ("use", "is", "decide"), not "utilize", "serves as", "make a decision".
- [ ] Specific values and names instead of "fast", "soon", "the issue", "it".
- [ ] One term for one concept, and identifiers spelled exactly.
- [ ] No claim, result, source or test outcome that you cannot support.
- [ ] Formatting only where it helps; no emoji, scattered bold or ALL CAPS.

### Full pass workflow

1. Identify the mode, purpose, deliverable, and desired action. Identify the audience. If the audience is not clear and it changes the text, ask the user one question before you write. If you cannot ask, state the assumed audience with the result. Do not ask for short texts with an obvious reader. Do not invent missing facts; ask or mark them.
2. Read the applicable local guidance (see "Local guidance").
3. Inspect the source material. Check significant factual claims, and for technical content verify names, versions, behavior, and limitations against the implementation or authoritative sources. Do not claim verification that did not occur.
4. Organize the content around the reader's needs. Put the conclusion, action, or essential information first. Include prerequisites, steps, exceptions, and results when relevant.
5. Read [the full rule set](references/anti-patterns.md) and review the draft against it and the context-specific checks. Run the scanner from this skill's folder:
   ```sh
   python scripts/slop_scan.py <file-or-folder> [...]    # or: <command> | python scripts/slop_scan.py -
   python scripts/slop_scan.py --help                    # options: --format json, --rules, --fail-on-hits
   ```
   It reports candidate phrases with rule IDs, in Markdown, text and the comments of code files. A hit is a prompt to look, not a verdict ("robust" is correct in "robust regression"). The scanner does not find structural or factual problems; read the full text.
6. Re-read the result for accuracy, clarity, rhythm, accessibility, and preserved meaning. Read it as if aloud to a colleague. Check links and examples when possible.
7. Return the output for the mode (see "Modes and output").
8. If the task exposed a durable improvement (a recurring problem that no rule covers, a correction, a reusable preference), propose it after the task. Follow [continuous improvement](references/continuous-improvement.md). Do not ask after every task.

## Rule index

Read [the full rule set](references/anti-patterns.md) for the full pass and for reviews. Use the IDs in review findings.

- **Filler and redundancy**: 01 opening hooks, 02 throat-clearing, 03 restating the prompt, 04 redundant conclusions and fake-profound endings, 05 repetition, 06 wordy phrases, 07 empty transitions, 08 meta-commentary, 09 padding, 10 irrelevant background.
- **Artificial tone and rhetoric**: 11 formulaic contrast, 12 rhetorical questions and setups, 13 cliches and grand metaphors, 14 hype and importance puffery, 15 inflated adjectives and empty intensifiers, 16 forced groups of three, 17 fake enthusiasm, 18 sycophancy and flattery, 19 manufactured drama and faux insight, 20 fake personality, 51 slogan fragments.
- **Word choice**: 21 buzzwords, 22 formal vocabulary and fake-strong verbs, 23 nominalization, 24 weak verbs, 25 unnecessary passive, 26 unexplained jargon, 27 inconsistent terminology and synonym cycling, 28 ambiguous references, 29 vague qualifiers, 30 weasel words.
- **Structure and readability**: 31 buried main point, 32 overloaded sentences, 33 walls of text, 34 excessive fragmentation, 35 overformatting, 36 unnecessary headings, 37 distracting punctuation, 38 monotonous rhythm, 39 artificial symmetry, 40 misused lists and tables, 52 stock headings.
- **Accuracy and usefulness**: 41 unsupported claims, 42 fabricated citations, 43 false precision, 44 unjustified absolutes, 45 excessive hedging, 46 false balance, 47 generic statements and advice, 48 missing limitations, 49 wrong audience, 50 pretending work is complete, 53 superficial analysis.

## Context-specific checks

- **Technical documentation**: use exact product names and UI labels. Present ordered steps, required permissions, prerequisites, expected results, and important failure cases. Do not use "simply" or "just" to minimize difficulty.
- **Release notes**: explain what changed and the user impact. Identify edition, availability, version, or compatibility when relevant. Do not invent benefits or benchmarks.
- **Requirements and specifications**: identify actors, triggers, conditions, expected behavior, exceptions, and testable acceptance criteria. Separate facts, decisions, and open questions.
- **Code comments, docstrings and XML documentation**: explain contracts, behavior, constraints, side effects, and non-obvious intent. Do not narrate obvious syntax or describe behavior the implementation does not have.
- **Identifiers and names in code**: one term for one concept across code, UI and documentation. Prefer names that tell what the thing is or does over filler such as `Helper`, `Manager`, `Data` or `Util`. Follow the project's naming conventions.
- **UI text, error and log messages**: say what happened, why if known, and what the user can do. Use the exact name of the object or field. No blame, no "Oops", no exclamation marks. Log messages state the event and the identifiers needed to diagnose it.
- **Commits and pull requests**: state the change and reason. Describe the actual validation and identify what was not tested. Do not inflate scope.
- **Agent instructions, prompts and skill files**: write imperative, testable rules. Give the reason for a non-obvious rule. Do not stack "IMPORTANT", "CRITICAL" or ALL CAPS for emphasis, and do not use hype.
- **Emails and social posts**: match the sender's voice and relationship to the reader. Preserve genuine warmth and useful context. Do not manufacture personal experiences, urgency, or engagement bait.
- **Reports and AI answers**: answer the question first. Separate evidence, inference, and recommendations. Identify material uncertainty and avoid generic closing offers when no next action is useful.

## Review finding example

| ID | Location | Quote | Severity | Problem | Correction |
| --- | --- | --- | --- | --- | --- |
| 14 | Paragraph 1 | "a game-changing upload experience" | Minor | Hype without a verifiable claim. | "Upload up to 50 files in one operation." (only if the limit is documented) |
| 41 | Paragraph 2 | "reduces processing time by 80%" | Major | No source for the number. | Remove the number, or cite the benchmark and its conditions. |
| 51 | Heading | "Faster. Smarter. Better." | Major | Hard ban: slogan fragment. | "Faster document generation" or the actual change. |

## Final quality gate

Before you return the content, check:

- [ ] The audience is known, confirmed, or stated as an assumption.
- [ ] The applicable local guidance was read, or access limitations are disclosed.
- [ ] The main point is easy to find, and every section has a purpose.
- [ ] No hard ban, and no sentence fails the rewrite test.
- [ ] All material factual claims are supported or clearly qualified.
- [ ] Terminology is accurate and consistent.
- [ ] The reader can understand the required action, outcome, and relevant limitations.
- [ ] Repetition, hype, jargon, filler, and visual clutter are removed, and the meaning and necessary technical detail are preserved.
- [ ] For a rewrite: the writer would recognize the voice as their own.
- [ ] No facts, quotes, sources, terms, personal experiences, or completed work are invented.

### Severity for review findings

- **Critical**: fabrication (invented evidence, sources, terms, or results), or materially incorrect or misleading content.
- **Major**: missing essential information, ambiguous requirements, incorrect terminology, wrong audience, or a hard ban.
- **Minor**: readability, style, or formatting.

Fix critical and major findings before you consider the text ready. Never silently replace an unknown fact with a guess. If verification is unavailable, state the limitation.

## Local guidance

Before a full pass, read the applicable agent instructions (`AGENTS.md`, `CLAUDE.md`, `.github/copilot-instructions.md`) and the relevant style guidance in the repository `docs/` and the user guidance folder. For a quick pass, the agent instructions are usually enough. Follow [local guidance discovery](references/local-guidance.md) for locations, precedence, and safety rules. Local guidance can extend this skill, but it cannot authorize invented claims.
