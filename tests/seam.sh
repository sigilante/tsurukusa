#!/bin/sh
# Usage: IVM=path/to/ivm tests/seam.sh
# Checks the split of tsk.fs into the language (Part 1) and the IVM target (Part 2) (DESIGN.md,
# "Where the IVM begins"):
#   1. no IVM name appears literally in Part 1's code ("ivm:", "vi:", "iv:", "root:io", "tsk:",
#      or a lowering word L-...);
#   2. Part 1 declares the five contract words with DEFER, and Part 2 defines each of them;
#   3. Part 2 defines no word that Part 1 defines (a word defined again replaces its body for
#      every caller, so Part 2 could change the language silently);
#   4. Part 1 with a target that compiles nothing is an interpreter: on every test program it
#      prints what tsk.fs's interpreter prints (tsk.fs as it is now, compiled by boot/tsk.iv);
#      it writes nothing for a program tsk.fs compiles, and the same errors for one it refuses.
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

if grep -v '^ *\\' "$tmp/lang.fs" | grep -n 'ivm:\|vi:\|iv:\|root:io\|tsk:\|\bL-[A-Z]' ; then
  echo "FAIL Part 1 spells an IVM name (above)"; fail=1
else echo "ok   no IVM name appears in Part 1's code"; fi

contract="W-TAKE W-STEP W-IF W-END COMPILE-ALL"
bad=0
for w in $contract; do
  grep -q "^DEFER $w " "$tmp/lang.fs" || { echo "FAIL Part 1 does not DEFER $w"; bad=1; }
  grep -q "^: $w " "$tmp/ivm.fs" || { echo "FAIL Part 2 does not define $w"; bad=1; }
done
[ $bad = 0 ] && echo "ok   the contract: $contract" || fail=1

sed -n 's/^: \([^ ]*\) .*/\1/p' "$tmp/lang.fs" | sort -u > "$tmp/lang.names"
sed -n 's/^: \([^ ]*\) .*/\1/p' "$tmp/ivm.fs" | sort -u > "$tmp/ivm.names"
both=$(comm -12 "$tmp/lang.names" "$tmp/ivm.names")
if [ -n "$both" ]; then echo "FAIL Part 2 defines again words of Part 1:" $both; fail=1
else echo "ok   Part 2 defines none of Part 1's words"; fi

run() { # run NET INPUT OUT: ivm must succeed
  "$IVM" run --no-stats "$1" < "$2" > "$3" || { echo "FAIL ivm failed: $1 < $2"; fail=1; }
}
# A target that compiles nothing. Its effects are the contract's.
cat "$tmp/lang.fs" - > "$tmp/bare.fs" <<'EOF'
: W-TAKE ( C -- C item f ) 0 0 ;
: W-STEP ( C item -- C ) DROP ;
: W-IF ( C TE -- C ) DROP ;
: W-END ( C -- C ) ;
: COMPILE-ALL ( defs A -- ) DROP DROP ;
EOF
run boot/tsk.iv tsk.fs "$tmp/tsk.iv"
run boot/tsk.iv "$tmp/bare.fs" "$tmp/bare.iv"
for f in tsk bare; do
  grep -q '^iv:main' "$tmp/$f.iv" || { echo "FAIL $f.fs does not compile:"; head -5 "$tmp/$f.iv"; exit 1; }
done
echo "ok   tsk.fs, and Part 1 with a bare target, compile"
n=0
for t in tests/*.fs; do
  b=$(basename "$t" .fs)
  in=/dev/null; [ -f "tests/$b.in" ] && in="tests/$b.in"
  (cat "$t"; echo; echo RUN; cat "$in") > "$tmp/$b.src"
  run "$tmp/tsk.iv" "$tmp/$b.src" "$tmp/$b.full"
  run "$tmp/bare.iv" "$tmp/$b.src" "$tmp/$b.bare"
  ok=1
  cmp -s "$tmp/$b.full" "$tmp/$b.bare" || { echo "FAIL $b: the bare interpreter differs"; ok=0; }
  run "$tmp/bare.iv" "$t" "$tmp/$b.net"
  run "$tmp/tsk.iv" "$t" "$tmp/$b.tsk"
  if ! grep -q '^iv:main' "$tmp/$b.tsk"; then # tsk.fs refuses it
    cmp -s "$tmp/$b.tsk" "$tmp/$b.net" || { echo "FAIL $b: the bare target's errors differ"; ok=0; }
  else
    [ -s "$tmp/$b.net" ] && { echo "FAIL $b: the bare target wrote something"; ok=0; }
  fi
  [ $ok = 1 ] && n=$((n + 1)) || fail=1
done
[ $fail = 0 ] && echo "ok   $n test programs: Part 1 alone interprets them as tsk.fs does, and writes no net"
exit $fail
