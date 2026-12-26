#!/usr/bin/env python3
"""Every key in the window's tables has to be reachable.

A string that sits in both tables and is never asked for is the fault this exists to find. It is the same fault seen
from the other end: the person meets a screen that says nothing, or says the engine's own English, while a perfectly
translated sentence waits in the table unused. The runtime audit cannot see it - it can only report on what the page
asked for - so this reads the source instead.

A key is reachable when the page asks for it by name (`t().key`, `t()['key']`) or when the program can produce it as a
token (`"key"` anywhere in the source). Anything else is a key nothing can reach, and the check fails and names it.

Usage: python3 scripts/check-strings-reachable.py [--list]
Exit:  0 when every key is reachable, 1 when one is not or when the tables disagree or are too small to be worth
       reading.
"""
import json
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
PAGE = ROOT / "src" / "Dastur.App" / "ui" / "app.js"
SOURCES = [p for p in (ROOT / "src").rglob("*") if p.suffix in {".cs", ".js", ".html"} and "bin" not in p.parts and "obj" not in p.parts]

# A floor, because a table that lost most of its keys would pass this trivially.
MINIMUM_KEYS = 140


def tables(text):
    block = re.search(r"const strings = \{(.*?)\n\};", text, re.S)
    if not block:
        sys.exit("check-strings-reachable: the page has no strings table")
    found = {}
    for lang, body in re.findall(r"\n  (\w+): \{(.*?)\n  \}", block.group(1), re.S):
        found[lang] = re.findall(r'^\s*"?([A-Za-z0-9_-]+)"?\s*:', body, re.M)
    return found


def main():
    listing = "--list" in sys.argv
    text = PAGE.read_text(encoding="utf-8")
    by_lang = tables(text)
    if "en" not in by_lang or "ar" not in by_lang:
        sys.exit("check-strings-reachable: the page does not have both tables")

    en, ar = set(by_lang["en"]), set(by_lang["ar"])
    if en != ar:
        missing = sorted(en - ar)
        extra = sorted(ar - en)
        sys.exit(f"check-strings-reachable: the tables hold different keys - in English only: {missing}; in Arabic only: {extra}")

    # Two questions, and they need different eyes.
    #
    # "Can anything reach this key?" is answered generously: a property access by that name anywhere in the page, a
    # literal, or a token the program can produce. The table definitions themselves use "key:", which none of these
    # match.
    # The tables themselves are taken out first. A key whose name has a hyphen is quoted where it is defined, and a
    # search that does not remove the definitions counts every such key as used by the line that defines it - which is
    # how a dead key could hide simply by being spelled with a hyphen.
    outside = re.sub(r"const strings = \{.*?\n\};", "", text, flags=re.S)
    # A property access is looked for in the whole page, tables included: one sentence template asking the table for
    # another string (t().theWindow) is a use, and a definition never reads as a property access.
    any_use = set(re.findall(r"\.([A-Za-z0-9_]+)\b", text))
    # A quoted literal is looked for outside the tables only, or a key with a hyphen in its name would count as its own
    # user.
    any_use |= set(re.findall(r"['\"]([A-Za-z0-9_-]+)['\"]", outside))
    # "Does the page ask for a sentence that is not there?" is answered strictly, because the broad set includes every
    # property the page touches (.length, .textContent) and a key is only missing if the page asked the table for it by
    # name: t().key, t()['key'], L.key, or a data-t attribute in the markup.
    named = set(re.findall(r"t\(\)\.([A-Za-z0-9_]+)", text))
    named |= set(re.findall(r"t\(\)\[\s*['\"]([A-Za-z0-9_-]+)['\"]\s*\]", text))
    named |= set(re.findall(r"\bL\.([A-Za-z0-9_]+)", text))
    markup = (ROOT / "src" / "Dastur.App" / "ui" / "index.html")
    if markup.exists():
        named |= set(re.findall(r'data-t="([A-Za-z0-9_-]+)"', markup.read_text(encoding="utf-8")))

    # Everything the program can produce as a token: a quoted occurrence anywhere in the source.
    produced = set()
    corpus = []
    for path in SOURCES:
        try:
            corpus.append(path.read_text(encoding="utf-8"))
        except Exception:
            continue
    joined = "\n".join(corpus)
    for key in en:
        if re.search(r"""['"]%s['"]""" % re.escape(key), joined):
            produced.add(key)

    reachable = any_use | produced
    unreachable = sorted(en - reachable)
    # The other direction: a sentence the page asks for that no table holds. It shows the raw token to the person, which
    # is the fault this whole line of work is about, and it is the one a sweep that only looks for extra keys cannot see.
    missing = sorted(named - en)
    # And the third: a token the program sends to the page as a code - a note code, a reason code - that no table holds.
    # The page shows the raw token for that, which is the same fault from the program's side rather than the page's.
    codes = set()
    for path in SOURCES:
        if path.suffix != ".cs":
            continue
        try:
            source = path.read_text(encoding="utf-8")
        except Exception:
            continue
        for m in re.finditer(r'(?:NoteCode|ReasonCode|reasonCode|Code)\s*=\s*"([^"]+)"', source):
            codes.add(m.group(1))
    unknown_codes = sorted(codes - en)
    if listing:
        print(json.dumps({
            "keys": len(en),
            "namedInPage": len(named),
            "askedByName": len(named & en),
            "producedAsToken": len((produced - named) & en),
            "unreachable": unreachable,
            "missing": missing,
            "codes": sorted(codes),
            "unknownCodes": unknown_codes,
        }, ensure_ascii=False))

    print(f"check-strings-reachable: read {len(en)} key(s) from both tables and {len(named)} the page asks for by name; "
          f"{len((produced - named) & en)} more are produced as tokens by the program; {len(unreachable)} reachable by "
          f"nothing; {len(missing)} asked for and not in the tables; {len(codes)} code(s) the program sends, "
          f"{len(unknown_codes)} of them unknown to the tables")
    if len(en) < MINIMUM_KEYS:
        sys.exit(f"check-strings-reachable: the tables hold only {len(en)} key(s), so a clean reading proves almost nothing")
    if unreachable:
        sys.exit("check-strings-reachable: nothing in the program asks for or produces "
                 + ", ".join(unreachable)
                 + " - a sentence nobody can see is a sentence somebody will believe is on screen")
    if missing:
        sys.exit("check-strings-reachable: the page asks for "
                 + ", ".join(missing)
                 + " and the tables do not hold it, so the person sees the raw token")
    if unknown_codes:
        sys.exit("check-strings-reachable: the program sends "
                 + ", ".join(unknown_codes)
                 + " as a code and no table holds it, so the person sees the raw token")


if __name__ == "__main__":
    main()
