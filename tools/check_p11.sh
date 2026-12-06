#!/bin/bash
set -euo pipefail

root="$(cd "$(dirname "$0")/.." && pwd)"
python="${DESKLOAF_PYTHON:-python3}"
failures=0
has_git=0
if git -C "$root" rev-parse --is-inside-work-tree >/dev/null 2>&1; then
    has_git=1
    before_status="$(git -C "$root" status --porcelain --untracked-files=no)"
    before_index="$(git -C "$root" diff --cached --binary -- .)"
    before_worktree="$(git -C "$root" diff --binary -- .)"
fi

cd "$root"
if ! "$python" tools/test_package_m31.py; then
    echo "FAIL tools/test_package_m31.py" >&2
    failures=1
fi
if ! "$python" -m unittest discover -s tools -v; then
    echo "FAIL Python unittest discovery" >&2
    failures=1
fi

if [[ "$(uname -s)" == "Darwin" && -f "$root/app/test.sh" ]]; then
    if ! DESKLOAF_PYTHON="$python" bash app/test.sh; then
        echo "FAIL native app checks" >&2
        failures=1
    fi
else
    echo "SKIP native AppKit/Swift checks: macOS and app/test.sh sources are required; Python checks above ran on this platform."
fi

if [[ "$has_git" -eq 1 ]]; then
    after_status="$(git -C "$root" status --porcelain --untracked-files=no)"
    after_index="$(git -C "$root" diff --cached --binary -- .)"
    after_worktree="$(git -C "$root" diff --binary -- .)"
    if [[ "$before_status" != "$after_status" || "$before_index" != "$after_index" || "$before_worktree" != "$after_worktree" ]]; then
        echo "Tracked working-tree paths changed during checks:" >&2
        diff -u <(printf '%s\n' "$before_status") <(printf '%s\n' "$after_status") >&2 || true
        diff -u <(printf '%s\n' "$before_index") <(printf '%s\n' "$after_index") >&2 || true
        diff -u <(printf '%s\n' "$before_worktree") <(printf '%s\n' "$after_worktree") >&2 || true
        failures=1
    fi
    echo "PASS tracked status and diff contents unchanged."
else
    echo "SKIP tracked-path guard: this source bundle has no Git metadata."
fi
if [[ "$failures" -ne 0 ]]; then
    exit 1
fi
