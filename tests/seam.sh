#!/bin/sh
# Usage: IVM=path/to/ivm tests/seam.sh
# Checks the split of tsk.fs into the language (Part 1) and the IVM target (Part 2) (DESIGN.md,
# "Where the IVM begins"):
#   1. Part 1 spells no IVM name (no "ivm:", "vi:", "iv:", "root:io" and no lowering word L-...);
#   2. Part 1 declares the five contract words with DEFER, and Part 2 defines each of them;
#   3. Part 1 with a target that compiles nothing is an interpreter: on every test program it
#      prints what boot/tsk.iv's interpreter prints, and given no RUN it writes no net.
set -u
IVM=${IVM:-ivm}
command -v "$IVM" >/dev/null 2>&1 || { echo "FAIL $IVM not found (set IVM)"; exit 1; }
cd "$(dirname "$0")/.."
tmp=$(mktemp -d)
trap 'command rm -rf "$tmp"' EXIT
fail=0
banner='^\\ ==== Part 2:'
grep -q "$banner" tsk.fs || { echo "FAIL tsk.fs has no Part 2 banner"; exit 1; }
sed "/$banner/,\$d" tsk.fs > "$tmp/lang.fs"
sed -n "/$banner/,\$p" tsk.fs > "$tmp/ivm.fs"

if grep -v '^ *\\' "$tmp/lang.fs" | grep -n 'ivm:\|vi:\|iv:\|root:io\|\bL-[A-Z]' ; then
  echo "FAIL Part 1 spells an IVM name (above)"; fail=1
else echo "ok   Part 1 spells no IVM name"; fi

contract="W-TAKE W-STEP W-IF W-END COMPILE-ALL"
for w in $contract; do
  grep -q "^DEFER $w " "$tmp/lang.fs" || { echo "FAIL Part 1 does not DEFER $w"; fail=1; }
  grep -q "^: $w " "$tmp/ivm.fs" || { echo "FAIL Part 2 does not define $w"; fail=1; }
done
[ $fail = 0 ] && echo "ok   the contract: $contract"

# A target that compiles nothing. Its effects are the contract's.
cat "$tmp/lang.fs" - > "$tmp/bare.fs" <<'EOF'
: W-TAKE ( C -- C item f ) 0 0 ;
: W-STEP ( C item -- C ) DROP ;
: W-IF ( C TE -- C ) DROP ;
: W-END ( C -- C ) ;
: COMPILE-ALL ( defs A -- ) DROP DROP ;
EOF
"$IVM" run --no-stats boot/tsk.iv < "$tmp/bare.fs" > "$tmp/bare.iv"
if grep -q '^iv:main' "$tmp/bare.iv"; then echo "ok   Part 1 with a bare target compiles"
else echo "FAIL Part 1 with a bare target does not compile:"; head -5 "$tmp/bare.iv"; exit 1; fi
n=0
for t in tests/*.fs; do
  b=$(basename "$t" .fs)
  in=/dev/null; [ -f "tests/$b.in" ] && in="tests/$b.in"
  (cat "$t"; echo; echo RUN; cat "$in") | "$IVM" run --no-stats boot/tsk.iv > "$tmp/$b.full"
  (cat "$t"; echo; echo RUN; cat "$in") | "$IVM" run --no-stats "$tmp/bare.iv" > "$tmp/$b.bare"
  if cmp -s "$tmp/$b.full" "$tmp/$b.bare"; then n=$((n + 1)); else echo "FAIL $b: the bare interpreter differs"; fail=1; fi
  "$IVM" run --no-stats "$tmp/bare.iv" < "$t" > "$tmp/$b.net"
  if grep -qv '^// ' "$tmp/$b.net"; then echo "FAIL $b: the bare target wrote a net"; fail=1; fi
done
[ $fail = 0 ] && echo "ok   $n test programs: Part 1 alone interprets them as boot/tsk.iv does, and writes no net"
exit $fail
