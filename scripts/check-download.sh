#!/usr/bin/env bash
# The front door: the link on the front page has to hand a person the installer this run built.
#
# Every stranger's first action is clicking that link. It can break in ways nothing else notices - the artifact renamed,
# the branch moved, the file replaced by a run that produced nothing - and the page would still say "Download the
# installer" over a link that 404s or serves last night's build. So the link is followed and the bytes are compared with
# the file this run published.
#
# Usage:
#   bash scripts/check-download.sh <the installer this run published> [attempts]
# With no installer (a run that failed to build one) there is nothing to check and this says so.
set -euo pipefail

expected="${1:-}"
attempts="${2:-10}"

# Whether this run is a release decides what "no installer" means. A pull request or an ordinary push that failed to
# build one is a red of its own, and this check has nothing to add; a tag or a release that published no installer is
# the precise failure this exists to catch, and saying so and passing would make it unable to fail on the day it
# matters. RELEASE=0|1 overrides both, so the rule itself can be tried.
on_release="${RELEASE:-}"
if [ -z "$on_release" ]; then
  on_release=0
  case "${GITHUB_REF:-}" in refs/tags/*) on_release=1 ;; esac
  case "${GITHUB_EVENT_NAME:-}" in release) on_release=1 ;; esac
fi

if [ -z "$expected" ] || [ ! -f "$expected" ]; then
  if [ "$on_release" = "1" ]; then
    echo "check-download: this is a release run and it published no installer, so the link on the front page would hand a person whatever was there before" >&2
    exit 1
  fi
  echo "check-download: this run published no installer, so there is no link to check (a release run fails here)"
  exit 0
fi

url="$(grep -o 'https://github.com/[^) ]*Dastur-Setup[^) ]*\.exe' README.md | head -1 || true)"
if [ -z "$url" ]; then
  echo "check-download: README.md names no installer link" >&2
  exit 1
fi

want="$(sha256sum "$expected" | cut -d' ' -f1)"
want_bytes="$(stat -c %s "$expected")"
tmp="$(mktemp)"
trap 'rm -f "$tmp"' EXIT

for attempt in $(seq 1 "$attempts"); do
  code="$(curl -sL -o "$tmp" -w '%{http_code}' "$url" || true)"
  got="$(sha256sum "$tmp" | cut -d' ' -f1)"
  if [ "$code" = "200" ] && [ "$got" = "$want" ]; then
    echo "check-download: $url hands over this run's installer (${want_bytes} bytes, sha256 ${want:0:16}...)"
    exit 0
  fi
  echo "check-download: attempt $attempt of $attempts: the link answered '$code' with sha256 ${got:0:16}..., and this run's file is ${want:0:16}..." >&2
  sleep 6
done

echo "check-download: $url did not hand over this run's installer after $attempts attempts" >&2
exit 1
