#!/usr/bin/env python3
"""Fails if an Arabic sentence pastes a value into itself without marking it.

An Arabic sentence that puts a name, a count or a phrase of the person's inside a grammatical frame has to say where that
value starts and ends. A Latin name dropped into a right-to-left line is pulled apart by the line's direction, and a name
inside a `bdi` keeps its own direction and reads as the name it is. The window already marks its values in most places -
`theirs()` for the target's own names, `num()` for numbers - and this check is what stops the next sentence of this kind
from being added without it.

What it reads: the `ar` half of the window's table in src/Dastur.App/ui/app.js. Every `${...}` slot in an Arabic entry has
to be one of two things - our own words, or a value inside a marking call. A slot that mentions one of the entry's own
parameters outside a marking call is a value pasted raw, and that is what fails.

    python3 scripts/check-arabic-marks.py
BLIND SPOT: a text scan of the `ar` table. It assumes a value arrives in a `${...}` slot and is marked with `theirs()` or
`num()`. A sentence that builds its value through a helper (`said(...)`, a template built earlier) is judged by the call
site's shape, not by what the helper does; a marking call wrapped inside another expression can read as unmarked. It cannot
tell whether the Arabic is right, only whether a value was marked.
"""
import re
import sys
from pathlib import Path

APP = Path(__file__).resolve().parent.parent / "src" / "Dastur.App" / "ui" / "app.js"

# The calls that mark what is inside them: the target's names and the person's own words keep their own direction, and a
# number is set as a number. Anything not on this list is a paste.
MARKS = ("theirs", "num", "q", "theirList", "at", "lit", "chord", "esc", "text")

ENTRY = re.compile(r'^    ("[^"]+"|[A-Za-z_$][\w$]*):\s*(.*)$')
ARROW = re.compile(r'^(?:\((.*?)\)|(\w+))\s*=>')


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
    found, order, current = {}, [], None
    for line in lines:
        match = ENTRY.match(line)
        if match:
            current = match.group(1)
            found[current] = match.group(2)
            order.append(current)
        elif current is not None and not line.strip().startswith("//"):
            found[current] += " " + line.strip()
    return [(key, found[key]) for key in order]


def slots(expression):
    """Every ${...} in the expression, with its braces balanced."""
    out, i = [], 0
    while True:
        start = expression.find("${", i)
        if start < 0:
            return out
        depth, j = 0, start + 1
        while j < len(expression):
            if expression[j] == "{":
                depth += 1
            elif expression[j] == "}":
                depth -= 1
                if depth == 0:
                    break
            j += 1
        out.append(expression[start + 2:j])
        i = j + 1


def strip_marks(expression):
    """The expression with every marking call removed, so what is left is what would be pasted raw."""
    out, i = [], 0
    while i < len(expression):
        name = next((m for m in MARKS if expression.startswith(m + "(", i)), None)
        if name is None:
            out.append(expression[i])
            i += 1
            continue
        j, depth = i + len(name), 0
        while j < len(expression):
            if expression[j] == "(":
                depth += 1
            elif expression[j] == ")":
                depth -= 1
                if depth == 0:
                    break
            j += 1
        i = j + 1
    return "".join(out)


def params(expression):
    match = ARROW.match(expression)
    if not match:
        return []
    head = match.group(1) if match.group(1) is not None else match.group(2)
    return [p.strip() for p in head.split(",") if p.strip()]


def arguments(source, key):
    """Every call of t().key(...) in the page, with the argument text of each call."""
    out = []
    # The page reaches the table through a local (`const L = t()`), so the call is found by its name rather than by the
    # object in front of it.
    for match in re.finditer(r"\." + re.escape(key.strip('"')) + r"\(", source):
        i, depth, start = match.end() - 1, 0, match.end()
        while i < len(source):
            if source[i] == "(":
                depth += 1
            elif source[i] == ")":
                depth -= 1
                if depth == 0:
                    break
            i += 1
        out.append(source[start:i])
    return out


def split_arguments(text):
    """The call's arguments, split on the commas that are not inside a call or a template."""
    out, depth, start = [], 0, 0
    for i, ch in enumerate(text):
        if ch in "([{":
            depth += 1
        elif ch in ")]}":
            depth -= 1
        elif ch == "," and depth == 0:
            out.append(text[start:i])
            start = i + 1
    out.append(text[start:])
    return [a for a in out if a.strip()]


def marked_at_call_site(call_args, name):
    """Whether every call site passes this parameter inside a marking call."""
    # An argument that mentions the parameter has to BE a marking call, not merely contain one: `model.name` mentions a
    # parameter called name and is exactly the paste this check is about.
    for args in call_args:
        for arg in split_arguments(args):
            if re.search(r"\b" + re.escape(name) + r"\b", arg) and not re.match(
                    r"^(?:" + "|".join(MARKS) + r")\(", arg.strip()):
                return False
    return bool(call_args)


def main():
    source = APP.read_text(encoding="utf-8")
    lines = source.splitlines()
    failures = []
    read = 0
    for key, expression in entries(block(lines, "ar")):
        names = params(expression)
        if not names:
            continue
        read += 1
        for slot in slots(expression):
            bare = strip_marks(slot)
            bare = re.sub(r"(?:strings\.(?:en|ar)|t\(\))\[[^\]]*\]", "", bare)
            # A comparison is a test, not a paste: `steps === 1 ? "خطوة واحدة" : ...` asks the count which form to say, and
            # the form it picks is where the number goes - inside num() when there is one.
            bare = re.sub(r"\b\w+\s*(?:===|!==|<=|>=|<|>)\s*\d+", "", bare)
            bare = re.sub(r"\d+\s*(?:===|!==|<=|>=|<|>)\s*\w+", "", bare)
            for name in names:
                if re.search(r"\b" + re.escape(name) + r"\b", bare):
                    if marked_at_call_site(arguments(source, key), name):
                        continue
                    failures.append((key, name, " ".join(slot.split())[:120]))
    if read == 0:
        sys.exit("check-arabic-marks: no Arabic sentence with a value in it was read, so a clean result proves nothing")
    print(f"check-arabic-marks: read {read} Arabic sentence(s) that carry a value, and "
          f"{len(failures)} paste one in unmarked")
    for key, name, slot in failures:
        print(f"  {key}: '{name}' is pasted in raw: ${{{slot}}}")
    if failures:
        sys.exit("check-arabic-marks: a value inside an Arabic sentence has to be marked - theirs() for a name, num() for a "
                 "number - or a Latin name is pulled apart by the line's direction and reads as a different name")


if __name__ == "__main__":
    main()
