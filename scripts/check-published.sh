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

# What this check found, said on the branch rather than only in a log. A red here means the evidence of a green run is
# missing, and the reason has to be readable by whoever comes next - the job log needs admin rights on the repository, so
# a sentence that lives only there is a sentence nobody can read. It is written as a commit on top of what was published,
# with git's plumbing, so no 70 MB installer is checked out to add one line.
verdict=""
record() {
  verdict="$1"
  local idx blob tree parent commit attempt
  for attempt in 1 2 3; do
    if ! git -C "$dir" fetch -q --depth=1 "$url" "$branch" 2>/dev/null; then
      echo "check-published: could not fetch $branch to record what was found" >&2
      return 1
    fi
    idx="$(mktemp)"
    if ! GIT_INDEX_FILE="$idx" git -C "$dir" read-tree FETCH_HEAD 2>/dev/null; then rm -f "$idx"; return 1; fi
    blob="$(printf '%s\n' "$verdict" | git -C "$dir" hash-object -w --stdin)" || { rm -f "$idx"; return 1; }
    if ! GIT_INDEX_FILE="$idx" git -C "$dir" update-index --add \
        --cacheinfo "100644,$blob,runs/${sha}/read-back.txt" 2>/dev/null; then
      rm -f "$idx"; return 1
    fi
    tree="$(GIT_INDEX_FILE="$idx" git -C "$dir" write-tree)" || { rm -f "$idx"; return 1; }
    rm -f "$idx"
    parent="$(git -C "$dir" rev-parse FETCH_HEAD)" || return 1
    commit="$(git -C "$dir" -c user.name="Bilal Meskine" -c user.email="Bilalmesk@users.noreply.github.com" \
      commit-tree "$tree" -p "$parent" -m "read-back for ${sha}: ${verdict}")" || return 1
    if git -C "$dir" push -q "$url" "$commit:$branch" 2>/dev/null; then
      return 0
    fi
    sleep 2
  done
  echo "check-published: could not record what was found on $branch" >&2
  return 1
}

fail() {
  echo "check-published: $1" >&2
  record "failed: $1" || true
  exit 1
}

if ! git -C "$dir" fetch -q --depth=1 "$url" "$branch"; then
  fail "$branch could not be fetched back, so nothing was published"
fi

if ! git -C "$dir" cat-file -e "FETCH_HEAD:runs/${sha}/run.json" 2>/dev/null; then
  fail "$branch has no runs/${sha}/run.json, so this run's evidence is not on it"
fi

# The record has to be this run's, not a file that happens to sit at that path: the commit it names is the one that
# published it.
said="$(git -C "$dir" show "FETCH_HEAD:runs/${sha}/run.json" | python3 -c 'import json,sys; print(json.load(sys.stdin).get("sha",""))')"
if [ "$said" != "$sha" ]; then
  fail "runs/${sha}/run.json says it is '$said'"
fi

# The hash file beside the installer, and the file it names. Three facts, each able to fail on its own: the hash file is
# on the branch, the hash in it is the hash of what this run built, and the bytes under runs/<sha>/ are those same bytes.
if [ -n "$built" ]; then
  name="$(basename "$built")"
  if ! git -C "$dir" cat-file -e "FETCH_HEAD:runs/${sha}/${name}.sha256" 2>/dev/null; then
    fail "$branch has no runs/${sha}/${name}.sha256, so the installer there has no hash to check"
  fi
  if ! git -C "$dir" cat-file -e "FETCH_HEAD:runs/${sha}/INSTALLER.txt" 2>/dev/null; then
    fail "$branch has no runs/${sha}/INSTALLER.txt, so nothing there says what the installer is"
  fi
  said="$(git -C "$dir" show "FETCH_HEAD:runs/${sha}/${name}.sha256" | awk '{print $1}')"
  named="$(git -C "$dir" show "FETCH_HEAD:runs/${sha}/${name}.sha256" | awk '{print $2}' | sed 's/^\*//')"
  real="$(sha256sum "$built" | awk '{print $1}')"
  if [ "$said" != "$real" ]; then
    fail "the hash file says $said but the installer this run built is $real"
  fi
  if [ "$named" != "$name" ]; then
    fail "the hash file names '$named' but the installer is '$name'"
  fi
  served="$(git -C "$dir" cat-file blob "FETCH_HEAD:runs/${sha}/${name}" | sha256sum | awk '{print $1}')"
  if [ "$served" != "$real" ]; then
    fail "the installer under runs/${sha}/ is $served, not the $real this run built"
  fi
  # The prose is read too, because a hash file with the right number and the wrong commit is worse than neither: it is a
  # claim about where the file came from that nobody can check.
  in_text="$(git -C "$dir" show "FETCH_HEAD:runs/${sha}/INSTALLER.txt")"
  for want in "$real" "${sha}" "$name"; do
    if ! printf '%s' "$in_text" | grep -qF "$want"; then
      fail "INSTALLER.txt does not mention '$want'"
    fi
  done
  echo "check-published: the hash beside the installer is $real, the file under runs/${sha}/ hashes to it, and INSTALLER.txt names this run and this installer"
else
  echo "check-published: this run built no installer, so there is no hash file to check"
fi

# The root is the newest run, so it is only read, not required to be this one: another run may have published since.
# What it must do is name the commit it is about. A bare word there is a statement about no tree in particular, and a
# checks/** branch publishing last makes "failed" at the root read as a fault on main - which is the shape of wrong
# answer a stranger acts on. The commit it names must also still be on the branch, or the root points at nothing.
# "skipped" is one of the words: a push that touched nothing the installer builds publishes that word with the commit
# it is about, and a check that refused it would turn the visible skip into a red run - which is the absence this
# whole arrangement exists to remove, wearing a different hat.
root="$(git -C "$dir" show FETCH_HEAD:conclusion.txt 2>/dev/null | head -1 | tr -d '\r' || true)"
root_sha="$(printf '%s' "$root" | sed -nE 's/^(passed|failed|unknown|skipped) @ ([0-9a-f]{7,40}) \(([^()]+)\)$/\2/p')"
if [ -z "$root_sha" ]; then
  fail "the root conclusion does not say which commit it is about, so a reader cannot tell whose run the word belongs to: '${root:-nothing}'"
fi
if ! git -C "$dir" ls-tree --name-only FETCH_HEAD runs/ 2>/dev/null | grep -q "^runs/${root_sha}"; then
  fail "the root names ${root_sha} and the branch holds no runs/${root_sha}/ for it to be about: '$root'"
fi
said="check-published: $branch holds runs/${sha}/run.json for ${sha}; the root says the newest run ended as '${root}'"
echo "$said"
record "passed: $said" || echo "check-published: what this check found could not be recorded on $branch" >&2
