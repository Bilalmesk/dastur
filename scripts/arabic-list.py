#!/usr/bin/env python3
"""Writes docs/ARABIC.md: every sentence the window says, Arabic beside English.

The window's words live in one table in src/Dastur.App/ui/app.js, in two halves - `en` and `ar`. This reads those halves and
writes them out side by side, one sentence per line, grouped by where in the window they appear, so a person who reads Arabic
can review what the app says without reading any code.

The sentences that put a value inside a grammatical frame come first. They are the ones that read wrong to a reader and right
to every mechanical check: "ستنفّذ خطوتان" is the same shape as a correct sentence, and only someone who reads the language
notices the case is wrong.

    python3 scripts/arabic-list.py            # write the file
    python3 scripts/arabic-list.py --check    # fail if the file is not what the table says
"""
import re
import sys
from pathlib import Path

APP = Path(__file__).resolve().parent.parent / "src" / "Dastur.App" / "ui" / "app.js"
OUT = Path(__file__).resolve().parent.parent / "docs" / "ARABIC.md"

# Where each group of keys appears in the window. The keys are the table's own names, so a new sentence lands in a group by
# being named like its neighbours; anything unnamed falls into "everything else" rather than being dropped.
GROUPS = [
    ("The line under a run: why the control was chosen", ("why",)),
    ("The line under a run: what the app decided", ("decision", "decided")),
    ("What a check says when it passes or fails", ("assert",)),
    ("What a step says", ("step", "pick", "found", "used", "helped", "runByPosition", "failedStep")),
    ("While a run is going", ("running", "waiting", "stop", "live")),
    ("The offer to keep a skill", ("offer", "kept", "teach", "refuse")),
    ("Keys, schedules and programs", ("hotkey", "chord", "sched", "taken", "program", "missing", "notRunning")),
    ("The panel of one skill", ("panel", "verdict", "firstRun", "notRun", "fresh", "assertionsTitle", "whyTitle", "steps")),
    ("The shelf and the search", ("find", "none", "noMatch", "shelf", "skills", "empty", "teachHint", "addSkill")),
    ("Asking a model, and the model's answer", ("ask", "model", "consult", "answer")),
    ("Updating, renaming, removing", ("update", "rename", "remove", "archive", "restore", "library")),
    ("The window itself", ("brand", "dir", "activity", "openLibrary", "close", "title", "quit", "hidden", "tray")),
]

# A key is either a bare name or a quoted one: the failure kinds are quoted, because their names carry hyphens.
ENTRY = re.compile(r'^    ("[^"]+"|[A-Za-z_$][\w$]*):\s*(.*)$')
STRING = re.compile(r'^"((?:[^"\\]|\\.)*)"\s*,?\s*$')


def block(lines, name):
    start = next(i for i, line in enumerate(lines) if line.strip() == f"{name}: {{")
    depth = 0
    out = []
    for line in lines[start:]:
        depth += line.count("{") - line.count("}")
        out.append(line)
        if depth == 0:
            break
    return out[1:-1]


def entries(lines):
    """One entry per key, with its whole expression even when it spans lines."""
    found = {}
    order = []
    current = None
    for line in lines:
        match = ENTRY.match(line)
        if match:
            current = match.group(1)
            found[current] = match.group(2)
            order.append(current)
        elif current is not None and not line.strip().startswith("//"):
            # A comment inside an entry explains the sentence to whoever edits it; it is not part of what the window says.
            found[current] += " " + line.strip()
    return [(key, found[key]) for key in order]


def plain(expression):
    """The sentence as the window shows it, with its slots left as they are.

    A plain string is the sentence. A function is shown as it is written, because what a reader has to judge there is the forms
    inside the code - which case a count is in, which word a name takes - and joining the templates back together would hide them.
    """
    text = " ".join(expression.split()).rstrip(",")
    literal = STRING.match(text)
    if literal:
        body = literal.group(1)
        return body.encode().decode("unicode_escape") if "\\" in body else body
    return text


def has_slot(expression):
    return "${" in expression or bool(re.search(r"=>\s*\(?\s*\w", expression))


def group_of(key):
    for title, prefixes in GROUPS:
        if any(key.startswith(p) for p in prefixes):
            return title
    return "Everything else"


def build():
    lines = APP.read_text(encoding="utf-8").splitlines()
    en = entries(block(lines, "en"))
    ar = dict(entries(block(lines, "ar")))
    pairs = [(key, expression, plain(expression), plain(ar.get(key, ""))) for key, expression in en]

    out = [
        "# Every sentence the window says",
        "",
        "Arabic beside English, one sentence per line, generated from the window's own table by `scripts/arabic-list.py`.",
        "If this file and the table disagree, the check in `scripts/land.sh` fails: the list is not a document about the app,",
        "it is the app's words.",
        "",
        "The first group is the one that needs a reader rather than a check: a sentence that puts a count or a name inside a",
        "grammatical frame. Every one of those can be wrong in a way that looks exactly like being right.",
        "",
    ]
    framed = [p for p in pairs if has_slot(p[1])]
    out += ["## Sentences with a value inside them", ""]
    for key, _, english, arabic in framed:
        out.append(f"- **{key}** — {arabic}  ·  {english}")
    out.append("")

    titles = [t for t, _ in GROUPS] + ["Everything else"]
    for title in titles:
        # The framed sentences are already at the top of the file, where a reader starts; repeating them here would make the
        # list longer without making it clearer.
        rows = [p for p in pairs if group_of(p[0]) == title and p not in framed]
        if not rows:
            continue
        out += [f"## {title}", ""]
        for key, _, english, arabic in rows:
            out.append(f"- **{key}** — {arabic}  ·  {english}")
        out.append("")
    return "\n".join(out).rstrip() + "\n"


def main():
    text = build()
    if "--check" in sys.argv:
        if not OUT.exists() or OUT.read_text(encoding="utf-8") != text:
            print(f"docs/ARABIC.md is not what the window says: run python3 scripts/arabic-list.py and commit the result", file=sys.stderr)
            return 1
        print("docs/ARABIC.md matches the window's table")
        return 0
    OUT.write_text(text, encoding="utf-8")
    print(f"wrote {OUT} ({len(text.splitlines())} lines)")
    return 0


if __name__ == "__main__":
    sys.exit(main())
