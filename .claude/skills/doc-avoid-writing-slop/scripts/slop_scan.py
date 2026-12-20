#!/usr/bin/env python3
"""Find candidate slop phrases in text, with the rule ID from references/anti-patterns.md.

Usage:
    python scripts/slop_scan.py PATH [PATH ...] [options]
    <command> | python scripts/slop_scan.py - [options]

PATH is a file or a folder. Folders are searched recursively for .md, .txt
and .rst files (add --include-code to also search code files). In code files
(.py, .cs, .xpp, .ts, .js, .ps1) only comments and Python docstrings are
scanned.

Options:
    --format text|json   output format (default: text)
    --rules 14,15,51     report only these rule IDs
    --include-code       also search code files in folders
    --skip-quotes        skip text in double quotes (quoted material is exempt
                         from the rules; use it for text that quotes examples)
    --fail-on-hits       exit code 1 when there is at least one hit

Skipped: YAML frontmatter, fenced code blocks, inline code, HTML comments,
URLs and link targets. Suppress a hit with "slop-scan: ignore" on the line,
"slop-scan: ignore-next-line" on the line before it, or skip a file with
"slop-scan: ignore-file" in its first five lines.

A hit is a prompt to look at the text, not a verdict. The scanner finds only
word-level signals. It does not find structural, factual or terminology
problems. Exit code: 0 (advisory), 1 with --fail-on-hits and hits, 2 for
usage errors. Standard library only.
"""

from __future__ import annotations

import argparse
import json
import re
import sys
from dataclasses import asdict, dataclass
from pathlib import Path

I, M = re.IGNORECASE, re.MULTILINE
SENTENCE_START = r"(?:^|(?<=[.!?]\s)|(?<=^\#\s)|(?<=^\#\#\s)|(?<=^\#\#\#\s))"

# (rule ID, regex, hint[, flags]). Rule IDs match references/anti-patterns.md.
# "TD" = context-specific check for technical documentation. Default flags: IGNORECASE | MULTILINE.
RULES: list[tuple] = [
    ("01", r"\bin today's\b|\bin (?:the|an|this) (?:ever[- ]evolving|ever[- ]changing|rapidly evolving|fast[- ]paced|digital) (?:world|landscape|age|era)\b"
           r"|\bin the age of\b|\bwhether you're an? [^,.;]{1,30} or\b",
     "generic opening hook; start with the subject"),
    ("02", r"\bit(?: is|'s) (?:important|worth|crucial|essential) (?:to note|noting|to mention|to remember) that\b|\bit should be noted that\b|\bneedless to say\b"
           r"|\bhere's the thing\b|\blet me be clear\b|\bI'll be honest\b|\bthe (?:uncomfortable |hard |simple )?truth is\b|\bthe reality is\b",
     "throat-clearing; state the fact"),
    ("04", SENTENCE_START + r"(?:in conclusion|in summary|to sum up|to summarize|overall|all in all|ultimately),",
     "recap; end with a decision, action or synthesis, or omit"),
    ("06", r"\bin order to\b|\bdue to the fact that\b|\bat this point in time\b|\bfor the purpose of\b|\bin the event that\b|\bwith regard to\b|\bhas the ability to\b"
           r"|\bwhen it comes to\b|\bin terms of\b|\bgoing forward\b|\bat its core\b",
     "wordy phrase; use the short form or delete"),
    ("07", SENTENCE_START + r"(?:furthermore|moreover|additionally),",
     "decorative transition; remove if the relation is clear"),
    ("08", r"\blet's (?:dive|delve|explore|take a (?:closer )?look)\b|\bhere(?: is|'s) (?:a|an) (?:comprehensive|complete|detailed|quick) (?:overview|guide|breakdown|look)\b"
           r"|\bin this (?:article|post|guide|blog),? (?:we|I) (?:will|'ll)\b|\bI hope this helps\b|\blet me know if you (?:have any|need)\b|\bfeel free to\b"
           r"|\bthe key (?:point|takeaway|insight) (?:is|here)\b|\bas you can see\b|\bthis distinction matters\b|\bI'd be happy to\b|\bcertainly!",
     "meta-commentary or generic closing offer; give the content"),
    ("11", r"\b(?:it|this|that)(?: is|'s) not (?:just |only |merely |simply )?[^.;:!?]{1,50}[,;.\-]\s*(?:it|this|that)(?: is|'s)\b"
           r"|\b(?:it|this|that) isn't (?:just |only |merely )?[^.;:!?]{1,50}[,;.]\s*(?:it|this|that)(?: is|'s)\b"
           r"|\bnot (?:just|only|merely) [^.;:!?]{1,40}, but\b|" + SENTENCE_START + r"not [^.;:!?]{1,40}, but\b"
           r"|\bgoes beyond [^.;:!?]{1,40}\.\s*(?:it|this|that) is\b|\?\s+no\.\s|" + SENTENCE_START + r"not an? [^.!?]{1,30}\.\s+not an? [^.!?]{1,30}\.",
     "formulaic contrast (hard ban); state the thing directly"),
    ("12", r"\bbut what does (?:this|that|it) mean\b|\bwhy does (?:this|it|that) matter\?|\bso,? what(?:'s| is) the catch\?|\bwhat if I told you\b|\bthink about it:|\bplot twist:",
     "rhetorical question or setup; state the consequence"),
    ("13", r"\bmove the needle\b|\bunlock(?:s|ing)? (?:the |your |its )?(?:full )?potential\b|\bnavigat(?:e|ing) the (?:complex |ever[- ]changing )?(?:landscape|waters|journey)\b"
           r"|\bparadigm shift\b|\blow[- ]hanging fruit\b|\bat the end of the day\b|\btapestry\b|\bdelv(?:e|es|ing)\b|\bembark(?:s|ing)? on\b|\brealms?\b"
           r"|\btake (?:it|things) to the next level\b|\bdouble[- ]edged sword\b|\bbeacon\b|\bever[- ]evolving\b(?! (?:world|landscape|age|era))|\bin the world of\b"
           r"|\bunleash(?:es|ed|ing)?\b|\bunlock(?:s|ing)? the future\b|\btransform(?:s|ing)? the paradigm\b",
     "cliche or grand metaphor; name the specific action or outcome"),
    ("14", r"\brevolutionary\b|\bgame[- ]chang(?:ing|er)\b|\bcutting[- ]edge\b|\bstate[- ]of[- ]the[- ]art\b|\bbest[- ]in[- ]class\b|\bworld[- ]class\b|\bnext[- ]gen(?:eration)?\b"
           r"|\bgroundbreaking\b|\bunparalleled\b|\bindustry[- ]leading\b|\bthis changes everything\b|\bthis is the moment\b|\bthis is huge\b"
           r"|\b(?:stands? as )?a testament to\b|\bmarks? a pivotal\b|\bpivotal (?:moment|role)\b|\bplays? an? (?:vital|crucial|key|pivotal|critical) role\b"
           r"|\bsolidif(?:y|ies|ied) (?:its|their) position\b|\bunderscores? (?:its|the) (?:significance|importance)\b",
     "hype or importance puffery; state a verifiable capability or the fact"),
    ("15", r"\bseamless(?:ly)?\b|\brobust\b|\bincredibly\b|\bremarkably\b|\beffortless(?:ly)?\b|\bsuper (?:easy|simple|fast)\b|\bblazing(?:ly)? fast\b"
           r"|\bmultifaceted\b|\bmeticulous(?:ly)?\b|\bintricate\b|\bparamount\b|\btransformative\b"
           r"|\bliterally\b|\bhonestly\b|\btruly\b|\bfundamentally\b|\bimportantly\b|\bcrucially\b|\binherently\b|\binevitably\b",
     "inflated adjective or empty intensifier; give the behavior, or delete if it adds nothing"),
    ("17", r"!{2,}|\b(?:thrilled|excited|delighted) to (?:announce|introduce|share)\b",
     "fake enthusiasm; remove scripted excitement"),
    ("18", r"\b(?:great|brilliant|excellent|fantastic) (?:question|point|idea)\b|\bwhat a (?:great|brilliant) question\b|\byou're (?:absolutely|completely) right\b"
           r"|\byou've just asked the big question\b|\byou're thinking about (?:this|it) exactly the right way\b",
     "sycophancy or flattery; give the useful response"),
    ("19", r"\b(?:this is |here's )where (?:things|it) gets? (?:really )?interesting\b|\bhere's the (?:kicker|twist)\b|\bbuckle up\b|\bspoiler alert\b"
           r"|\bwhat most people (?:get wrong|miss|don't (?:know|realize))\b|\bhere's what nobody tells you\b|\bthe part (?:everyone|most people) (?:misses|miss|skips?)\b"
           r"|\bthis is the part most people skip\b",
     "manufactured drama or faux insight; state the finding"),
    ("21", r"\bleverag(?:e|es|ed|ing)\b|\bsynerg(?:y|ies|istic)\b|\bempower(?:s|ed|ing)?\b|\bholistic\b|\bstreamlin(?:e|es|ed|ing)\b|\bactionable insights?\b"
           r"|\bvalue[- ]add(?:ed)?\b|\bcircle back\b|\bmission[- ]critical\b|\bfoster(?:s|ed|ing)?\b|\bharness(?:es|ed|ing)?\b|\belevat(?:e|es|ed|ing)\b|\bsupercharg(?:e|es|ed|ing)\b",
     "corporate buzzword; name the actual activity"),
    ("22", r"\butiliz(?:e|es|ed|ing|ation)\b|\bcommenc(?:e|es|ed|ing)\b|\bfacilitat(?:e|es|ed|ing)\b|\bendeavou?r\b|\bascertain\b|\bprior to\b"
           r"|\bserves? as (?:a|an|the)\b|\bstands? as (?:a|an|the)\b(?! testament)|\bboasts?\b",
     "formal word or fake-strong verb; prefer the plain one (use, start, help, is, has)"),
    ("23", r"\b(?:perform|conduct|carry out) (?:an? |the )?(?:evaluation|analysis|review|investigation|installation|configuration|assessment) of\b|\bmake a decision\b"
           r"|\bprovide assistance\b|\bgive consideration to\b",
     "nominalization; use the verb"),
    ("29", r"\b(?:very|really|quite|extremely) (?:fast|easy|simple|large|small|soon)\b|\bin the near future\b|\ba wide (?:range|array|variety) of\b",
     "vague qualifier; give values, conditions or the actual items"),
    ("30", r"\bit (?:was|has been) decided\b|\bsome (?:people )?(?:say|argue|believe)\b|\bstudies (?:show|suggest)\b|\bexperts (?:say|agree)\b"
           r"|\bwidely regarded as\b|\bindustry reports suggest\b|\bmany (?:argue|believe)\b",
     "weasel words; name the decision-maker or source"),
    ("35", r"\b[A-Z]{4,}(?:\s+[A-Z]{4,})+\b",
     "ALL CAPS for emphasis; use plain words", M),
    ("35", r"^\#{1,6}\s.*[\U0001F300-\U0001FAFF☀-➿]",
     "emoji in a heading; remove it", M),
    ("37", r"[—–]",
     "em or en dash in prose (hard ban); use a period, comma, colon, parentheses or hyphen"),
    ("44", r"\bnever fails?\b|\balways works\b|\bguarantee(?:d|s)?\b|\b100 ?%(?! of)\b|\bzero (?:risk|downtime|errors)\b|\brest assured\b",
     "absolute claim; give evidence and scope"),
    ("45", r"\bmight possibly\b|\bcould potentially\b|\bmay potentially\b|\bit (?:may|might) be worth considering\b|\bperhaps it might\b",
     "stacked hedging; state it directly with the real uncertainty"),
    ("47", r"\b(?:follow|use|apply) (?:industry |the )?best practices\b",
     "generic advice; give the actual steps or criteria"),
    ("51", r"(?:^|(?<=[.!?]\s))(?:[A-Z][a-z]+\.\s+){2,}[A-Z][a-z]+\."
           r"|\bOne [a-z]+\.\s+One [a-z]+\."
           r"|\b[A-Z]?[a-z]+ (?:down|out|gone|removed|reduced|cut), [a-z]+ (?:up|in|found|gained|unlocked|restored)[.!]"
           r"|\bThat's it\. That's the whole thing\b|\.\s+And [a-z]+\.\s+And [a-z]+\.",
     "slogan fragment or corporate haiku (hard ban); write a normal sentence", M),
    ("52", r"^\#{1,6}\s*(?:here(?:'s| is) why|why .{1,40} matters|reality check|the uncomfortable (?:question|truth)|the bottom line)\b"
           r"|\bhere(?:'s| is) why\b",
     "stock heading or teaser transition (hard ban); name the actual topic"),
    ("53", r",\s(?:highlighting|underscoring|reflecting|showcasing|emphasizing|emphasising|signaling|signalling|demonstrating|illustrating|cementing|solidifying)"
           r"\s(?:the|its|their|our|a|an|how|that|his|her|this)\b",
     "superficial analysis clause; state the fact or the actual cause"),
    ("TD", r"\b(?:simply|just) (?:click|select|run|add|open|enter|type|use|install|configure|set)\b",
     "'simply'/'just' minimizes difficulty in instructions"),
]

COMPILED = [(r[0], re.compile(r[1], r[3] if len(r) > 3 else I | M), r[2]) for r in RULES]

TEXT_EXTS = {".md", ".markdown", ".txt", ".rst"}
HASH_EXTS = {".py", ".ps1", ".psm1"}
C_EXTS = {".cs", ".xpp", ".ts", ".js", ".tsx", ".jsx"}
CODE_EXTS = HASH_EXTS | C_EXTS
SKIP_DIRS = {"node_modules", "dist", "apm_modules", "__pycache__", "bin", "obj"}

FENCE_RE = re.compile(r"^\s*(```|~~~)")
INLINE_CODE_RE = re.compile(r"`[^`]*`")
URL_RE = re.compile(r"\bhttps?://\S+|\]\([^)]*\)|^\s*\[[^\]]+\]:\s*\S+")
QUOTE_RE = re.compile(r"\"[^\"\n]*\"|“[^”\n]*”")
IGNORE_LINE = "slop-scan: ignore"
IGNORE_NEXT = "slop-scan: ignore-next-line"
IGNORE_FILE = "slop-scan: ignore-file"


@dataclass
class Hit:
    file: str
    line: int
    column: int
    rule: str
    match: str
    hint: str


def _blank(s: str) -> str:
    return " " * len(s)


def _mask(pattern: re.Pattern, text: str) -> str:
    return pattern.sub(lambda m: _blank(m.group(0)), text)


def prose_lines_markdown(lines: list[str]) -> list[str]:
    """Return the lines with non-prose parts replaced by spaces (columns are kept)."""
    out: list[str] = []
    in_fence = in_comment = False
    in_front = bool(lines) and lines[0].strip() == "---"
    for i, line in enumerate(lines):
        if in_front:
            out.append("")
            if i > 0 and line.strip() in ("---", "..."):
                in_front = False
            continue
        if FENCE_RE.match(line):
            in_fence = not in_fence
            out.append("")
            continue
        if in_fence:
            out.append("")
            continue
        buf, pos = [], 0
        while pos < len(line):
            if in_comment:
                end = line.find("-->", pos)
                stop = len(line) if end < 0 else end + 3
                buf.append(_blank(line[pos:stop]))
                in_comment, pos = end < 0, stop
            else:
                start = line.find("<!--", pos)
                stop = len(line) if start < 0 else start
                buf.append(line[pos:stop])
                pos = stop
                if start >= 0:
                    in_comment = True
        out.append("".join(buf))
    return out


def prose_lines_code(lines: list[str], ext: str) -> list[str]:
    """Return only comments (and Python docstrings); other characters become spaces."""
    out: list[str] = []
    block_end: str | None = None  # end marker of an open block comment or docstring
    for line in lines:
        buf = [" "] * len(line)
        pos, quote = 0, ""
        while pos < len(line):
            if block_end:
                end = line.find(block_end, pos)
                stop = len(line) if end < 0 else end
                buf[pos:stop] = line[pos:stop]
                pos = stop if end < 0 else end + len(block_end)
                if end >= 0:
                    block_end = None
                continue
            ch = line[pos]
            if quote:
                if ch == "\\":
                    pos += 2
                    continue
                if ch == quote:
                    quote = ""
                pos += 1
                continue
            two, three = line[pos:pos + 2], line[pos:pos + 3]
            if ext == ".py" and three in ('"""', "'''"):
                block_end, pos = three, pos + 3
            elif ext in (".ps1", ".psm1") and two == "<#":
                block_end, pos = "#>", pos + 2
            elif ext in C_EXTS and two == "/*":
                block_end, pos = "*/", pos + 2
            elif (ext in HASH_EXTS and ch == "#") or (ext in C_EXTS and two == "//"):
                buf[pos:] = line[pos:]
                break
            elif ch in "\"'":
                quote, pos = ch, pos + 1
            else:
                pos += 1
        out.append("".join(buf))
    return out


def scan(text: str, source: str, ext: str = ".md", rules: set[str] | None = None,
         skip_quotes: bool = False) -> list[Hit]:
    lines = text.splitlines()
    if any(IGNORE_FILE in line for line in lines[:5]):
        return []
    prose = prose_lines_code(lines, ext) if ext in CODE_EXTS else prose_lines_markdown(lines)
    hits: list[Hit] = []
    skip_next = False
    for n, (raw, line) in enumerate(zip(lines, prose), 1):
        if skip_next:
            skip_next = False
            continue
        if IGNORE_NEXT in raw:
            skip_next = True
            continue
        if IGNORE_LINE in raw:
            continue
        line = _mask(INLINE_CODE_RE, line)
        line = _mask(URL_RE, line)
        if skip_quotes:
            line = _mask(QUOTE_RE, line)
        if not line.strip():
            continue
        found = []
        for rid, rx, hint in COMPILED:
            if rules and rid not in rules:
                continue
            found.extend((m.start(), rid, m.group(0).strip(), hint) for m in rx.finditer(line))
        for col, rid, match, hint in sorted(found):
            hits.append(Hit(source, n, col + 1, rid, match, hint))
    return hits


def iter_files(path: Path, include_code: bool):
    if path.is_file():
        yield path
        return
    exts = TEXT_EXTS | (CODE_EXTS if include_code else set())
    for f in sorted(path.rglob("*")):
        rel = f.relative_to(path).parts
        if any(p.startswith(".") or p in SKIP_DIRS for p in rel[:-1]):
            continue
        if f.is_file() and f.suffix.lower() in exts:
            yield f


def main(argv: list[str]) -> int:
    parser = argparse.ArgumentParser(add_help=False)
    parser.add_argument("paths", nargs="*")
    parser.add_argument("--format", choices=("text", "json"), default="text")
    parser.add_argument("--rules", default="")
    parser.add_argument("--include-code", action="store_true")
    parser.add_argument("--skip-quotes", action="store_true")
    parser.add_argument("--fail-on-hits", action="store_true")
    parser.add_argument("-h", "--help", action="store_true")
    args = parser.parse_args(argv)
    if args.help or not args.paths:
        print(__doc__)
        return 0 if args.help else 2
    rules = {r.strip().upper() if r.strip().isalpha() else r.strip().zfill(2)
             for r in args.rules.split(",") if r.strip()} or None

    all_hits: list[Hit] = []
    for arg in args.paths:
        if arg == "-":
            all_hits.extend(scan(sys.stdin.read(), "<stdin>", ".md", rules, args.skip_quotes))
            continue
        path = Path(arg)
        if not path.exists():
            print(f"{arg}: not found", file=sys.stderr)
            return 2
        for f in iter_files(path, args.include_code):
            try:
                text = f.read_text(encoding="utf-8", errors="replace")
            except OSError as exc:
                print(f"{f}: cannot read ({exc})", file=sys.stderr)
                continue
            all_hits.extend(scan(text, f.as_posix(), f.suffix.lower(), rules, args.skip_quotes))

    by_rule: dict[str, int] = {}
    for hit in all_hits:
        by_rule[hit.rule] = by_rule.get(hit.rule, 0) + 1
    if args.format == "json":
        print(json.dumps({"hits": [asdict(h) for h in all_hits], "total": len(all_hits),
                          "by_rule": dict(sorted(by_rule.items()))}, indent=2, ensure_ascii=False))
    else:
        for h in all_hits:
            print(f"{h.file}:{h.line}:{h.column}: [{h.rule}] \"{h.match}\" - {h.hint}")
        summary = ", ".join(f"{rid}: {count}" for rid, count in sorted(by_rule.items()))
        print(f"\n{len(all_hits)} candidate(s)" + (f" ({summary})" if summary else "") +
              ". Check each one in context; a hit is not a verdict.")
    return 1 if args.fail_on_hits and all_hits else 0


if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")
    sys.exit(main(sys.argv[1:]))
