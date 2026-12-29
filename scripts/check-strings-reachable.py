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
BLIND SPOT: a text scan. It assumes the page asks for a key as `t().key` or `t()['key']`, and the program mentions it as a
quoted token. A key built by concatenation (`t()["offer" + "Said"]`), read through a variable (`const k = "offerAdd";
t()[k]`) or emitted by a table this does not parse is counted unreachable - or reachable - on spelling alone. The runtime
audit that reports what the page actually asked for is the behavioural half; this is the other one.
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


def control_types(text):
    """The word each table has for each kind of control, read properly rather than by line.

    The tables are written a few words to a line, so the general key reader above sees only the first of each line. This
    one reads the whole map, because a kind of control with no word in one language is a word of ours showing up in a
    sentence that is supposed to be in the window's language.
    """
    found = {}
    for lang, body in re.findall(r"\n  (\w+): \{(.*?)\n  \}", text, re.S):
        block = re.search(r"\n\s*controlType: \{(.*?)\}", body, re.S)
        if not block:
            found[lang] = {}
            continue
        words = {}
        for key, value in re.findall(r'\s*"?([A-Za-z0-9_-]+)"?\s*:\s*"([^"]*)"', block.group(1)):
            words[key] = value
        found[lang] = words
    return found


def decision_kinds():
    """The rules and why-kinds the policy can name, read from the one list that defines them."""
    path = ROOT / "src" / "Dastur.Core" / "Policy" / "DecisionKinds.cs"
    if not path.exists():
        sys.exit("check-strings-reachable: the program has no DecisionKinds list, so the window's words for decisions cannot be checked")
    source = path.read_text(encoding="utf-8")
    found = {}
    for name in ("Rules", "Whys"):
        block = re.search(r"string\[\] " + name + r"\s*=\s*\{(.*?)\};", source, re.S)
        if not block:
            sys.exit(f"check-strings-reachable: DecisionKinds has no {name} list")
        found[name] = re.findall(r'"([^"]+)"', block.group(1))
    return found


def kinds_in_program():
    """The control kinds the program can send, read from the one list that defines them."""
    path = ROOT / "src" / "Dastur.Core" / "Replay" / "ControlKinds.cs"
    if not path.exists():
        sys.exit("check-strings-reachable: the program has no ControlKinds list, so the window's words for them cannot be checked")
    source = path.read_text(encoding="utf-8")
    block = re.search(r"public static readonly string\[\] All\s*=\s*\{(.*?)\};", source, re.S)
    if not block:
        sys.exit("check-strings-reachable: ControlKinds has no All list")
    return re.findall(r'"([^"]+)"', block.group(1))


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
    # The one list of codes, so a code written at a call site with a switch expression is still seen by this sweep.
    declared = ROOT / "src" / "Dastur.Core" / "Replay" / "FailureCodes.cs"
    if not declared.exists():
        sys.exit("check-strings-reachable: the program has no FailureCodes list, so the window's sentences for codes cannot be checked")
    codes |= set(re.findall(r'public const string \w+\s*=\s*"([^"]+)"', declared.read_text(encoding="utf-8")))
    for path in SOURCES:
        if path.suffix != ".cs":
            continue
        try:
            source = path.read_text(encoding="utf-8")
        except Exception:
            continue
        for m in re.finditer(r'(?:NoteCode|ReasonCode|reasonCode|Code)\s*=\s*"([^"]+)"', source):
            codes.add(m.group(1))
        # A code chosen by a switch on a status is still a code the page shows: the six ways an Ask can stop are written
        # one per line, so they are read from the source rather than hidden behind a name built from ToString().
        for m in re.finditer(r'AskStatus\.\w+\s*=>\s*"([^"]+)"', source):
            codes.add(m.group(1))
    unknown_codes = sorted(codes - en)

    # And the fourth: a kind of control the program can name, with no word for it in one of the tables. The page falls
    # back to a generic word rather than English, but a kind that has a name of its own should be said with it.
    kinds = kinds_in_program()
    words = control_types(text)
    kind_gaps = []
    for lang in ("en", "ar"):
        table = words.get(lang, {})
        for kind in kinds:
            if not table.get(kind):
                kind_gaps.append(f"{lang}:{kind}")
        for kind in table:
            if kind not in kinds:
                kind_gaps.append(f"{lang}:{kind} is in the table and not in the program's list")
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
            "controlKinds": kinds,
            "controlKindGaps": kind_gaps,
        }, ensure_ascii=False))

    # And the fifth: a rule that can decide a step, or a why-kind the policy can name, with no words in the window. A
    # rule id printed raw is the same fault as a sentence in English, and it is what the tables are here to prevent.
    decisions = decision_kinds()
    rule_maps = re.findall(r"ruleName: \(id\) => \((\{.*?\})\)\[id\]", text)
    decision_gaps = []
    if len(rule_maps) != 2:
        decision_gaps.append(f"the page has {len(rule_maps)} rule-name maps, and there should be one per language")
    for rule in decisions["Rules"]:
        for index, table in enumerate(rule_maps):
            if not re.search(r"\b" + re.escape(rule) + r"\s*:", table):
                decision_gaps.append(f"rule '{rule}' is missing from rule map {index + 1}")
    for why in decisions["Whys"]:
        if not re.search(r'case\s+"' + re.escape(why) + r'"', text):
            decision_gaps.append(f"why-kind '{why}' has no sentence case in the page")
    if kind_gaps:
        sys.exit("check-strings-reachable: the window has no word for a kind of control it can be handed: " + "; ".join(kind_gaps))

    if decision_gaps:
        sys.exit("check-strings-reachable: the window has no words for a decision it can be handed: " + "; ".join(decision_gaps))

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
