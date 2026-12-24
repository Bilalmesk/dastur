#!/usr/bin/env bash
# Read back what the publishing step said it did.
#
# The publishing step is the one part of a run whose failure costs the evidence and leaves nothing behind: a run whose
# checks all passed but whose push was refused shows red with no numbers, and the next person has to guess why. So the
# branch is fetched back and this run's own record is required to be on it. A publisher that failed quietly for any
# reason is the same outcome as one that lost a race, and both are caught here.
#
# And the hash beside the installer is checked the same way, because it is the one thing a stranger runs: a hash file
# that names a different file from the one at that address turns the check a person does into the lie they believe.
#
# Usage, from the workflow's publishing job:
#   TOKEN=... GITHUB_REPOSITORY=owner/name GITHUB_SHA=<sha> \
#     bash scripts/check-published.sh <branch> [installer this run built]
set -euo pipefail

branch="${1:?the evidence branch that was published to}"
built="${2:-}"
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

# The hash file beside the installer, and the file it names. Three facts, each able to fail on its own: the hash file is
# on the branch, the hash in it is the hash of what this run built, and the bytes under runs/<sha>/ are those same bytes.
if [ -n "$built" ]; then
  name="$(basename "$built")"
  if ! git -C "$dir" cat-file -e "FETCH_HEAD:runs/${sha}/${name}.sha256" 2>/dev/null; then
    echo "check-published: $branch has no runs/${sha}/${name}.sha256, so the installer there has no hash to check" >&2
    exit 1
  fi
  if ! git -C "$dir" cat-file -e "FETCH_HEAD:runs/${sha}/INSTALLER.txt" 2>/dev/null; then
    echo "check-published: $branch has no runs/${sha}/INSTALLER.txt, so nothing there says what the installer is" >&2
    exit 1
  fi
  said="$(git -C "$dir" show "FETCH_HEAD:runs/${sha}/${name}.sha256" | awk '{print $1}')"
  named="$(git -C "$dir" show "FETCH_HEAD:runs/${sha}/${name}.sha256" | awk '{print $2}' | sed 's/^\*//')"
  real="$(sha256sum "$built" | awk '{print $1}')"
  if [ "$said" != "$real" ]; then
    echo "check-published: the hash file says $said but the installer this run built is $real" >&2
    exit 1
  fi
  if [ "$named" != "$name" ]; then
    echo "check-published: the hash file names '$named' but the installer is '$name'" >&2
    exit 1
  fi
  served="$(git -C "$dir" cat-file blob "FETCH_HEAD:runs/${sha}/${name}" | sha256sum | awk '{print $1}')"
  if [ "$served" != "$real" ]; then
    echo "check-published: the installer under runs/${sha}/ is $served, not the $real this run built" >&2
    exit 1
  fi
  # The prose is read too, because a hash file with the right number and the wrong commit is worse than neither: it is a
  # claim about where the file came from that nobody can check.
  in_text="$(git -C "$dir" show "FETCH_HEAD:runs/${sha}/INSTALLER.txt")"
  for want in "$real" "${sha}" "$name"; do
    if ! printf '%s' "$in_text" | grep -qF "$want"; then
      echo "check-published: INSTALLER.txt does not mention '$want'" >&2
      exit 1
    fi
  done
  echo "check-published: the hash beside the installer is $real, the file under runs/${sha}/ hashes to it, and INSTALLER.txt names this run and this installer"
else
  echo "check-published: this run built no installer, so there is no hash file to check"
fi

# The root is the newest run, so it is only read, not required to be this one: another run may have published since.
root="$(git -C "$dir" show FETCH_HEAD:conclusion.txt 2>/dev/null | tr -d '[:space:]' || true)"
echo "check-published: $branch holds runs/${sha}/run.json for ${sha}; the root says the newest run ended as '${root:-nothing}'"
