#!/usr/bin/env python3
"""Fail loudly when a workflow step refers to something that is not there.

Three red runs tonight came from the same shape: a step that found another step - or a script - by matching a string
that happened to be right in the file the author was looking at, and then carried on when it found nothing. The
installer's download step is called "what the job produced"; the other two say "what the jobs produced". A checkout
moved by that match left two jobs calling a script that was never checked out, and the failure surfaced as a missing
file twenty minutes later.

So this check asserts the invariants that matter, with the standard library only, because a check that needs a
dependency installed is a check that will be skipped:

  1. every workflow file parses as YAML, when PyYAML is available;
  2. every job that downloads artifacts checks the repository out first, and before the download, because the
     checkout cleans the workspace;
  3. every job that publishes evidence has a checkout in it;
  4. every script a workflow names exists in the repository;
  5. every PowerShell block in a workflow has its braces and parentheses closed, which is the fault that took a run
     down on 28 Dec: a block was replaced and one closing brace was left behind, the script would not parse, nothing in
     it ran, and the proof the run publishes was never written - so the failure looked like a silent one;
  6. no mapping in a workflow defines the same key twice. GitHub rejects the whole file for it - "Invalid workflow
     file ... 'name' is already defined" - and the run that should have proved something is a red line with no jobs in
     it at all. PyYAML does not complain: it keeps the last value, so a loader here that accepted the file said it was
     fine. That is how a job header was edited into two `name:` lines and the workflow stopped existing.
BLIND SPOT: this is a text scan of the workflow files, not a run. It assumes a step names what it needs in the shapes it
looks for - `uses:`, a path in `run:`, a script filename - and a step that builds a name at run time (a variable, a
matrix, a loop) is invisible to it. It cannot go blind to behaviour, because it never reads behaviour: if a step stops
matching one of its shapes, the check goes quiet about that step rather than red. Pair any new step shape with a shape
added here.
"""
from __future__ import annotations

import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
WORKFLOWS = os.path.join(ROOT, ".github", "workflows")

problems: list[str] = []


def jobs_in(text: str) -> dict[str, list[str]]:
    """Split a workflow into its jobs by the two-space job keys, keeping the lines of each."""
    jobs: dict[str, list[str]] = {}
    current = None
    for line in text.splitlines():
        match = re.match(r"^  ([A-Za-z0-9_-]+):\s*$", line)
        if match:
            current = match.group(1)
            jobs[current] = []
            continue
        if current is not None:
            jobs[current].append(line)
    return jobs


def powershell_balance(script: str) -> tuple[int, int]:
    """Braces and parentheses outside strings and comments. A literal block is PowerShell, so a brace in a message is
    not a brace, and a # inside a string is not a comment."""
    state = "normal"
    braces = parens = 0
    i = 0
    while i < len(script):
        c = script[i]
        if state == "normal":
            if c == "#":
                end = script.find("\n", i)
                i = len(script) if end < 0 else end
                continue
            if c == "'":
                state = "single"
            elif c == '"':
                state = "double"
            elif c == "{":
                braces += 1
            elif c == "}":
                braces -= 1
            elif c == "(":
                parens += 1
            elif c == ")":
                parens -= 1
            i += 1
            continue
        if state == "single":
            if c == "'":
                if i + 1 < len(script) and script[i + 1] == "'":
                    i += 2
                    continue
                state = "normal"
            i += 1
            continue
        if state == "double":
            if c == "`":
                i += 2
                continue
            if c == '"':
                if i + 1 < len(script) and script[i + 1] == '"':
                    i += 2
                    continue
                state = "normal"
            i += 1
            continue
    return braces, parens


def check_duplicate_keys() -> None:
    """Refuse a workflow that defines the same key twice in one mapping.

    GitHub rejects the file, so nothing runs and nothing publishes: the failure is a red run with no jobs, which reads
    like a broken repository rather than a typo. PyYAML keeps the last value silently, so this walks the text and the
    indentation instead - a key at a given indent, then the same key again at that indent before the block ends.
    """
    for name in sorted(os.listdir(WORKFLOWS)):
        if not name.endswith((".yml", ".yaml")):
            continue
        path = os.path.join(WORKFLOWS, name)
        with open(path, encoding="utf-8") as handle:
            lines = handle.read().splitlines()
        # The key of each mapping at each indent, cleared when the indentation goes back out past it.
        seen: dict[int, dict[str, int]] = {}
        for number, line in enumerate(lines, start=1):
            stripped = line.strip()
            if not stripped or stripped.startswith("#"):
                continue
            indent = len(line) - len(line.lstrip(" "))
            # A block scalar's body is text, not keys: anything indented deeper than the line that opened it is inside.
            for deeper in [level for level in seen if level > indent]:
                del seen[deeper]
            match = re.match(r"^([A-Za-z_][\w.-]*):(\s|$)", stripped)
            if not match:
                continue
            key = match.group(1)
            here = seen.setdefault(indent, {})
            if key in here:
                problems.append(
                    f"{name}: line {number} defines '{key}' again in the same block; it was already defined on line "
                    f"{here[key]}, and GitHub rejects the whole file for it")
            else:
                here[key] = number


def check_powershell_blocks() -> None:
    try:
        import yaml  # type: ignore
    except Exception:
        return
    for name in sorted(os.listdir(WORKFLOWS)):
        if not name.endswith((".yml", ".yaml")):
            continue
        path = os.path.join(WORKFLOWS, name)
        with open(path, encoding="utf-8") as handle:
            parsed = yaml.safe_load(handle)
        for job_name, job in (parsed.get("jobs") or {}).items():
            for step in job.get("steps") or []:
                run = step.get("run")
                if not isinstance(run, str) or (step.get("shell") or "") not in ("pwsh", "powershell"):
                    continue
                braces, parens = powershell_balance(run)
                label = f"{name}: {job_name} / {step.get('name', 'a step')}"
                if braces != 0:
                    problems.append(
                        f"{label}: its PowerShell has {braces:+d} unclosed brace(s), so the script will not parse and "
                        f"nothing in it will run")
                if parens != 0:
                    problems.append(
                        f"{label}: its PowerShell has {parens:+d} unclosed parenthesis/parentheses, so the script will "
                        f"not parse and nothing in it will run")


def main() -> int:
    if not os.path.isdir(WORKFLOWS):
        print("no .github/workflows directory")
        return 0

    for name in sorted(os.listdir(WORKFLOWS)):
        if not name.endswith((".yml", ".yaml")):
            continue
        path = os.path.join(WORKFLOWS, name)
        text = open(path, encoding="utf-8").read()

        try:
            import yaml  # type: ignore

            yaml.safe_load(text)
        except ImportError:
            pass
        except Exception as error:  # noqa: BLE001 - any parse error is the finding
            problems.append(f"{name}: does not parse as YAML: {error}")
            continue

        for job, lines in jobs_in(text).items():
            body = "\n".join(lines)
            checkout = next((i for i, line in enumerate(lines) if "actions/checkout@" in line), None)
            download = next((i for i, line in enumerate(lines) if "actions/download-artifact@" in line), None)

            if download is not None and checkout is None:
                problems.append(
                    f"{name}: job '{job}' downloads artifacts but never checks the repository out, "
                    f"so anything it calls from the repository is not there")
            if download is not None and checkout is not None and checkout > download:
                problems.append(
                    f"{name}: job '{job}' downloads artifacts before the checkout, and the checkout cleans the "
                    f"workspace, which deletes them")
            if "publish-evidence.sh" in body and checkout is None:
                problems.append(f"{name}: job '{job}' publishes evidence without checking the script out")

        for script in set(re.findall(r"scripts/([A-Za-z0-9._-]+\.(?:sh|py|ps1))", text)):
            if not os.path.exists(os.path.join(ROOT, "scripts", script)):
                problems.append(f"{name}: names scripts/{script}, which is not in the repository")

    # A Windows test class that no filter runs is a test that is not a test. The suite is filtered per class, and a
    # class added without editing the filter ran nowhere: AskEvidenceTests sat in the repository for a whole run
    # without being run once. Either the filter lists the classes to include - and then every class has to be in it -
    # or it lists only the exceptions, and a new class runs by default.
    suite = os.path.join(ROOT, "tests", "Dastur.Windows.Tests")
    if os.path.isdir(suite):
        classes = set()
        for name in os.listdir(suite):
            if not name.endswith(".cs"):
                continue
            with open(os.path.join(suite, name), encoding="utf-8") as handle:
                classes.update(re.findall(r"public class (\w+Tests)\b", handle.read()))

        build = ""
        build_path = os.path.join(WORKFLOWS, "build.yml")
        if os.path.exists(build_path):
            with open(build_path, encoding="utf-8") as handle:
                build = handle.read()

        # The exclusion form runs every class it does not name, so nothing can be missed silently. Only the inclusion
        # form needs checking, and it needs it for every class.
        if "FullyQualifiedName!~" not in build:
            for name in sorted(classes):
                if name not in build:
                    problems.append(
                        f"build.yml: the Windows tests are filtered by name and '{name}' is in none of the filters, "
                        f"so it never runs")

    check_powershell_blocks()
    check_duplicate_keys()

    for problem in problems:
        print(f"workflows: {problem}", file=sys.stderr)
    if problems:
        return 1
    print("workflows: every job that downloads artifacts checks the repository out first, every publisher has the "
          "script, and every script a workflow names exists")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
