#!/bin/sh
# Usage: tests/boot.sh   (VINE, IVM: paths to the binaries; default: on PATH)
# The bootstrap, checked:
#   1. the seed compiles tsk.fs to tsk1.iv, and tsk1.iv equals the committed boot/tsk.iv;
#   2. boot/tsk.iv compiles tsk.fs to itself, byte for byte (the fixpoint);
#   3. on every test program the seed accepts, boot/tsk.iv writes exactly the seed's output;
#   4. on every such program, boot/tsk.iv in interpreter mode (source, RUN, input) prints what
#      the compiled program prints: the interpreter against the compiler;
#   5. on every program the seed refuses (NAME.err), boot/tsk.iv writes exactly what the seed
#      writes (the errors, no net), and in interpreter mode prints the same errors and runs nothing.
#      A test with NAME.seedonly is a known divergence (an error only the seed reports): listed,
#      not checked.
#   A test with NAME.tskonly is L0 the seed does not know (a word defined again): it is checked
#   against its golden (NAME.out, or the message in NAME.err) instead of the seed.
# Checks 3 and 4 compare against the seed and the compiled program, not against NAME.out; the
# golden outputs are checked by tests/run.sh (through the seed), so together the two scripts
# tie boot/tsk.iv and its interpreter to the goldens.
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
"$VINE" run seed/tsk0.vi --no-stats < tsk.fs > "$tmp/tsk1.iv"
if cmp -s "$tmp/tsk1.iv" boot/tsk.iv; then echo "ok   seed(tsk.fs) = boot/tsk.iv"; else echo "FAIL seed(tsk.fs) differs from boot/tsk.iv"; fail=1; fi
"$IVM" run --no-stats boot/tsk.iv < tsk.fs > "$tmp/tsk2.iv"
if cmp -s "$tmp/tsk2.iv" boot/tsk.iv; then echo "ok   boot/tsk.iv(tsk.fs) = boot/tsk.iv (fixpoint)"; else echo "FAIL not a fixpoint"; fail=1; fi
for t in tests/*.fs; do
  n=$(basename "$t" .fs)
  [ -f "tests/$n.err" ] && continue
  "$IVM" run --no-stats boot/tsk.iv < "$t" > "$tmp/$n.tsk.iv"
  in=/dev/null; [ -f "tests/$n.in" ] && in="tests/$n.in"
  "$IVM" run --no-stats "$tmp/$n.tsk.iv" < "$in" > "$tmp/$n.compiled.out"
  if [ -f "tests/$n.tskonly" ]; then
    if cmp -s "$tmp/$n.compiled.out" "tests/$n.out"; then echo "ok   $n: tsk only, prints $n.out"; else echo "FAIL $n: tsk's compiled program differs from $n.out"; fail=1; fi
  else
    "$VINE" run seed/tsk0.vi --no-stats < "$t" > "$tmp/$n.seed.iv"
    if cmp -s "$tmp/$n.seed.iv" "$tmp/$n.tsk.iv"; then echo "ok   $n: tsk = seed"; else echo "FAIL $n: tsk differs from seed"; fail=1; fi
  fi
  (cat "$t"; echo; echo RUN; cat "$in") | "$IVM" run --no-stats boot/tsk.iv > "$tmp/$n.interp.out"
  if cmp -s "$tmp/$n.compiled.out" "$tmp/$n.interp.out"; then echo "ok   $n: interpreted = compiled"; else echo "FAIL $n: interpreted differs from compiled"; fail=1; fi
done
for t in tests/*.fs; do
  n=$(basename "$t" .fs)
  [ -f "tests/$n.err" ] || continue
  if [ -f "tests/$n.seedonly" ]; then echo "known $n: seed only ($(cat "tests/$n.seedonly"))"; continue; fi
  "$IVM" run --no-stats boot/tsk.iv < "$t" > "$tmp/$n.tsk.err"
  if [ -f "tests/$n.tskonly" ]; then
    if [ -s "tests/$n.err" ] && grep -qF "$(cat "tests/$n.err")" "$tmp/$n.tsk.err" && ! grep -qv '^// ' "$tmp/$n.tsk.err"; then
      echo "ok   $n: tsk only, refuses"
    else echo "FAIL $n: tsk does not refuse with $n.err"; fail=1; fi
  else
    "$VINE" run seed/tsk0.vi --no-stats < "$t" > "$tmp/$n.seed.err"
    if [ -s "tests/$n.err" ] && grep -qF "$(cat "tests/$n.err")" "$tmp/$n.tsk.err" && cmp -s "$tmp/$n.seed.err" "$tmp/$n.tsk.err"; then
      echo "ok   $n: tsk refuses, as the seed does"
    else echo "FAIL $n: tsk's output differs from the seed's"; fail=1; fi
  fi
  (cat "$t"; echo; echo RUN) | "$IVM" run --no-stats boot/tsk.iv > "$tmp/$n.interp.out"
  if cmp -s "$tmp/$n.interp.out" "$tmp/$n.tsk.err"; then echo "ok   $n: interpreter refuses to run"; else echo "FAIL $n: interpreter ran"; fail=1; fi
done
exit $fail
