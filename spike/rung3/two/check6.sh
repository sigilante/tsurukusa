#!/bin/sh
# Steps 7 to 9 (OFFLINE.md), rung 3's own test: tsk.fs's interpreter (tski.fs, made by mktski.py) as
# the subject, and the generated compiler beside tsk.
#   ./check6.sh py       tlmix.py's first projections: each residual runs as tsk's direct compile
#                        of the same source, with the work of both summed
#   ./check6.sh l0       tl.fs's first projections are tlmix.py's (run py first)
#   ./check6.sh second   mix.py(tl.fs, MAIN, 0, annotated tski.fs): makes out/tsk/comp.fs (CAP, 7200 s)
#   ./check6.sh self     tsk.fs itself as the program: the residual, a tsk, writes the net tsk writes
#                        for tsk.fs (a minute)
#   ./check6.sh selfc    the generated compiler on tsk.fs: its output is tlmix.py's, and is a tsk that
#                        writes tsk's net for tsk.fs (run comp, self first; 2 minutes, 1.3 GB)
#   ./check6.sh comp     the compiler: its output is tlmix.py's for every program (words renamed;
#                        so it runs as py found), and its work beside tsk's (run py, second first)
# The programs: rung 2's cases (reading n), its review programs (progs/), and tests/*.fs; the
# err_* tests, which tsk refuses, must print what tski.fs prints. ONLY=regex picks some (l0 takes
# 1 to 30G interactions a program, so pick; second took 72 minutes with MIX_LAYOUT=4, 31 to 38 without; py 2, comp 2).
# "Is tlmix.py's" (l0, comp): the same definitions, with the same numbers, once each residual word
# NAME-n is renamed Xn; the order of the definitions is not compared. second runs mix.py with
# MIX_DIV_GO_ON=1 (GO_ON= turns it off), MIX_DEEP=200000 and MIX_LAYOUT=4 (step 9; MIX_LAYOUT=0: off).
# comp and selfc test the compiler second last made: after a change to tl.fs, bta.py, mktski.py or
# mix.py, run second again first.
# Needs IVM (the ivm binary), gtimeout (GNU timeout) and memcap (caps a job's memory; MEMCAP= for
# none).
set -u; mode=${1:-py}
cd "$(dirname "$0")"
IVM=${IVM:-ivm}
T=../../../boot/tsk.iv
O=out/tsk; mkdir -p $O/src
SPEC=CALLEE:3:4,ROW=ONIL/OPUSH/OPOP/OEND,PAIRS=1
DIV=REVONTO:0
for w in SPEC ITEM LIFT; do for f in 1 2 3 4 5 6 8 9; do DIV=$DIV,$w:0.$f; done; done
tot() { awk '/Total/ {gsub(/_/, "", $2); print $2}' "$1"; }
norm() { perl -pe 's/\b[A-Z][A-Z0-9?@!~-]*-(\d+)\b/X$1/g' "$1" | sort; }
same() { sed -E 's/thread .main. \([0-9]+\)/thread main/'; }
put() {  # name source-file input-file...: src/NAME.fs, NAME.txt (with RUN), NAME.in.K
  n=$1; command cp -f $2 $O/src/$n.fs; { cat $2; echo; echo RUN; } > $O/src/$n.txt; shift 2; k=0
  for i in "$@"; do command cp -f $i $O/src/$n.in.$k; k=$((k + 1)); done
}
R2=../../rung2
python3 mktski.py > /dev/null || exit 2
command rm -f $O/src/*
for c in fib evenodd sumsq rotover counter counters twins keys grows keepjoin; do
  { cat $R2/cases/$c.fs; echo ': READ ( n -- n ) KEY DUP 48 < IF DROP ELSE 48 - SWAP 10 * + READ THEN ;'
    echo ': MAIN ( -- ) 0 READ E 10 EMIT ;'; } > $O/t.fs
  printf '1\nAB7\n' > $O/i1; printf '7\nAB7\n' > $O/i2; printf '12\nAB7\n' > $O/i3
  put c-$c $O/t.fs $O/i1 $O/i2 $O/i3
done
for p in $R2/progs/*.fs; do
  n=$(basename $p .fs); f=$R2/progs/default.in; [ -f $R2/progs/$n.in ] && f=$R2/progs/$n.in
  k=0; set --; while IFS= read -r l; do printf '%s\n' "$l" > $O/i-$k; set -- "$@" $O/i-$k; k=$((k + 1)); done < $f
  put p-$n $p "$@"
done
for p in ../../../tests/*.fs; do
  n=$(basename $p .fs); : > $O/i0; [ -f ../../../tests/$n.in ] && command cp -f ../../../tests/$n.in $O/i0
  put t-$n $p $O/i0
done
names=$(ls $O/src/*.txt | sed 's#.*/##; s/\.txt$//' | grep -E "${ONLY:-.}")
"$IVM" run --no-stats $T < tski.fs > $O/tski.iv
python3 bta.py tski.fs $SPEC --enc > $O/ann.txt || exit 2
case $mode in
py)
  ok=0 bad=0 rs=0 ds=0 more=0
  for n in $names; do
    if ! gtimeout 300 ${MEMCAP-memcap} python3 tlmix.py tski.fs $SPEC $O/src/$n.txt > $O/$n.fs 2> $O/$n.err; then
      echo "$n: $(grep -v '^memcap' $O/$n.err | tail -1)"; bad=$((bad + 1)); continue; fi
    "$IVM" run --no-stats $T < $O/$n.fs > $O/$n.iv
    if grep -q '^//' $O/$n.iv; then echo "$n: residual refused: $(grep '^//' $O/$n.iv | head -1)"; bad=$((bad + 1)); continue; fi
    "$IVM" run --no-stats $T < $O/src/$n.fs > $O/d-$n.iv
    for i in $O/src/$n.in.*; do
      b=$("$IVM" run $O/$n.iv < $i 2> $O/r.st | od -c)
      case $n in
      t-err_*) a=$(cat $O/src/$n.txt $i | "$IVM" run --no-stats $O/tski.iv 2> /dev/null | od -c);;
      *) a=$("$IVM" run $O/d-$n.iv < $i 2> $O/d.st | od -c)
         r=$(tot $O/r.st) d=$(tot $O/d.st); rs=$((rs + ${r:-0})) ds=$((ds + ${d:-0}))
         if [ ${r:-0} -gt ${d:-0} ]; then more=$((more + 1)); echo "$n: $r interactions, direct $d"; fi;;
      esac
      if [ "$a" = "$b" ]; then ok=$((ok + 1)); else bad=$((bad + 1)); echo "$n on $(basename $i): output differs"; fi
    done
  done
  echo "$(echo $names | wc -w | tr -d ' ') programs: $ok runs right, $bad wrong; interactions, summed: residuals $rs, direct $ds; $more runs cost more than direct"
  [ $bad = 0 ];;
l0)
  "$IVM" run --no-stats $T < tl.fs > out/tl.iv
  ok=0 bad=0 s=0
  for n in $names; do
    cat $O/ann.txt $O/src/$n.txt | gtimeout ${RUNCAP:-900} "$IVM" run out/tl.iv > $O/l-$n.fs 2> $O/l-$n.st
    t=$(tot $O/l-$n.st); s=$((s + ${t:-0}))
    if [ -s $O/l-$n.fs ] && [ "$(norm $O/$n.fs)" = "$(sort $O/l-$n.fs)" ]; then ok=$((ok + 1)); else bad=$((bad + 1)); echo "$n: tl.fs differs from tlmix.py"; fi
  done
  echo "tl.fs: $ok same as tlmix.py's, $bad differ; interactions $s"
  [ $bad = 0 ];;
second)
  start=$(date +%s)
  gtimeout ${CAP:-7200} env MIX_TRACE=1 MIX_LAYOUT=${MIX_LAYOUT-4} MIX_DIV=$DIV MIX_DIV_GO_ON=${GO_ON-1} MIX_DEEP=200000 ${MEMCAP-memcap} python3 $R2/mix.py tl.fs MAIN 0 $O/ann.txt > $O/comp.fs 2> $O/comp.err
  echo "second projection: exit $?, $(( $(date +%s) - start )) s, $(wc -c < $O/comp.fs) bytes; $(grep -a '^\\ mix:\|^mix\|^[A-Z.=+-]*: ' $O/comp.err | tail -1 | cut -c1-200)";;
comp)
  { cat $O/comp.fs; echo ': MAIN ( -- ) MAIN-0 ;'; } > $O/compiler.fs
  "$IVM" run --no-stats $T < $O/compiler.fs > $O/compiler.iv
  if grep -q '^//' $O/compiler.iv; then echo "the compiler does not compile: $(grep '^//' $O/compiler.iv | head -1)"; exit 2; fi
  ok=0 bad=0 cs=0 ts=0
  for n in $names; do
    "$IVM" run $O/compiler.iv < $O/src/$n.txt > $O/c-$n.fs 2> $O/c-$n.st
    "$IVM" run $T < $O/src/$n.fs > /dev/null 2> $O/t-$n.st
    cs=$((cs + $(tot $O/c-$n.st))) ts=$((ts + $(tot $O/t-$n.st)))
    if [ -s $O/c-$n.fs ] && [ "$(norm $O/$n.fs)" = "$(sort $O/c-$n.fs)" ]; then ok=$((ok + 1)); else bad=$((bad + 1)); echo "$n: the compiler differs from tlmix.py"; fi
  done
  echo "compiler: $ok same as tlmix.py's, $bad differ; interactions, summed: compiler $cs, tsk $ts"
  [ $bad = 0 ];;
self)
  { cat ../../../tsk.fs; echo; echo RUN; } > $O/self.txt
  gtimeout 600 ${MEMCAP-memcap} python3 tlmix.py tski.fs $SPEC $O/self.txt > $O/self.fs 2> $O/self.err || { tail -1 $O/self.err; exit 1; }
  "$IVM" run --no-stats $T < $O/self.fs > $O/self.iv
  "$IVM" run $O/self.iv < ../../../tsk.fs > $O/self-a.iv 2> $O/a.st
  "$IVM" run $T < ../../../tsk.fs > $O/self-b.iv 2> $O/b.st
  cmp $O/self-a.iv $O/self-b.iv || exit 1
  echo "self: the residual of tsk.fs writes tsk's net for tsk.fs; interactions $(tot $O/a.st), tsk $(tot $O/b.st)";;
selfc)
  [ -s $O/compiler.iv ] && [ -s $O/self.fs ] || { echo "run comp and self first"; exit 2; }
  gtimeout ${RUNCAP:-900} ${MEMCAP-memcap} sh -c '"$0" run "$1" < "$2"' "$IVM" $O/compiler.iv $O/self.txt > $O/selfc.fs 2> $O/selfc.st || { tail -1 $O/selfc.st; exit 1; }
  [ -s $O/selfc.fs ] && [ "$(norm $O/self.fs)" = "$(sort $O/selfc.fs)" ] || { echo "selfc: the compiler differs from tlmix.py on tsk.fs"; exit 1; }
  "$IVM" run --no-stats $T < $O/selfc.fs > $O/selfc.iv
  "$IVM" run $O/selfc.iv < ../../../tsk.fs > $O/selfc-a.iv 2> $O/a.st
  "$IVM" run $T < ../../../tsk.fs > $O/self-b.iv 2> $O/b.st
  [ -s $O/selfc-a.iv ] && cmp $O/selfc-a.iv $O/self-b.iv || exit 1
  echo "selfc: the compiler on tsk.fs writes what tlmix.py writes, in $(tot $O/selfc.st) interactions; that tsk writes tsk's net for tsk.fs in $(tot $O/a.st), tsk $(tot $O/b.st)";;
*) echo "usage: check6.sh py|l0|second|comp|self|selfc"; exit 2;;
esac
