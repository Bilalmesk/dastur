#!/usr/bin/env bash
# Build, test, then push - one command, in that order, with no gap between them.
#
# A pre-push hook would be better, because it cannot be forgotten, but this clone's git does not run hooks at all (a
# probe hook that only wrote a file never ran). So the guarantee lives here: the push is the last line of this script
# and it is not reached unless the build and the tests have both passed.
#
# Usage: scripts/land.sh [git push arguments]
set -euo pipefail

root="$(git rev-parse --show-toplevel)"
cd "$root"

dotnet_bin="${DOTNET:-}"
if [ -z "$dotnet_bin" ]; then
  for candidate in "$HOME/.dotnet/dotnet" "/usr/share/dotnet/dotnet" "/usr/lib/dotnet/dotnet"; do
    [ -x "$candidate" ] && dotnet_bin="$candidate" && break
  done
fi
[ -n "$dotnet_bin" ] || dotnet_bin="$(command -v dotnet || true)"
[ -n "$dotnet_bin" ] || { echo "land: no dotnet found; nothing will be pushed" >&2; exit 1; }

echo "land: checking the workflows"
python3 scripts/check-workflows.py
# And that a step's exit status comes from the command the step is about, not from the thing that formatted its output:
# main was green at 1fd3d2f with an engine test failed inside it, because every logic step ended in `| tee`.
python3 scripts/check-step-status.py
# The strings sweep runs before the build for the same reason it runs first on the runner: a key nothing asks for, or a
# sentence the page asks for that no table holds, is cheaper to catch here than after a Windows job.
python3 scripts/check-strings-reachable.py
# Every sentence carries the moment it is shown. The rule - a sentence may only assert what is true of this ask, at this
# moment, for this control - lived in a comment next to one helper, and the next string written will not read it. The
# table now holds the answer, and this is what keeps it there.
python3 scripts/check-string-notes.py
# The list a person reads before the sentences ship: if the table has moved and the list has not, the list is a document about
# an app that no longer exists, and the next review reads sentences the window does not say.
python3 scripts/arabic-list.py --check
# And the values inside those sentences: a name or a count pasted into an Arabic frame is a sentence that reads wrong
# while every other check passes, so the mark that keeps it its own direction is a rule here rather than a habit.
python3 scripts/check-arabic-marks.py
# And the words that make the Ask view stop before it changes something: they are a safety net in both languages now, and
# they are also a list a person reads before it ships. Two copies drift, so the app and the document are compared here.
python3 scripts/check-destructive-words.py

# And the branches STATUS.md names: a document that points at branches rots silently, so a row marked as a live record
# must still open, and a row nobody marked as history must not point at a branch that is gone. A quoted row whose branch
# has been deleted is the practice working, not a fault - the red is in the document and the branch was its artifact.
python3 scripts/check-citations.py

echo "land: building"
"$dotnet_bin" build Dastur.sln -v minimal

echo "land: testing"
"$dotnet_bin" test tests/Dastur.Core.Tests/Dastur.Core.Tests.csproj -v minimal

echo "land: green, pushing"
if [ "$#" -gt 0 ]; then
  git push "$@"
else
  git push origin HEAD:main
fi
