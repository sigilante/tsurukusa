#!/bin/sh
# Usage: IVM=path/to/ivm [VINE=path/to/vine] tests/stages.sh
# Checks every kept compiler in stages/ (see stages/README.md):
#   1. stages/N/tsk.iv compiles stages/N/tsk.fs to itself (fixpoint);
#   2. stages/N/tsk.iv builds stages/N+1/tsk.iv in two generations (line of descent);
#   3. if VINE is set, stages/N/seed.vi compiles stages/N/tsk.fs to stages/N/tsk.iv.
set -u
IVM=${IVM:-ivm}
VINE=${VINE:-}
command -v "$IVM" >/dev/null 2>&1 || { echo "FAIL $IVM not found (set IVM)"; exit 1; }
cd "$(dirname "$0")/.."
tmp=$(mktemp -d)
trap 'command rm -rf "$tmp"' EXIT
fail=0
prev=
for d in $(ls -d stages/[0-9]* | sort -t/ -k2 -n); do
  n=$(basename "$d")
  "$IVM" run --no-stats "$d/tsk.iv" < "$d/tsk.fs" > "$tmp/fix$n.iv"
  if cmp -s "$tmp/fix$n.iv" "$d/tsk.iv"; then echo "ok   stage $n: fixpoint"; else echo "FAIL stage $n: not a fixpoint"; fail=1; fi
  if [ -n "$VINE" ]; then
    "$VINE" run "$d/seed.vi" --no-stats < "$d/tsk.fs" > "$tmp/seed$n.iv"
    if cmp -s "$tmp/seed$n.iv" "$d/tsk.iv"; then echo "ok   stage $n: seed(tsk.fs) = tsk.iv"; else echo "FAIL stage $n: seed output differs"; fail=1; fi
  fi
  if [ -n "$prev" ]; then
    p=$(basename "$prev")
    "$IVM" run --no-stats "$prev/tsk.iv" < "$d/tsk.fs" > "$tmp/g1.iv"
    "$IVM" run --no-stats "$tmp/g1.iv" < "$d/tsk.fs" > "$tmp/g2.iv"
    if cmp -s "$tmp/g2.iv" "$d/tsk.iv"; then echo "ok   stage $p builds stage $n"; else echo "FAIL stage $p does not build stage $n"; fail=1; fi
  fi
  prev=$d
done
last=$(ls -d stages/[0-9]* | sort -t/ -k2 -n | tail -1)
if cmp -s "$last/tsk.iv" boot/tsk.iv && cmp -s "$last/tsk.fs" tsk.fs; then echo "ok   $last is the current boot/tsk.iv and tsk.fs"; else echo "note boot/tsk.iv or tsk.fs has moved past $last (a stage in progress)"; fi
exit $fail
