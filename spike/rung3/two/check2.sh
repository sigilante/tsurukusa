#!/bin/sh
# Step 6 check (OFFLINE.md): tlmix.py's first projection of the full toy (toyra.fs, memo
# points READ EVAL CONCAT) on rung 2's toy cases (../out/s5/CASE.txt, made by
# ../run-step5.sh) runs as toyra.fs runs the case, on n. Needs IVM, gtimeout and memcap (a
# local 4 GB cap; any equivalent, or none). A refusal by tlmix.py (exit 1) is reported and
# counted wrong. About a minute.
set -u
cd "$(dirname "$0")"
IVM=${IVM:-ivm}
T=../../../boot/tsk.iv
O=out; mkdir -p $O
"$IVM" run --no-stats $T < ../toyra.fs > $O/toyra-direct.iv
ok=0 bad=0
for c in fib evenodd sumsq rotover counter counters twins keepjoin; do
  case $c in counter|counters|twins) ns="0 3 7";; keepjoin) ns="0 1 2";; *) ns="0 3 12 20";; esac
  if ! gtimeout 120 memcap python3 tlmix.py ../toyra.fs READ,EVAL,CONCAT ../out/s5/$c.txt > $O/f-$c.fs 2> $O/f-$c.err; then
    echo "$c: $(tail -1 $O/f-$c.err)"; bad=$((bad + 1)); continue; fi
  "$IVM" run --no-stats $T < $O/f-$c.fs > $O/f-$c.iv
  if grep -q '^//' $O/f-$c.iv; then echo "$c: $(grep '^//' $O/f-$c.iv | head -1)"; bad=$((bad + 1)); continue; fi
  for n in $ns; do
    a=$( (cat ../out/s5/$c.txt; echo $n) | "$IVM" run --no-stats $O/toyra-direct.iv 2>&1)
    b=$(echo $n | "$IVM" run --no-stats $O/f-$c.iv 2>&1)
    if [ "$a" = "$b" ]; then ok=$((ok + 1)); else bad=$((bad + 1)); echo "$c on $n: $a (toy) vs $b (residual)"; fi
  done
done
echo "$ok right, $bad wrong"
[ $bad = 0 ]
