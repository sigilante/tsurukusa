#!/bin/sh
# Step 6 (OFFLINE.md): the second projection with the offline inner, and the compiler it makes.
#   ./check4.sh nc      the call-free toy (toyra-nc.fs, memo point READ), on cases/ and cases-x/
#   ./check4.sh full    the full toy (toyra.fs, memo points READ EVAL CONCAT), on rung 2's 8 cases
#   ./check4.sh row     the toy with its object stack on the residual stack (toys.fs, step 7),
#                       on rung 2's 8 cases and the 3 of cases-r/ (written for this check)
# For each: bta.py's annotations; mix.py(tl.fs, MAIN, 0, annotations) with the division DIV
# below (capped at CAP seconds, default 1800, under memcap); the compiler compiled by tsk; then
# for each program, the compiler's output against tl.fs's first projection (byte for byte),
# and the compiled program against the toy running the program (on several n; a crash counts
# as agreeing when both crash with the same message, thread ids aside). Prints the interactions
# each took, the compiler and tl.fs, summed.
#
# The division: in tl.fs's state Z (argument 0 of SPEC, ITEM and LIFT), the residual code (1),
# the memo table (2), the pending list (3), the next rid (4), the error (5), the depth of dynamic
# IFs (6), the residual words (8) and the abstract stack's values (9) are dynamic; and REVONTO's
# accumulator (argument 0). Everything else is mix.py's own online choice.
# mix.py lays stacks out with MIX_LAYOUT=4 (step 9); MIX_LAYOUT=0 turns it off.
# GO_ON=1 sets MIX_DIV_GO_ON=1 (faster; `GO_ON=1 MIX_LAYOUT=n ./check4.sh row` is step 9's table).
#
# Needs IVM (the ivm binary), gtimeout, memcap (a local wrapper that caps a job at 4 GB;
# MEMCAP= for none), and for `full` rung 2's case texts in ../out/s5 (made by
# ../run-step5.sh). Takes 3 to 4 minutes a mode (2026-12-08).
set -u
cd "$(dirname "$0")"
IVM=${IVM:-ivm}
T=../../../boot/tsk.iv
DIV=SPEC:0.1,SPEC:0.2,SPEC:0.3,SPEC:0.4,SPEC:0.5,SPEC:0.6,SPEC:0.8,SPEC:0.9
DIV=$DIV,ITEM:0.1,ITEM:0.2,ITEM:0.3,ITEM:0.4,ITEM:0.5,ITEM:0.6,ITEM:0.8,ITEM:0.9
DIV=$DIV,LIFT:0.1,LIFT:0.2,LIFT:0.3,LIFT:0.4,LIFT:0.5,LIFT:0.6,LIFT:0.8,LIFT:0.9,REVONTO:0
case ${1:-nc} in
nc) SUBJ=../toyra-nc.fs MEMO=READ O=out/s6;;
full) SUBJ=../toyra.fs MEMO=READ,EVAL,CONCAT O=out/s6f;;
row) SUBJ=toys.fs MEMO=READ,CALLEE:2:3,ROW=S0/PUSH/POP/S-END,PAIRS=1 O=out/s7
  (cd .. && python3 mktoyra.py > /dev/null); python3 mktoys.py;;
*) echo "usage: check4.sh nc|full|row"; exit 2;;
esac
mkdir -p $O
tot() { awk '/Total/ {gsub(/_/, "", $2); print $2}' "$1"; }
same() { sed -E 's/thread .main. \([0-9]+\)/thread main/' ; }
"$IVM" run --no-stats $T < tl.fs > out/tl.iv
"$IVM" run --no-stats $T < $SUBJ > $O/direct.iv
python3 bta.py $SUBJ $MEMO --enc > $O/ann.txt
start=$(date +%s)
gtimeout ${CAP:-1800} env MIX_TRACE=1 MIX_LAYOUT=${MIX_LAYOUT-4} MIX_DIV=$DIV MIX_DIV_GO_ON=${GO_ON-} ${MEMCAP-memcap} python3 ../../rung2/mix.py tl.fs MAIN 0 $O/ann.txt \
  > $O/comp.fs 2> $O/comp.err
echo "second projection: exit $?, $(( $(date +%s) - start )) s; $(grep '^\\ mix:' $O/comp.fs $O/comp.err | tail -1)"
{ cat $O/comp.fs; echo ': MAIN ( -- ) MAIN-0 ;'; } > $O/compiler.fs
"$IVM" run --no-stats $T < $O/compiler.fs > $O/compiler.iv
if grep -q '^//' $O/compiler.iv; then echo "the compiler does not compile: $(grep '^//' $O/compiler.iv | head -1)"; exit 2; fi
ident=0 differ=0 ok=0 bad=0 cs=0 ls=0
one() {   # program-text-file n...
  f=$1; shift; c=$(basename $f .txt)
  "$IVM" run $O/compiler.iv < $f > $O/c-$c.fs 2> $O/c-$c.st
  (cat $O/ann.txt $f) | "$IVM" run out/tl.iv > $O/l-$c.fs 2> $O/l-$c.st
  cs=$((cs + $(tot $O/c-$c.st))); ls=$((ls + $(tot $O/l-$c.st)))
  if [ -s $O/c-$c.fs ] && cmp -s $O/c-$c.fs $O/l-$c.fs; then ident=$((ident + 1))
  else differ=$((differ + 1)); echo "$c: the compiler's output differs from tl.fs's"; fi
  "$IVM" run --no-stats $T < $O/c-$c.fs > $O/c-$c.iv
  for n in "$@"; do
    a=$( (cat $f; echo $n) | "$IVM" run --no-stats $O/direct.iv 2>&1 | same)
    b=$(echo $n | "$IVM" run --no-stats $O/c-$c.iv 2>&1 | same)
    if [ "$a" = "$b" ]; then ok=$((ok + 1)); else bad=$((bad + 1)); echo "$c on $n: $a (toy) vs $b (compiled)"; fi
  done
}
if [ ${1:-nc} = nc ]; then
  for f in cases/*.txt cases-x/*.txt; do one $f 0 1 3 5 7 12; done
elif [ $1 = row ]; then
  for c in fib evenodd sumsq rotover counter counters twins keepjoin; do
    python3 progtext2.py ../../rung2/cases/$c.fs E > $O/$c.txt
    case $c in counter|counters|twins) one $O/$c.txt 0 3 7;; keepjoin) one $O/$c.txt 0 1 2;;
      *) one $O/$c.txt 0 3 12 20;; esac
  done
  for f in cases-r/*.fs; do c=$(basename $f .fs); python3 progtext2.py $f E > $O/$c.txt; one $O/$c.txt 0 1 5 8 26 100; done
else
  for c in fib evenodd sumsq rotover counter counters twins keepjoin; do
    case $c in counter|counters|twins) one ../out/s5/$c.txt 0 3 7;; keepjoin) one ../out/s5/$c.txt 0 1 2;;
      *) one ../out/s5/$c.txt 0 3 12 20;; esac
  done
fi
echo "compiler's output: $ident same as tl.fs's, $differ differ; compiled runs: $ok agree with the toy, $bad differ"
echo "interactions, summed: compiler $cs, tl.fs $ls"
[ $differ = 0 ] && [ $bad = 0 ]
