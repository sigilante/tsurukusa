#!/bin/sh
# Step 7 check (OFFLINE.md): the toy with its object stack on the residual stack (toys.fs, row
# words S0 PUSH POP S-END), on rung 2's 8 cases, by tlmix.py: the residual runs as the toy runs
# the program, and its size and work beside the direct compile (tsk on the case with rung 2's READ,
# the same program reading n); the work is compared on the last n of each case only. Needs IVM
# (the ivm binary), gtimeout (GNU timeout) and memcap (caps a job's memory; MEMCAP= for none).
set -u
cd "$(dirname "$0")"
IVM=${IVM:-ivm}
T=../../../boot/tsk.iv
O=out/row; mkdir -p $O
SPEC=READ,CALLEE:2:3,ROW=S0/PUSH/POP/S-END,PAIRS=${PAIRS:-1}
tot() { awk '/Total/ {gsub(/_/, "", $2); print $2}'; }
(cd .. && python3 mktoyra.py > /dev/null)
python3 mktoys.py
"$IVM" run --no-stats $T < toys.fs > $O/toys.iv
if grep '^//' $O/toys.iv; then exit 2; fi
ok=0 bad=0
for c in fib evenodd sumsq rotover counter counters twins keepjoin; do
  case $c in counter|counters|twins) ns="0 3 7";; keepjoin) ns="0 2 1";; *) ns="0 3 12 20";; esac
  python3 progtext2.py ../../rung2/cases/$c.fs E > $O/$c.txt
  if ! gtimeout 120 ${MEMCAP-memcap} python3 tlmix.py toys.fs $SPEC $O/$c.txt > $O/$c.fs 2> $O/$c.err; then
    echo "$c: $(grep -v memcap $O/$c.err | tail -1)"; bad=$((bad + 1)); continue; fi
  "$IVM" run --no-stats $T < $O/$c.fs > $O/$c.iv
  { cat ../../rung2/cases/$c.fs; echo ': READ ( n -- n ) KEY DUP 48 < IF DROP ELSE 48 - SWAP 10 * + READ THEN ;'
    echo ': MAIN ( -- ) 0 READ E 10 EMIT ;'; } > $O/d-$c.fs
  "$IVM" run --no-stats $T < $O/d-$c.fs > $O/d-$c.iv
  if grep -q '^//' $O/$c.iv; then echo "$c: $(grep '^//' $O/$c.iv | head -1)"; bad=$((bad + 1)); continue; fi
  for n in $ns; do
    a=$( (cat $O/$c.txt; echo $n) | "$IVM" run --no-stats $O/toys.iv 2>&1)
    b=$(echo $n | "$IVM" run --no-stats $O/$c.iv 2>&1)
    if [ "$a" = "$b" ]; then ok=$((ok + 1)); else bad=$((bad + 1)); echo "$c on $n: $a (toy) vs $b (residual)"; fi
  done
  w=$(echo $n | "$IVM" run $O/$c.iv 2>&1 > /dev/null | tot); d=$(echo $n | "$IVM" run $O/d-$c.iv 2>&1 > /dev/null | tot)
  echo "$c on $n: $(wc -c < $O/$c.fs | tr -d ' ') bytes, $w interactions; direct $(wc -c < $O/d-$c.fs | tr -d ' ') bytes, $d"
done
echo "$ok right, $bad wrong"
[ $bad = 0 ]
