#!/usr/bin/env bash
# Publish what a run produced to an evidence branch.
#
# The branch root is the newest run, because the download link people are given points at a file there and a link that
# moves under someone mid-download is worse than one that lags. Every run is also kept under runs/<commit>/ for the
# last few commits, because a claim in a document has to point at something a reader can still open: without that,
# each green run destroys the evidence for the one before it and the only record of a proof is someone's memory.
#
# KEEP_ROOT=1 publishes the run under its commit but leaves the root alone. That is for a run that produced nothing
# worth downloading (a failed build must not replace the last installer a person can actually install with nothing) and
# for a run on a checks/** branch, whose build is the program deliberately broken.
#
# CONCLUSION says how the run ended: "passed", "failed", or "skipped" when the push touched nothing the installer
# builds - and anything else when the workflow does not know. "skipped" is a result, not a failure: it says a run
# happened and had nothing to build, which is the fact a trigger-level paths filter used to leave out entirely. It is
# written into the branch three ways - run.json, a conclusion.txt at the root, and the commit message - because a branch
# that only moves on success makes "no change" mean two different things, and the reader then has to guess which. A run
# that finished always moves the branch and always says how it ended.
#
# Two runs can publish at the same moment - a push to main and a checks/** branch land together, and the workflow has no
# way to know. The branch is one ref, so the second push used to be refused and that run's evidence was lost. It is not
# serialised by a concurrency group either: GitHub cancels the *previously pending* job in a group when a newer one
# queues, which loses exactly the middle run of three. So the push is retried here instead, each attempt starting again
# from whatever is on the branch now, and the caller's directory is never written to: this script used to do its work in
# the directory it was handed, which deleted the installer out from under the step that read it back afterwards.
#
# What the prune keeps, and what it will not guess: a record that did not pass is never pruned, a record the document
# cites is never pruned, and a record that does not say how it ended stops the publish rather than being read as a green.
# Its decision is written into the record it publishes, as kept.txt, so it can be read afterwards.
#
# Usage, from the directory holding the files to publish:
#   TOKEN=... GITHUB_REPOSITORY=owner/name GITHUB_SHA=<sha> CONCLUSION=passed|failed \
#     bash scripts/publish-evidence.sh <branch> [keep]
set -euo pipefail

branch="${1:?the evidence branch to publish to}"
keep="${2:-5}"
sha="${GITHUB_SHA:-$(git rev-parse --short HEAD)}"
# EVIDENCE_URL is for trying this script against a scratch repository; CI never sets it.
url="${EVIDENCE_URL:-https://x-access-token:${TOKEN:?a token is needed}@github.com/${GITHUB_REPOSITORY:?the repository is needed}.git}"

# A checkout is not a run: publishing one would put the whole source tree on the evidence branch. The workflows all
# publish from a directory they built for it, so anything that looks like the repository is a mistake worth stopping on.
if [ -d .github ] || [ -d src ]; then
  echo "publish-evidence: run this from the directory holding what the run produced, not from a checkout" >&2
  exit 1
fi

# Nothing but the summary means the artifacts never arrived: publishing that would replace a good root with nothing.
others="$(find . -maxdepth 1 -mindepth 1 ! -name summary.json ! -name README.md ! -name runs ! -name .git | wc -l)"
if [ "$others" -eq 0 ]; then
  echo "publish-evidence: nothing to publish: only the summary was produced" >&2
  exit 1
fi

# What this run produced, held aside before anything else touches the directory.
stage="$(mktemp -d)"
trap 'rm -rf "$stage"' EXIT
for entry in *; do
  case "$entry" in
    runs|.git|README.md) continue ;;
  esac
  cp -a "$entry" "$stage/"
done

stamp="$(date -u +%Y-%m-%dT%H:%M:%SZ)"
conclusion="${CONCLUSION:-unknown}"
# The tree the run was about: main, or the checks/** branch that broke something on purpose. Not the evidence branch this
# publishes to, which is the same name for every run and says nothing about what was tested. GitHub sets GITHUB_REF_NAME
# for every step; SOURCE_BRANCH overrides it for a run outside CI.
source="${SOURCE_BRANCH:-${GITHUB_REF_NAME:-unknown}}"

# One attempt: start from what is on the branch now, put this run's files on it, commit, push. Everything happens in a
# directory of its own, so the files the run produced are still where the run left them when this returns.
attempt_publish() {
  local work="$1"
  (
    set -e
    cd "$work"
    git init -q -b "$branch"
    git config user.name "Bilal Meskine"
    git config user.email "Bilalmesk@users.noreply.github.com"

    # Whatever the previous run left, so the last few runs survive this one. reset, not checkout: a checkout leaves HEAD
    # unborn, so the commit below would be a new root with no parent - which is why every publish used to need a force
    # push, and a force push cannot tell a branch that has not moved from one that moved a second ago, so a run
    # publishing at the same moment was silently dropped. With the previous commit as the parent, an ordinary push lands
    # or is refused, and a refusal is retried on top of whatever is there now.
    git fetch -q --depth=1 "$url" "$branch" || true
    if git rev-parse -q --verify FETCH_HEAD >/dev/null 2>&1; then
      git reset -q --hard FETCH_HEAD
    fi

    mkdir -p "runs/$sha"
    cp -a "$stage/." "runs/$sha/"
    printf '{"sha":"%s","at":"%s","branch":"%s","conclusion":"%s"}\n' "$sha" "$stamp" "$branch" "$conclusion" > "runs/$sha/run.json"

    if [ "${KEEP_ROOT:-0}" != "1" ]; then
      find . -maxdepth 1 -mindepth 1 ! -name runs ! -name .git ! -name README.md -exec rm -rf {} +
      cp -a "$stage/." .
    else
      # The root keeps the last run that had something to download, so this run's own files come back out of it. They are
      # still under runs/<commit>/ where a reader can find them.
      for entry in "$stage"/*; do
        [ -e "$entry" ] || continue
        rm -rf "./$(basename "$entry")"
      done
      # A file this run produced can share its name with the previous run's: put the previous one back rather than
      # leaving a hole where the last good summary or log used to be.
      git checkout -q FETCH_HEAD -- . 2>/dev/null || true
    fi

    cat > README.md <<'DOC'
# What the runner saw

The files at the root of this branch are the **newest run**. Links that point at a file here (the installer, for
instance) keep working because the newest run is always what sits at the root - unless the newest run produced
nothing to download, in which case the last one that did stays there.

Every run is also kept under `runs/<commit>/`, so a number quoted in `docs/STATUS.md` can still be checked after the
next run has landed. `runs/<commit>/run.json` says which commit it was and when it ran.

A run that did not pass is never pruned, however old it gets: a green is superseded by the next green, while a red's
account cannot be reproduced at all - the commit may be gone, the branch it ran on usually is, and the runner's state
certainly is. Only greens are dropped, and only when nothing in `docs/STATUS.md` names their commit, because a record the
document cites must survive or the document and the evidence stop agreeing. If this branch ever gets large enough to
matter, the lever is the document citing fewer specific runs - not this rule keeping fewer cited ones.

What has been checked about that rule, and what has not: it was run against the real record sets on these branches with the
citation list neutralised, and it pruned the old passes while keeping every record that did not pass. That is not a
demonstration that pruning works end to end on a live publish - today a live publish prunes almost nothing, because the
document cites nearly every run it mentions - and it should not be read as one. What is proved end to end is the refusal:
a record that does not say how its run ended stops the publish, names the record, and prunes nothing at all.

An installer is published with its sha256 and its size beside it, in the form `sha256sum -c` reads, and
`INSTALLER.txt` says which commit and which run built it and why this address can be trusted. A link to the root is a
link to the newest run and moves with it; a link under `runs/<commit>/` does not.

Nothing here is hand-written: each workflow publishes what it produced, including the runs that failed. A run that
finished always moves this branch, and `conclusion.txt` at the root says how it ended and which tree it is about -
`passed @ bb976b4 (main)`, `failed @ 34755f2 (checks/selfwindow)`, or `unknown` in place of the word when the workflow
could not tell. The commit is in the line because the root is whichever run published last, on whatever branch, so a bare
word there would be a statement about no tree in particular. Absence of a change therefore means one thing only: the run
is still going.
DOC

    # A cited run is never pruned. The rule used to be "the newest five", and it threw away records that
    # docs/STATUS.md still pointed at: 32 of the 35 checks branches named in that table had no run record left anywhere,
    # so the table was citing things a reader could not open. The count stays, and anything the document names by
    # commit survives it. The document is read from the workspace this job checked out, which is why the path is passed
    # in rather than assumed.
    python3 - "$keep" "${GITHUB_WORKSPACE:-.}/docs/STATUS.md" "runs/$sha" <<'PY'
import glob, json, os, re, shutil, sys

keep = int(sys.argv[1])
# A green is superseded by the next green, so keeping five of them is generous. A red's account cannot be reproduced at
# all: the commit may be gone, the branch it ran on usually is, and the runner's state certainly is. So every record that
# did not pass is kept, with no count on it - fifty small text files are nothing beside the value of one of them a month
# later, and a bound on failures is a bound on the thing that is actually needed. Three reds were pruned off this branch
# on 2026-01-02 before anyone read them (1e2eec0, 959cee3, 52cb5f9) and the only thing left to say about them afterwards
# was that nothing could be said.
cited = set()
try:
    cited = set(re.findall(r"\b[0-9a-f]{7,40}\b", open(sys.argv[2], encoding="utf-8").read()))
except Exception:
    cited = set()

runs = []
unreadable = []
for directory in glob.glob("runs/*"):
    at = ""
    conclusion = ""
    for name in ("run.json", "summary.json"):
        try:
            said = json.load(open(os.path.join(directory, name)))
        except Exception:
            continue
        at = said.get("at", "") or at
        conclusion = said.get("conclusion", "") or conclusion
        if at and conclusion:
            break
    if not conclusion:
        unreadable.append(directory)
    runs.append((at or "0000", directory, conclusion))

# A record that does not say how it ended is not a green, and this will not guess it into one: the whole point of the rule
# above is that a red is never quietly dropped, and a record nobody can classify could be either. Loud, and nothing is
# pruned at all until somebody looks.
if unreadable:
    print("publish-evidence: " + " ".join(unreadable) + " do not say how their run ended, so nothing here can tell a "
          "green from a red. Nothing was pruned; make the record say which it was, or remove it deliberately.",
          file=sys.stderr)
    sys.exit(1)

runs.sort(reverse=True)

kept = []
failures_kept = 0
for position, (_, directory, conclusion) in enumerate(runs):
    sha = os.path.basename(directory)
    if position < keep or any(sha.startswith(word) for word in cited):
        kept.append(directory)
        if conclusion != "passed":
            failures_kept += 1
        continue
    if conclusion != "passed":
        failures_kept += 1
        kept.append(directory)
        continue
    shutil.rmtree(directory, ignore_errors=True)
line = ("kept runs: " + " ".join(kept) + " of " + str(len(runs)) + " with " + str(len(cited)) +
        " cited commit(s) in the document, " + str(failures_kept) + " record(s) that did not pass kept, none pruned")
print(line)
# And the decision is written down where the record keeps it, because a rule about what survives is worth nothing if the
# only account of it is a job log nobody can open afterwards. This run's own record says what this publish kept.
try:
    open(os.path.join(sys.argv[3], "kept.txt"), "w").write(line + "\n")
except Exception as why:
    print("publish-evidence: could not write the kept line into the record: " + str(why), file=sys.stderr)
PY

    # The root says how the newest run ended, and which commit and branch that word is about, before anything else in it:
    # a reader who opens the branch has the answer without parsing a log. It names the commit because the root is the
    # newest run on the branch whatever branch that was, so a bare "failed" left by a checks/** branch reads as a
    # statement about main - a plausible wrong answer, which is worse than no answer at all. It is written last, after a
    # kept root has been put back, so it is always this run's.
    printf '%s @ %s (%s)\n' "$conclusion" "${sha:0:7}" "$source" > conclusion.txt

    git add -A
    case "$conclusion" in
      passed) git commit -qm "evidence for ${sha}: the run PASSED; the newest run at the root, kept under runs/${sha}/" ;;
      failed) git commit -qm "evidence for ${sha}: the run FAILED; the newest run at the root, kept under runs/${sha}/" ;;
      *)      git commit -qm "evidence for ${sha}: the run ended as '${conclusion}'; kept under runs/${sha}/" ;;
    esac
    # Not a force push. A force push is never refused, so it cannot tell the difference between "the branch has not
    # moved" and "another run published in the second since this one fetched it" - and in the second case it silently
    # drops that run's evidence, which is what happened to 395ca9d: its publish job ended success at 00:09:59 and its
    # runs/395ca9d/ was gone from the branch a few minutes later. A plain push is refused in exactly that case, and the
    # retry above starts again from the newer head, so both runs land.
    git push -q "$url" "$branch:$branch"
  )
}

attempt=1
while :; do
  work="$(mktemp -d)"
  if attempt_publish "$work"; then
    rm -rf "$work"
    echo "published ${branch} for ${sha} on attempt ${attempt}"
    exit 0
  fi
  rm -rf "$work"
  if [ "$attempt" -ge 5 ]; then
    echo "publish-evidence: ${branch} was refused ${attempt} times, so this run's evidence is not on it" >&2
    exit 1
  fi
  echo "publish-evidence: attempt ${attempt} did not land; the branch moved, so this run's files go on top of it again" >&2
  attempt=$((attempt + 1))
  sleep 3
done
