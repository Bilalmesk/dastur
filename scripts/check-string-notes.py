#!/usr/bin/env python3
"""Every sentence in the window carries the moment it is shown.

The rule - a sentence may only assert what is true of this ask, at this moment, for this control - lived in a comment
next to one helper, and the next string written will not read that comment. So the table itself carries the answer: one
`// when:` line above each entry saying what is true when it renders. Writing that line is what forces the author to
notice that the sentence they are about to write asserts something else.

What this reads: the `en` half of the table in src/Dastur.App/ui/app.js. Every entry needs a `// when: <state>` comment
line immediately above it (other comment lines may sit between, as long as the `when:` line is part of the block). The
line has to say a state, not repeat the sentence: "shown when the goal has no quoted content" is a when, "the goal has
no quoted content so name the words" is the sentence again wearing a comment's clothes.

A line that begins with "(inferred)" is accepted and counted separately. It marks a moment written from the sentence
and the key rather than read from the place that renders it: a guess made visible, so the next person can spot-check it
instead of trusting it. A wrong when-line is worse than a missing one, because it reads as knowledge.

What it prints: the number of entries it read, the number with a when-line, how many of those are inferred, and every
key without one.
BLIND SPOT: a text scan. It assumes one `// when:` block above each entry in the `en` table and takes the comment's word
for it - a `when:` line that describes the wrong moment passes. Entries produced by a helper rather than written in the
table are read as tokens and never asked for a note.
"""
import re
import sys
from pathlib import Path

TABLE = Path(__file__).resolve().parent.parent / "src" / "Dastur.App" / "ui" / "app.js"

# Keys that are structure rather than sentences: the direction of the text and the program's own name.
STRUCTURE = {"dir", "brand"}

ENTRY = re.compile(r'^    (?:"([^"]+)"|([A-Za-z_][A-Za-z0-9_]*))\s*:')
WHEN = re.compile(r'^\s*//\s*when:\s*(\S.*)$')


def en_block(text: str) -> list[str]:
    start = text.index("  en: {")
    end = text.index("\n  ar: {", start)
    return text[start:end].split("\n")


def main() -> int:
    lines = en_block(TABLE.read_text(encoding="utf-8"))
    read = 0
    inferred = 0
    missing = []
    thin = []
    pending_comment: list[str] = []
    for line in lines:
        stripped = line.strip()
        if stripped.startswith("//"):
            pending_comment.append(stripped)
            continue
        match = ENTRY.match(line)
        if not match:
            if stripped and not stripped.startswith("}"):
                # A continuation of a function body or an object: not an entry of its own.
                pass
            if not stripped:
                pending_comment = []
            continue
        key = match.group(1) or match.group(2)
        if key in STRUCTURE:
            pending_comment = []
            continue
        read += 1
        whens = [WHEN.match(c) for c in pending_comment]
        whens = [m.group(1).strip() for m in whens if m]
        if whens and whens[-1].startswith("(inferred)"):
            inferred += 1
        if not whens:
            missing.append(key)
        elif len(whens[-1].split()) < 3:
            # "when: empty" says nothing a reader can check.
            thin.append((key, whens[-1]))
        pending_comment = []

    print(f"check-string-notes: read {read} sentence(s); {read - len(missing)} carry the moment they are shown "
          f"({inferred} of them marked inferred, read from the sentence rather than the code), {len(missing)} do not")
    for key in missing:
        print(f"  {key}: no // when: line")
    for key, when in thin:
        print(f"  {key}: the when-line says '{when}', which is too short to be a state")
    return 1 if missing or thin else 0


if __name__ == "__main__":
    sys.exit(main())
