#!/usr/bin/env bash
# Publish what a run produced to an evidence branch.
#
# The branch root is the newest run, because the download link people are given points at a file there and a link that
# moves under someone mid-download is worse than one that lags. Every run is also kept under runs/<commit>/ for the
# last few commits, because a claim in a document has to point at something a reader can still open: without that,
# each green run destroys the evidence for the one before it and the only record of a proof is someone's memory.
#
# Usage, from the directory holding the files to publish:
#   TOKEN=... GITHUB_REPOSITORY=owner/name GITHUB_SHA=<sha> bash scripts/publish-evidence.sh <branch> [keep]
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

git init -q -b "$branch"
git config user.name "Bilal Meskine"
git config user.email "Bilalmesk@users.noreply.github.com"

# Whatever the previous run left, so the last few runs survive this one.
git fetch -q --depth=1 "$url" "$branch" || true
git checkout -q FETCH_HEAD -- runs 2>/dev/null || true

mkdir -p "runs/$sha"
for entry in *; do
  case "$entry" in
    runs|.git|README.md) continue ;;
  esac
  cp -a "$entry" "runs/$sha/"
done

stamp="$(date -u +%Y-%m-%dT%H:%M:%SZ)"
printf '{"sha":"%s","at":"%s","branch":"%s"}\n' "$sha" "$stamp" "$branch" > "runs/$sha/run.json"

cat > README.md <<'DOC'
# What the runner saw

The files at the root of this branch are the **newest** run. Links that point at a file here (the installer, for
instance) keep working because the newest run is always what sits at the root.

Every run is also kept under `runs/<commit>/` for the last few commits, so a number quoted in `docs/STATUS.md` can
still be checked after the next run has landed. `runs/<commit>/run.json` says which commit it was and when it ran.

Nothing here is hand-written: each workflow publishes what it produced, including the runs that failed.
DOC

python3 - "$keep" <<'PY'
import glob, json, os, shutil, sys

keep = int(sys.argv[1])
runs = []
for directory in glob.glob("runs/*"):
    at = ""
    for name in ("run.json", "summary.json"):
        try:
            at = json.load(open(os.path.join(directory, name))).get("at", "") or at
        except Exception:
            pass
        if at:
            break
    runs.append((at or "0000", directory))
runs.sort(reverse=True)
for _, directory in runs[keep:]:
    shutil.rmtree(directory, ignore_errors=True)
print("kept runs:", [d for _, d in runs[:keep]])
PY

git add -A
git commit -qm "evidence for ${sha}: the newest run at the root, kept under runs/${sha}/"
git push -q "$url" "$branch:$branch" --force
echo "published ${branch} for ${sha}"
