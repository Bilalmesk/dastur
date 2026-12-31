#!/usr/bin/env bash
# The rule the workflow states, made into a check: a release is built from a commit whose installer job actually ran.
#
# The root of the evidence branch is what a stranger downloads - the front page's link points at it, and it moves with
# every run on main. The workflow says in its own comment that a release is built from a commit whose installer job
# actually ran, and until now nothing checked it. Two ways it can be false, and neither is visible from the download:
#
#   * the root names a commit whose run skipped, because nothing it builds changed - a real commit, a real word, and no
#     build behind it;
#   * the root names a commit whose run failed, and the file beside it is from an older build that nobody has looked at
#     since.
#
# So the root's INSTALLER.txt is read, the commit it names is looked up, and that commit's own record has to say it
# passed and to hold the installer the root names, byte for byte.
#
# Usage:
#   TOKEN=... GITHUB_REPOSITORY=owner/name bash scripts/check-front-door.sh <branch>
#   EVIDENCE_DIR=/path/to/clone bash scripts/check-front-door.sh <branch>     # a clone to read instead of fetching
set -euo pipefail

branch="${1:?the evidence branch whose root is the front door}"
dir="${EVIDENCE_DIR:-}"
temp=""
if [ -z "$dir" ]; then
  temp="$(mktemp -d)"
  trap 'rm -rf "$temp"' EXIT
  dir="$temp"
  url="${EVIDENCE_URL:-https://x-access-token:${TOKEN:?a token is needed}@github.com/${GITHUB_REPOSITORY:?the repository is needed}.git}"
  git -C "$dir" init -q -b "$branch"
  if ! git -C "$dir" fetch -q --depth=1 "$url" "$branch"; then
    echo "check-front-door: $branch could not be fetched, so the front door could not be read" >&2
    exit 1
  fi
  git -C "$dir" update-ref refs/heads/read FETCH_HEAD
else
  if ! git -C "$dir" rev-parse --verify -q refs/heads/read >/dev/null 2>&1; then
    echo "check-front-door: $dir has no refs/heads/read to read" >&2
    exit 1
  fi
fi
rev=refs/heads/read

# What was examined, printed whether or not it passes: a check that says only "fine" is a check nobody can audit.
examined=0
say() { echo "check-front-door: $1"; }

if ! git -C "$dir" cat-file -e "${rev}:INSTALLER.txt" 2>/dev/null; then
  echo "check-front-door: $branch has no INSTALLER.txt at its root, so the front door says nothing about what it holds" >&2
  exit 1
fi
root_text="$(git -C "$dir" show "${rev}:INSTALLER.txt")"
examined=$((examined + 1))

commit="$(printf '%s\n' "$root_text" | sed -nE 's/^commit:[[:space:]]*([0-9a-f]{7,40})[[:space:]]*$/\1/p' | head -1)"
file="$(printf '%s\n' "$root_text" | sed -nE 's/^file:[[:space:]]*(.+)[[:space:]]*$/\1/p' | head -1)"
hash="$(printf '%s\n' "$root_text" | sed -nE 's/^sha256:[[:space:]]*([0-9a-f]{64})[[:space:]]*$/\1/p' | head -1)"

if [ -z "$commit" ]; then
  echo "check-front-door: the root's INSTALLER.txt names no commit, so the file a stranger downloads belongs to no tree in particular" >&2
  exit 1
fi
if [ -z "$file" ] || [ -z "$hash" ]; then
  echo "check-front-door: the root's INSTALLER.txt names no file or no hash ('file: $file', 'sha256: $hash')" >&2
  exit 1
fi

# The commit's own record. This is the rule: not that the root says a commit, but that the commit's run built something.
if ! git -C "$dir" cat-file -e "${rev}:runs/${commit}/run.json" 2>/dev/null; then
  echo "check-front-door: the root names ${commit} and the branch holds no runs/${commit}/run.json for it, so nothing says that commit was ever built" >&2
  exit 1
fi
examined=$((examined + 1))
conclusion="$(git -C "$dir" show "${rev}:runs/${commit}/run.json" | python3 -c 'import json,sys; print(json.load(sys.stdin).get("conclusion",""))')"
case "$conclusion" in
  passed) ;;
  skipped)
    echo "check-front-door: the root hands a stranger a build of ${commit}, and that commit's installer run skipped - nothing it builds had changed, so no build of it was ever made and this file came from somewhere else" >&2
    exit 1
    ;;
  *)
    echo "check-front-door: the root hands a stranger a build of ${commit}, and that commit's installer run ended as '${conclusion}'" >&2
    exit 1
    ;;
esac

# And the bytes: the file the root names has to be the file that commit's run published, not an older one beside a newer
# label.
if ! git -C "$dir" cat-file -e "${rev}:runs/${commit}/${file}" 2>/dev/null; then
  echo "check-front-door: ${commit}'s run published no ${file}, so the root names a file its own run never made" >&2
  exit 1
fi
examined=$((examined + 1))
served="$(git -C "$dir" cat-file blob "${rev}:runs/${commit}/${file}" | sha256sum | awk '{print $1}')"
if [ "$served" != "$hash" ]; then
  echo "check-front-door: the root says ${hash} and runs/${commit}/${file} is ${served}" >&2
  exit 1
fi

# The root's own word about how that run ended, when it is there: a root that says "failed @ <commit>" while handing out
# that commit's build is two sentences that disagree, and the reader believes the first one they read.
if git -C "$dir" cat-file -e "${rev}:conclusion.txt" 2>/dev/null; then
  examined=$((examined + 1))
  root_said="$(git -C "$dir" show "${rev}:conclusion.txt" | head -1 | tr -d '\r')"
  # The root writes the short commit ("passed @ 8bb34e1 (main)") and INSTALLER.txt writes the whole one, so they are
  # compared as one being the start of the other rather than as two strings that have to be equal.
  root_sha="$(printf '%s' "$root_said" | sed -nE 's/^(passed|failed|unknown|skipped) @ ([0-9a-f]{7,40}) \(([^()]+)\)$/\2/p')"
  case "$root_said" in
    passed\ @\ *) ;;
    *)
      echo "check-front-door: the root hands out ${commit}'s build and its conclusion says '${root_said}', which is not that commit passing" >&2
      exit 1
      ;;
  esac
  if [ -z "$root_sha" ] || [ "${commit#"$root_sha"}" = "$commit" ]; then
    echo "check-front-door: the root's conclusion is about '${root_sha:-no commit}' and the file it hands out was built by ${commit}, so the two sentences disagree" >&2
    exit 1
  fi
fi

if [ "$examined" -lt 4 ]; then
  echo "check-front-door: only ${examined} thing(s) could be examined, which is fewer than this check needs to say anything" >&2
  exit 1
fi

say "the root hands a stranger ${file} (${hash:0:16}...), built by ${commit}, whose own run passed and published exactly those bytes"
