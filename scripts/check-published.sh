#!/usr/bin/env bash
# Read back what the publishing step said it did.
#
# The publishing step is the one part of a run whose failure costs the evidence and leaves nothing behind: a run whose
# checks all passed but whose push was refused shows red with no numbers, and the next person has to guess why. So the
# branch is fetched back and this run's own record is required to be on it. A publisher that failed quietly for any
# reason is the same outcome as one that lost a race, and both are caught here.
#
# Usage, from the workflow's publishing job:
#   TOKEN=... GITHUB_REPOSITORY=owner/name GITHUB_SHA=<sha> bash scripts/check-published.sh <branch>
set -euo pipefail

branch="${1:?the evidence branch that was published to}"
sha="${GITHUB_SHA:?}"
url="${EVIDENCE_URL:-https://x-access-token:${TOKEN:?a token is needed}@github.com/${GITHUB_REPOSITORY:?the repository is needed}.git}"

dir="$(mktemp -d)"
trap 'rm -rf "$dir"' EXIT
git -C "$dir" init -q -b "$branch"

if ! git -C "$dir" fetch -q --depth=1 "$url" "$branch"; then
  echo "check-published: $branch could not be fetched back, so nothing was published" >&2
  exit 1
fi

if ! git -C "$dir" cat-file -e "FETCH_HEAD:runs/${sha}/run.json" 2>/dev/null; then
  echo "check-published: $branch has no runs/${sha}/run.json, so this run's evidence is not on it" >&2
  exit 1
fi

# The record has to be this run's, not a file that happens to sit at that path: the commit it names is the one that
# published it.
said="$(git -C "$dir" show "FETCH_HEAD:runs/${sha}/run.json" | python3 -c 'import json,sys; print(json.load(sys.stdin).get("sha",""))')"
if [ "$said" != "$sha" ]; then
  echo "check-published: runs/${sha}/run.json says it is '$said'" >&2
  exit 1
fi

# The root is the newest run, so it is only read, not required to be this one: another run may have published since.
root="$(git -C "$dir" show FETCH_HEAD:conclusion.txt 2>/dev/null | tr -d '[:space:]' || true)"
echo "check-published: $branch holds runs/${sha}/run.json for ${sha}; the root says the newest run ended as '${root:-nothing}'"
