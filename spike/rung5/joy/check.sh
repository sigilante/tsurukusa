#!/bin/sh
# A SKIlark back end for rung 5 (README.md, "On SKIlark"). For each case that ends, the compiled L0 program that go.sh
# left in out/ is translated to Joy by l0joy.py and run on SKIlark; it must print the case's want. Run ../check.sh (or
# ../go.sh on the case) first. ./check.sh [tm-first0 while-reverse ...]: those cases only (default: all). Slow (minutes
# a case) and not in CI. Needs SKILARK (a SKIlark checkout; default ~/Code/ski/SKIlark), memcap (MEMCAP= for none)
# and gtimeout (TIMEOUT=timeout on Linux). RUNCAP=seconds a case (default 1800); STEPS=contractions SKIlark may spend
# between two I/O stops (its default is 5,000,000, with no flag to raise it; steps.py sets it).
set -u
J=$(cd "$(dirname "$0")" && pwd); R=$J/..; O=$R/out/joy; mkdir -p $O
SKILARK=${SKILARK:-$HOME/Code/ski/SKIlark}
[ -d "$SKILARK/skilark" ] || { echo "no SKIlark at $SKILARK (set SKILARK)"; exit 1; }
ski="python3 -m skilark"; [ -n "${STEPS:-}" ] && ski="python3 $J/steps.py $STEPS"
want=${*:-$(for c in $R/tm/cases/*.txt $R/while/cases/*.txt; do
  p=$(basename $(dirname $(dirname $c))); echo $p-$(basename $c .txt); done)}
bad=0
for n in $want; do
  p=${n%%-*}; c=$R/$p/cases/${n#*-}.txt; f=$R/out/$n-r.fs
  [ -f $c ] || { echo "FAIL $n: no case $c"; bad=1; continue; }
  w=$(sed -n 's/^\\ want: //p' $c); [ "$w" = "for ever" ] && { echo "skip $n: runs for ever"; continue; }
  [ -n "$w" ] || { echo "FAIL $n: no want: line in $c"; bad=1; continue; }
  [ -s $f ] || { echo "FAIL $n: no $f (run ../go.sh first)"; bad=1; continue; }
  [ $f -nt $c ] && [ $f -nt $R/out/cog1.iv ] || { echo "FAIL $n: $f is older than its case or cog1 (run ../go.sh)"; bad=1; continue; }
  python3 $J/l0joy.py $f > $O/$n.joy || { echo "FAIL $n: l0joy"; bad=1; continue; }
  sed -n 's/^\\ dynamic: //p' $c | tr -d '\n' | od -An -tu1 -v | tr -s ' \n' ' ' > $O/$n.in   # KEY reads numbers
  ( cd "$SKILARK" && ${MEMCAP-memcap} ${TIMEOUT:-gtimeout} ${RUNCAP:-1800} \
      sh -c "$ski"' --form interpreted "$(cat "$0")" < "$1"' $O/$n.joy $O/$n.in ) > $O/$n.all 2>&1; rc=$?
  grep -v '^memcap: ' $O/$n.all > $O/$n.out                                     # memcap's own lines
  # SKIlark ends with "interpreted unfuelled <steps> <final stack>": the stack must be empty (an error shows there)
  got=$(sed '/^interpreted  *unfuelled/,$d' $O/$n.out); steps=$(sed -n 's/^interpreted  *unfuelled  *\([0-9,]*\) *$/\1/p' $O/$n.out)
  if [ "$got" = "$w" ] && [ -n "$steps" ]; then echo "ok   $n: [$got] in $steps SKIlark steps"
  elif [ $rc = 124 ]; then echo "FAIL $n: stopped after ${RUNCAP:-1800} s (RUNCAP)"; bad=1
  else echo "FAIL $n: [$got], want [$w]: $(tail -2 $O/$n.all | tr '\n' ' ')"; bad=1; fi
done
exit $bad
