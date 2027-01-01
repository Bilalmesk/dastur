#!/usr/bin/env python3
"""Say which of the checks branches named in docs/STATUS.md can still be opened.

A row in STATUS.md names the branch the program was broken on and quotes what the check said. Two kinds of row look
identical in the table, and the difference matters to whoever reads it next:

  record   the run record for that branch's commit is still on an evidence branch, so the red can be read where it
           happened, not only in the sentence quoted here.
  quoted   the sentence here is all that is left. The branch is the only artifact of the break. That is a fact worth
           knowing before pruning either one: a pruned record and a deleted branch together destroy the only copy.

The document says which kind each row is, so this check can hold it to that rather than guess:

  a row marked "(live record ...)" must have both the branch and the record, or the row is a promise the reader cannot
  keep, and that is a red run.
  a row marked "(quoted sentence)" may name a branch that is gone: the practice is to delete the branch once the red is
  quoted here, so a quoted row whose branch no longer exists is the expected end state, and it is reported rather than
  failed.
  an unmarked row whose branch is gone is the rot this exists to catch - nobody said the row was history, and the
  branch it points at is not there.

Run it from a clone that has the evidence branches fetched:

  git fetch --depth=1 origin ci-evidence ci-installer-evidence ci-strings-evidence ci-model-evidence ci-ask-evidence
  python3 scripts/check-citations.py

It runs in scripts/land.sh, so a name that has rotted stops the push instead of waiting for somebody to remember. The
five evidence branches are read from the remote-tracking refs as they are; a clone that never fetched them reports
every row as quoted, and says so on stderr.
"""
import re
import subprocess
import sys

EVIDENCE = ["ci-evidence", "ci-installer-evidence", "ci-strings-evidence", "ci-model-evidence", "ci-ask-evidence"]


def git(*args):
    return subprocess.run(["git", *args], capture_output=True, text=True).stdout


def main():
    doc = open("docs/STATUS.md", encoding="utf-8").read()
    names = sorted(set(re.findall(r"`(checks/[a-z0-9-]+)`", doc)))
    if not names:
        print("check-citations: docs/STATUS.md names no checks branch at all - nothing examined, which is not the same "
              "as nothing to report", file=sys.stderr)
        return 1

    heads = {}
    for line in git("ls-remote", "--heads", "origin", "refs/heads/checks/*").splitlines():
        sha, ref = line.split("\t")
        heads[ref[len("refs/heads/"):]] = sha

    fetched = [b for b in EVIDENCE if git("rev-parse", "--verify", "-q", f"origin/{b}").strip()]
    if not fetched:
        print("check-citations: none of the evidence branches is fetched here, so every row will read as quoted",
              file=sys.stderr)

    # The kind a row claims, from the marker beside the branch name. A row is one table line.
    claims = {}
    for line in doc.splitlines():
        if not line.startswith("|"):
            continue
        for name in re.findall(r"`(checks/[a-z0-9-]+)`", line):
            if "(live record" in line:
                claims[name] = "live record"
            elif "(quoted sentence)" in line:
                claims.setdefault(name, "quoted sentence")
            else:
                claims.setdefault(name, "unmarked")

    rows = []
    for name in names:
        claim = claims.get(name, "unmarked")
        sha = heads.get(name)
        where = ""
        if sha:
            for branch in fetched:
                if git("ls-tree", "-d", "--name-only", f"origin/{branch}", f"runs/{sha}").strip():
                    where = branch
                    break
        if claim == "live record":
            kind = "openable" if where else "broken"
            detail = where or "no run record for " + (sha[:7] if sha else "a branch that is gone")
        elif claim == "quoted sentence":
            kind = "quoted-with-record" if where else "quoted"
            detail = sha[:7] if sha else "branch gone, as the practice says it may be"
        else:
            kind = "unmarked-ok" if sha else "unmarked-gone"
            detail = (sha[:7] + (f" on {where}" if where else "")) if sha else "no branch on the remote"
        rows.append((name, kind, detail))

    for name, kind, detail in rows:
        print(f"{kind:18} {name:38} {detail}")
    counts = {}
    for _, kind, _ in rows:
        counts[kind] = counts.get(kind, 0) + 1
    print("check-citations: " + ", ".join(f"{n} {k}" for k, n in sorted(counts.items())))
    broken = [r for r in rows if r[1] in ("broken", "unmarked-gone")]
    for name, kind, detail in broken:
        print(f"check-citations: {name} is marked {kind.replace('-', ' ')} but {detail}", file=sys.stderr)
    return 1 if broken else 0


if __name__ == "__main__":
    sys.exit(main())
