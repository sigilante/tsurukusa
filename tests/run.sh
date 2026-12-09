#!/bin/sh
# Usage: tests/run.sh   (VINE, IVM: paths to the binaries; default: on PATH)
# Compiles each tests/*.fs with the seed, refuses any compile error, runs the net on ivm
# (stdin from NAME.in if present), and compares stdout with NAME.out. A test with NAME.err
# must instead be refused: that message, and no net (no line outside // comments). A test with
# NAME.tskonly is L0 the seed does not know; tests/boot.sh checks it against tsk.
set -u
VINE=${VINE:-vine}
IVM=${IVM:-ivm}
for b in "$VINE" "$IVM"; do
  command -v "$b" >/dev/null 2>&1 || { echo "FAIL $b not found (set VINE and IVM)"; exit 1; }
done
cd "$(dirname "$0")/.."
tmp=$(mktemp -d)
trap 'command rm -rf "$tmp"' EXIT
fail=0
for t in tests/*.fs; do
  n=$(basename "$t" .fs)
  if [ -f "tests/$n.tskonly" ]; then echo "known $n: tsk only ($(cat "tests/$n.tskonly"))"; continue; fi
  "$VINE" run seed/tsk0.vi --no-stats < "$t" > "$tmp/$n.iv" 2>&1
  if [ -f "tests/$n.err" ]; then
    # A program the seed must refuse, with the message in NAME.err.
    if [ -s "tests/$n.err" ] && grep -qF "$(cat "tests/$n.err")" "$tmp/$n.iv" && ! grep -qv '^// ' "$tmp/$n.iv"; then
      echo "ok   $n (refused)"; else
      echo "FAIL $n: expected error: $(cat "tests/$n.err")"; head -5 "$tmp/$n.iv"; fail=1; fi
    continue
  fi
  if grep -q '^// error' "$tmp/$n.iv"; then
    echo "FAIL $n: compile"; grep '^// error' "$tmp/$n.iv"; fail=1; continue
  fi
  in=/dev/null; [ -f "tests/$n.in" ] && in="tests/$n.in"
  "$IVM" run --no-stats "$tmp/$n.iv" < "$in" > "$tmp/$n.got" 2>&1
  if cmp -s "$tmp/$n.got" "tests/$n.out"; then
    echo "ok   $n"
  else
    echo "FAIL $n"; diff "tests/$n.out" "$tmp/$n.got" | head -10; fail=1
  fi
done
exit $fail
