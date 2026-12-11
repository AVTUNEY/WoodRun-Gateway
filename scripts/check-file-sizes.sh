#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."

fail=0

check() {
  local limit="$1"; shift
  while IFS= read -r -d '' f; do
    local n
    n=$(wc -l < "$f" | tr -d ' ')
    if [ "$n" -gt "$limit" ]; then
      echo "TOO LARGE: $f has $n lines (limit $limit)"
      fail=1
    fi
  done < <(find "$@" -print0 2>/dev/null)
}

prune=(-path '*/bin' -prune -o -path '*/obj' -prune -o)

[ -d src ] && check 500 src "${prune[@]}" -name '*.cs' -type f
[ -d tests ] && check 500 tests "${prune[@]}" -name '*.cs' -type f
[ -d tests ] && check 150 tests "${prune[@]}" \( -name '*.yml' -o -name '*.yaml' \) -type f
check 300 docs -name '*.md' -type f
check 100 . -maxdepth 1 -name 'CLAUDE.md' -type f

if [ "$fail" -ne 0 ]; then
  echo "File size check failed."
  exit 1
fi
echo "File size check passed."
