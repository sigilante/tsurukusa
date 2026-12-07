#!/bin/sh
# Step 6 check (OFFLINE.md): tlmix.py's first projection of toyra-nc.fs on each call-free case
# runs as toyra-nc.fs runs the case, for n = 0, 3, 7, 12. Needs IVM and ../../../boot/tsk.iv.
# A refusal by tlmix.py (exit 1) is reported and counted wrong. About a minute.
set -u
cd "$(dirname "$0")"
IVM=${IVM:-ivm}
T=../../../boot/tsk.iv
O=out; mkdir -p $O
"$IVM" run --no-stats $T < ../toyra-nc.fs > $O/direct.iv
ok=0 bad=0
for f in cases/*.txt; do
  c=$(basename $f .txt)
  if ! python3 tlmix.py ../toyra-nc.fs READ $f > $O/$c.fs 2> $O/$c.err; then
    echo "$c: $(cat $O/$c.err)"; bad=$((bad + 1)); continue; fi
  "$IVM" run --no-stats $T < $O/$c.fs > $O/$c.iv
  if grep -q '^//' $O/$c.iv; then echo "$c: $(grep '^//' $O/$c.iv | head -1)"; bad=$((bad + 1)); continue; fi
  for n in 0 3 7 12; do
    a=$( (cat $f; echo $n) | "$IVM" run --no-stats $O/direct.iv 2>&1)
    b=$(echo $n | "$IVM" run --no-stats $O/$c.iv 2>&1)
    if [ "$a" = "$b" ]; then ok=$((ok + 1)); else bad=$((bad + 1)); echo "$c on $n: $a (toy) vs $b (residual)"; fi
  done
done
echo "$ok right, $bad wrong"
[ $bad = 0 ]
