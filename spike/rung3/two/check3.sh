#!/bin/sh
# Step 6 check (OFFLINE.md): tl.fs, the offline inner in L0, on IVM, gives tlmix.py's residual
# (residual words renamed WORD-k -> Xk, lines in any order; both take pending words last in,
# first out) for the call-free cases and the full toy's cases, and the residual runs as the toy
# runs the program. The runs use tl.fs's
# residual only; tlmix.py's is checked through the comparison. Needs IVM, gtimeout, memcap
# (a local 4 GB cap; any equivalent, or none) and rung 2's case texts in ../out/s5 (made by
# ../run-step5.sh). RUNCAP (tl.fs's cap per case, default 600 s) and CASES (the full toy's
# cases) may be set. About 3 minutes. norm renames tlmix.py's WORD-k to tl.fs's Xk and sorts
# the lines, so the comparison holds up to the order of definitions.
set -u
cd "$(dirname "$0")"
IVM=${IVM:-ivm}
T=../../../boot/tsk.iv
O=out; mkdir -p $O
"$IVM" run --no-stats $T < tl.fs > $O/tl.iv
if grep -q '^//' $O/tl.iv; then echo "tl.fs does not compile: $(grep '^//' $O/tl.iv | head -1)"; exit 2; fi
python3 bta.py ../toyra-nc.fs READ --enc > $O/ann-nc.txt
python3 bta.py ../toyra.fs READ,EVAL,CONCAT --enc > $O/ann-full.txt
"$IVM" run --no-stats $T < ../toyra-nc.fs > $O/direct.iv
"$IVM" run --no-stats $T < ../toyra.fs > $O/toyra-direct.iv
norm() { perl -pe 's/\b[A-Z][A-Z0-9?@!~-]*-(\d+)\b/X$1/g' "$1" | sort; }
same=0 diff=0 ok=0 bad=0 tot=0
one() {   # case-file subject memo ann direct ns
  c=$(basename $1 .txt)
  gtimeout 120 memcap python3 tlmix.py $2 $3 $1 > $O/py-$c.fs 2> $O/py-$c.err || echo "$c: tlmix.py refused: $(tail -1 $O/py-$c.err)"
  (cat $4 $1) | gtimeout ${RUNCAP:-600} "$IVM" run $O/tl.iv > $O/l-$c.fs 2> $O/l-$c.st
  t=$(awk '/Total/ {gsub(/_/, "", $2); print $2}' $O/l-$c.st); tot=$((tot + ${t:-0}))
  if [ "$(norm $O/py-$c.fs)" = "$(norm $O/l-$c.fs)" ] && [ -s $O/l-$c.fs ]; then same=$((same + 1))
  else diff=$((diff + 1)); echo "$c: tl.fs differs from tlmix.py"; fi
  "$IVM" run --no-stats $T < $O/l-$c.fs > $O/l-$c.iv
  for n in $6; do
    a=$( (cat $1; echo $n) | "$IVM" run --no-stats $5 2>&1)
    b=$(echo $n | "$IVM" run --no-stats $O/l-$c.iv 2>&1)
    if [ "$a" = "$b" ]; then ok=$((ok + 1)); else bad=$((bad + 1)); echo "$c on $n: $a (toy) vs $b (residual)"; fi
  done
}
for f in cases/*.txt; do one $f ../toyra-nc.fs READ $O/ann-nc.txt $O/direct.iv "0 3 7 12"; done
for c in ${CASES:-fib evenodd sumsq rotover counter counters twins keepjoin}; do
  case $c in counter|counters|twins) ns="0 3 7";; keepjoin) ns="0 1 2";; *) ns="0 3 12 20";; esac
  one ../out/s5/$c.txt ../toyra.fs READ,EVAL,CONCAT $O/ann-full.txt $O/toyra-direct.iv "$ns"
done
echo "residuals: $same same as tlmix.py's, $diff differ; runs: $ok right, $bad wrong; tl.fs interactions $tot"
[ $diff = 0 ] && [ $bad = 0 ]
