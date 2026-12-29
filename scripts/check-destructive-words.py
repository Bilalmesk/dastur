#!/usr/bin/env python3
"""Fails when the words that make the Ask view stop and ask disagree with the list a person reads.

The list of destructive words lives in the app, and it is also written down in docs/DESTRUCTIVE-WORDS.md with where each
Arabic word comes from - because they are words a person reads on a button, and they go in front of Bilal with the other
Arabic strings rather than being asked about one at a time.

Two copies of one list drift. This reads both and fails when they are not the same set: a word in the app that nobody has
written down is a word that will ship without being read, and a word in the document that the app does not hold is a
document about an app that no longer exists.

    python3 scripts/check-destructive-words.py
BLIND SPOT: a text scan of two lists. It assumes the app's words are literals in the file it reads and the document's are
lines in the table it parses; a word built from parts, or a document row shaped differently, makes the comparison say
nothing about that word. It compares sets, not meanings.
"""
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
SESSION = ROOT / "src" / "Dastur.Core" / "Ask" / "AskSession.cs"
DOC = ROOT / "docs" / "DESTRUCTIVE-WORDS.md"


def app_words() -> list[str]:
    text = SESSION.read_text(encoding="utf-8")
    start = text.index("DestructiveWords")
    open_brace = text.index("new()", start)
    end = text.index("};", open_brace)
    block = text[open_brace:end]
    # Only the string literals: the comments in that block are prose about the list, not part of it.
    words = []
    for line in block.splitlines():
        code = line.split("//", 1)[0]
        words.extend(re.findall(r'"([^"]+)"', code))
    return words


def doc_words() -> list[str]:
    text = DOC.read_text(encoding="utf-8")
    words = []
    for line in text.splitlines():
        if not line.startswith("| "):
            continue
        cells = [c.strip() for c in line.strip().strip("|").split("|")]
        if len(cells) < 2 or cells[0] in ("Arabic", "---"):
            continue
        if set(cells[0]) <= {"-", " "}:
            continue
        words.append(cells[0])
    # The English list is the sentence above the Arabic table, and the table's second column names the English word each
    # Arabic one stands for; the English words themselves are read from the paragraph that lists them.
    english = re.search(r"^`delete`.*?`approve`\.", text, re.M | re.S)
    if english:
        words.extend(re.findall(r"`([^`]+)`", english.group(0)))
    return words


def main() -> int:
    in_app = app_words()
    in_doc = doc_words()
    missing_from_doc = [w for w in in_app if w not in in_doc]
    missing_from_app = [w for w in in_doc if w not in in_app]
    if missing_from_doc:
        print("check-destructive-words: in the app but not in docs/DESTRUCTIVE-WORDS.md: " + ", ".join(missing_from_doc))
    if missing_from_app:
        print("check-destructive-words: in docs/DESTRUCTIVE-WORDS.md but not in the app: " + ", ".join(missing_from_app))
    if missing_from_doc or missing_from_app:
        return 1
    arabic = [w for w in in_app if not w.isascii()]
    print(f"check-destructive-words: {len(in_app)} word(s) in both the app and the document, {len(arabic)} of them Arabic")
    return 0


if __name__ == "__main__":
    sys.exit(main())
