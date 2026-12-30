#!/usr/bin/env python3
"""Nothing in the app's own startup may block the thread the window runs on.

Every self check in `Program.cs` starts a window and then waits for the check to write its report. Those waits used to
be a loop that slept, and the loop ran *before* the window's message loop started: the window never opened, the check
never ran, nothing was written, and the job failed 170 seconds later with no report to read. It cost a full CI run and
the only visible symptom was "the app never wrote its report".

So this reads the part of `Program.cs` that runs before `Application.Run` and refuses the shapes that would block it.
A timer is the shape that works: it fires once the message loop is turning.

BLIND SPOT: this reads one file for a handful of spellings. A wait written some other way - a busy loop that spins on a
clock without any of these words, or a blocking call inside a helper in another file that Main calls before the message
loop - is not seen here. It assumes the wait is written in `Program.cs`, in front of `Application.Run`, as one of the
shapes below.
"""
import re
import sys
from pathlib import Path

PROGRAM = Path("src/Dastur.App/Program.cs")

BLOCKING = [
    (re.compile(r"\bThread\.Sleep\b"), "Thread.Sleep"),
    (re.compile(r"\.Wait\s*\("), ".Wait(...)"),
    (re.compile(r"GetAwaiter\s*\(\s*\)\s*\.GetResult\s*\("), "GetAwaiter().GetResult()"),
    (re.compile(r"\.Result\b"), ".Result"),
    (re.compile(r"\bSpinWait\b"), "SpinWait"),
]

# A loop that spins on the clock, or on a file appearing, is the same fault with different words.
SPIN = re.compile(r"\bwhile\s*\(")


def main() -> int:
    if not PROGRAM.exists():
        print(f"check-no-blocking-wait: {PROGRAM} is not there, so nothing was examined")
        return 1
    lines = PROGRAM.read_text(encoding="utf-8").splitlines()
    run_at = next((i for i, line in enumerate(lines) if "Application.Run(" in line), None)
    if run_at is None:
        print("check-no-blocking-wait: there is no Application.Run( in Program.cs, so this check does not know where the window starts")
        return 1

    before = lines[:run_at]
    problems = []
    for number, line in enumerate(before, start=1):
        code = line.split("//", 1)[0]
        for pattern, name in BLOCKING:
            if pattern.search(code):
                problems.append((number, name, line.strip()))
        if SPIN.search(code):
            window = "\n".join(before[number - 1: number + 5])
            if "File.Exists(" in window:
                problems.append((number, "a loop that spins until a file appears", line.strip()))

    # A count of what was examined, and a refusal to pass on an empty file: a check that reads nothing says nothing.
    modes = sum(1 for line in before if re.search(r"\b\w+To is not null\b", line))
    if modes == 0:
        print(f"check-no-blocking-wait: read {len(before)} line(s) before Application.Run and found no self check at all, so this check proves nothing")
        return 1

    if problems:
        print(f"check-no-blocking-wait: read {len(before)} line(s) before Application.Run and {modes} self check(s), and found {len(problems)} that would stop the window opening:")
        for number, name, text in problems:
            print(f"  line {number}: {name} - {text}")
        return 1

    print(f"check-no-blocking-wait: read {len(before)} line(s) before Application.Run and {modes} self check(s); none of them blocks the thread the window runs on")
    print("BLIND SPOT: it reads Program.cs for a handful of spellings; a wait written another way, or hidden in a helper another file, is not seen")
    return 0


if __name__ == "__main__":
    sys.exit(main())
