#!/usr/bin/env bash
# Points this clone at the repository's own hooks. Run once per clone.
set -euo pipefail
root="$(git rev-parse --show-toplevel)"
cd "$root"
git config core.hooksPath scripts/hooks
chmod +x scripts/hooks/* 2>/dev/null || true
echo "hooks installed from scripts/hooks"
