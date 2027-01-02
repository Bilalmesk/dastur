#!/usr/bin/env python3
"""Did the real-model job run the tests it says it runs?

The model job cannot be red on a bad model day: that would red main for something that is not the code, and a main that
goes red for other reasons teaches everyone to ignore red. What it can be red about is being a job that tests nothing -
a filter that stopped matching, a class renamed, a build that skipped them. A count of four is satisfied by any four
tests, so the floor is the names, each with the reason it has to be there.

  python3 scripts/check-model-names.py --log <the dotnet test output> [--floor scripts/model-floor.txt]

Exit 1 when a name that should have run does not appear in the log, naming it and the reason it is in the list. Also
prints how many the log says ran and passed, because that is the number a person watches for a model getting worse.
"""
import argparse
import re
import sys


def read_floor(path):
    names = []
    for line in open(path, encoding="utf-8"):
        line = line.strip()
        if not line or line.startswith("#"):
            continue
        name, _, why = line.partition("|")
        names.append((name.strip(), why.strip()))
    return names


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--log", required=True)
    parser.add_argument("--floor", default="scripts/model-floor.txt")
    args = parser.parse_args()

    floor = read_floor(args.floor)
    if not floor:
        print(f"check-model-names: {args.floor} names no test at all, so this check would pass on any log", file=sys.stderr)
        return 1

    log = open(args.log, encoding="utf-8", errors="replace").read()

    missing = [(name, why) for name, why in floor if name not in log]
    gone = {name for name, _ in missing}
    for name, _ in floor:
        print(f"check-model-names: {'MISSING' if name in gone else 'ran    '} {name}")

    ran = re.search(r"Total tests:\s*(\d+)", log)
    passed = re.search(r"Passed:\s*(\d+)", log)
    failed = re.search(r"Failed:\s*(\d+)", log)
    print(f"check-model-names: the log says {ran.group(1) if ran else 'no'} test(s) ran, "
          f"{passed.group(1) if passed else 'no'} passed, {failed.group(1) if failed else 'no'} failed")

    for name, why in missing:
        print(f"check-model-names: {name} did not run, and it is in the floor because: {why}", file=sys.stderr)
    return 1 if missing else 0


if __name__ == "__main__":
    sys.exit(main())
