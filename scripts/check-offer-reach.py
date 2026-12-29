#!/usr/bin/env python3
"""Who can reach the check offer, and what its prefix is tied to.

Two things about the offer are properties of the code rather than of a run, and neither shows up in a proof run:

  * It is shown once, at the end of a recording. Nothing periodic may reach it. A "remind them later" added by someone
    who means well is how an app starts nagging a person who has already said no, and no run would ever catch it,
    because the absence of a nag is not something a run can see.

  * The prefix "right now that is not true: " is the whole reason the offer exists. It is the difference between asking
    someone to add a check and telling them something they can see is broken, and it belongs to the one case where the
    screen already contradicts the check. Made conditional on anything else, the offer loses the only thing that
    justifies it.

So this reads the source and asserts: the offer has exactly one caller and it is the end of a recording; the page draws
it from one place, the taught message; the prefix appears once, in the wouldFail branch; and neither the caller's method
nor the page's drawer contains a timer of any kind.

Usage: python3 scripts/check-offer-reach.py
Exit:  0 when the offer is reachable from one place only, 1 when something else can reach it.
BLIND SPOT: a text scan, and this one has already been blind twice - it skipped any line holding the word `function`, so a
one-line reminder was invisible, and it counted drawers rather than naming them, so the complaint's redraw looked like a
new place a person is asked. It assumes the offer is reached by calling `OfferFor(` or `showCheckOffer(` by name on a line
this can see, and that a timer would be spelled with one of the words in PERIODIC. A call made through a delegate, an alias,
a renamed variable, or a scheduler spelled differently is invisible. The behavioural half is the installer's teach leg,
which presses the buttons and reads the page; this is the other one.
"""
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
MAIN = ROOT / "src" / "Dastur.App" / "MainForm.cs"
PAGE = ROOT / "src" / "Dastur.App" / "ui" / "app.js"
PREFIX = "right now that is not true:"
PERIODIC = ["Timer", "setInterval", "setTimeout", "PeriodicTimer", "DispatcherTimer", "wake_schedule"]

problems = []


def body_around(text, at):
    """The braces block that contains `at`: the enclosing function or method, from its opening brace to its close."""
    depth = 0
    start = None
    i = at
    while i > 0:
        c = text[i]
        if c == "}":
            depth += 1
        elif c == "{":
            if depth == 0:
                start = i
                break
            depth -= 1
        i -= 1
    if start is None:
        return text
    depth = 0
    for j in range(start, len(text)):
        if text[j] == "{":
            depth += 1
        elif text[j] == "}":
            depth -= 1
            if depth == 0:
                return text[start:j + 1]
    return text[start:]


def call_sites(text, name):
    """Every place `name` is used as a call, with the definition line left out."""
    out = []
    for m in re.finditer(re.escape(name) + r"\s*\(", text):
        line_start = text.rfind("\n", 0, m.start()) + 1
        line = text[line_start:text.find("\n", m.start())]
        # A declaration carries a modifier or a return type in front of it. In JavaScript only the word `function`
        # directly before the name makes it a declaration: a call written on the same line as a declaration - which is
        # how a reminder would be written - is a caller, and treating it as a declaration is how this check missed one.
        before = line.split(name)[0]
        if re.search(r"\bfunction\s*$", before):
            continue
        if re.search(r"\b(private|public|internal|protected|static|async|Task|object|void)\b", before):
            continue
        out.append((m.start(), line.strip()))
    return out


# 1. One caller in the program, and it is where a recording ends and the skill has just been saved.
cs = MAIN.read_text(encoding="utf-8")
callers = call_sites(cs, "OfferFor")
if len(callers) != 1:
    problems.append(f"OfferFor is called from {len(callers)} places in MainForm.cs ({', '.join(l for _, l in callers)}); the "
                    f"offer is shown once, at the end of a recording, and every extra caller is another time a person is asked")
else:
    at, line = callers[0]
    taught = cs.find('type = "taught", kept = true')
    if taught < 0 or abs(taught - at) > 2000:
        problems.append(f"OfferFor is called away from the end of a recording: '{line}' is not in the method that posts the "
                        f"taught message, so the offer can be reached from somewhere other than a recording that just ended")
    body = body_around(cs, at)
    for word in PERIODIC:
        if word in body:
            problems.append(f"the method that offers a check mentions '{word}', so something periodic can reach the offer: "
                            f"a decline would not stay declined")

# 2. One place in the page draws it, and that place is the taught message.
js = PAGE.read_text(encoding="utf-8")
drawers = call_sites(js, "showCheckOffer")
# Two callers, and both named: the message that says a recording was kept, and the complaint that puts the same offer back
# after an answer could not be acted on. A third caller is a third time a person is asked, and this fails on it.
taught_callers = [d for d in drawers if "kept" in d[1]]
redraw_callers = [d for d in drawers if "openOffer" in d[1]]
if len(drawers) != 2 or len(taught_callers) != 1 or len(redraw_callers) != 1:
    problems.append(f"showCheckOffer is called from {len(drawers)} places in app.js ({'; '.join(l for _, l in drawers)}); it is "
                    f"drawn from the message that says a recording was kept, and put back only by the complaint about an answer")
for at, line in drawers:
    body = body_around(js, at)
    for word in PERIODIC:
        if word in body:
            problems.append(f"a caller of showCheckOffer ('{line}') mentions '{word}', so the offer can be redrawn on a timer")

# 3. The prefix belongs to wouldFail and to nothing else.
prefix_lines = [ln.strip() for ln in js.splitlines() if PREFIX in ln]
# Counted as occurrences, not lines: a prefix made unconditional by writing it on both sides of the same ternary is one
# line and two sentences, and a check that counted lines would wave it through.
if js.count(PREFIX) != 1:
    problems.append(f"'{PREFIX}' appears {js.count(PREFIX)} times in app.js; it is one sentence, in one place")
elif "wouldFail ?" not in prefix_lines[0]:
    problems.append(f"'{PREFIX}' is not tied to wouldFail: '{prefix_lines[0]}' - the prefix is what makes an offer a reason")

if problems:
    for p in problems:
        print("offer reach: " + p)
    sys.exit(1)

print(f"offer reach: one caller in the program ({callers[0][1]}), two named drawers on the page, the prefix "
      f"tied to wouldFail, and no timer on either path")
