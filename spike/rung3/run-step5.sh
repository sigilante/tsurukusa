#!/bin/sh
# Rung 3, step 5 (OFFLINE.md): the offline route on a second subject, the toy interpreter.
#   ./run-step5.sh first      omix.fs on toyra.fs gives what mix.fs gives on toyr.fs, for each
#                             of rung 2's toy cases (the program as text, progtext.py)
#   ./run-step5.sh second     mix.py on omix.fs and toyra.fs, no length mode, with the division
#                             DIV (capped at CAP seconds, default 1800): makes out/s5/comp.fs
#   ./run-step5.sh check      the compiler second made (run second first): its output against
#                             omix.fs's on each case, and the compiled program against the
#                             case compiled directly (rung 2's CASE-read.fs), on n
# Needs IVM (the ivm binary), gtimeout (GNU coreutils), out/mix.iv (./build.sh), and rung 2's
# toy files in ../rung2/$R2 (default out-fix; spike/rung2/run.sh with O=out-fix makes them).
# SUBJ=toyra-nc PTS='EVAL READ READ ;' runs the call-free toy (the step 5 bisection).
set -u
cd "$(dirname "$0")"
IVM=${IVM:-ivm}
command -v "$IVM" > /dev/null || { echo "no ivm ($IVM); set IVM"; exit 2; }
R2=../rung2/${R2:-out-fix}
T=../../boot/tsk.iv
O=out/s5
mkdir -p $O
CASES=${CASES:-"fib evenodd sumsq rotover counter counters twins keepjoin"}
nval() { case $1 in counter|counters|twins) echo 7;; keepjoin) echo 1;; *) echo 20;; esac; }
tot1() { awk '/Total/ {gsub(/_/, "", $2); print $2}' "$1"; }
python3 mktoyra.py > /dev/null
python3 mktoyra-nc.py > /dev/null
python3 mkomix.py > /dev/null
sed '/^\\ ---- Compiling everything/,$d' ../../tsk.fs > out/omix-full.fs
cat omix.fs >> out/omix-full.fs
"$IVM" run --no-stats $T < out/omix-full.fs > out/omix.iv
if grep -q '^//' out/omix.iv; then echo "omix.fs does not compile"; exit 2; fi
[ -s out/mix.iv ] || { echo "no out/mix.iv: run ./build.sh"; exit 2; }
# SUBJ: the subject (toyra, or toyra-nc for the bisection: no CALL); PTS: its memo points.
SUBJ=${SUBJ:-toyra}
P=${PTS:-'CALL EVAL READ READ ;'}
{ echo "$P"; cat $SUBJ.fs; echo RUN; } > $O/static.txt
{ echo "$P"; cat toyr.fs; echo RUN; } > $O/static0.txt
for c in $CASES; do
  [ -s $R2/$c-toy.fs ] || { echo "no $R2/$c-toy.fs"; exit 2; }
  python3 progtext.py $R2/$c-toy.fs | tr -d '\n' > $O/$c.txt
done
case ${1:-first} in
first)
  ok=0 bad=0 os=0 ms=0
  for c in $CASES; do
    (cat $O/static.txt $O/$c.txt) | gtimeout ${RUNCAP:-300} "$IVM" run -d out/omix.iv > $O/o-$c.fs 2> $O/o-$c.st
    (cat $O/static0.txt $O/$c.txt) | gtimeout ${RUNCAP:-300} "$IVM" run -d out/mix.iv > $O/m-$c.fs 2> $O/m-$c.st
    if [ -s $O/o-$c.fs ] && cmp -s $O/o-$c.fs $O/m-$c.fs && ! grep -q '^//' $O/o-$c.fs; then
      ok=$((ok + 1)); else bad=$((bad + 1)); echo "differs: $c"; fi
    os=$((os + $(tot1 $O/o-$c.st) + 0)); ms=$((ms + $(tot1 $O/m-$c.st) + 0))
  done
  echo "first projection: $ok of $(echo $CASES | wc -w | tr -d ' ') same as mix.fs's"
  echo "interactions, summed: omix.fs $os, mix.fs $ms"
  [ $bad = 0 ]
  ;;
second)
  DIV=${DIV:-READ-ALL:0,REVONTO-IN:0,MK-5:0,ROLL-C:0,PICK-C:0,REVONTO-D:0}
  start=$(date +%s)
  gtimeout ${CAP:-1800} env MIX_DIV=$DIV MIX_JOIN_SHARE=1 MIX_TRACE=1 \
    python3 ../rung2/mix.py out/omix-full.fs MAIN 0 $O/static.txt > $O/comp.fs 2> $O/comp.err
  echo "exit $?, $(( $(date +%s) - start )) s, $(wc -c < $O/comp.fs) bytes out"
  grep '^trace: pass' $O/comp.err | tail -1
  grep -v '^  \|new key\|restart\|^trace: t' $O/comp.err | tail -1
  ;;
check)
  { cat $O/comp.fs; echo ': MAIN ( -- ) MAIN-0 ;'; } > $O/compiler.fs
  "$IVM" run --no-stats $T < $O/compiler.fs > $O/compiler.iv
  if grep -q '^//' $O/compiler.iv; then echo "the compiler does not compile: $(grep '^//' $O/compiler.iv | head -1)"; exit 2; fi
  fail=0 n_ok=0 cs=0 os=0
  for c in $CASES; do
    [ -s $O/o-$c.fs ] && [ $O/o-$c.fs -nt out/omix.iv ] || (cat $O/static.txt $O/$c.txt) | "$IVM" run -d out/omix.iv > $O/o-$c.fs 2> $O/o-$c.st
    "$IVM" run -d $O/compiler.iv < $O/$c.txt > $O/c-$c.fs 2> $O/c-$c.st
    if ! [ -s $O/c-$c.fs ] || ! cmp -s $O/c-$c.fs $O/o-$c.fs; then echo "$c: output differs from omix.fs"; fail=1; continue; fi
    "$IVM" run --no-stats $T < $O/c-$c.fs > $O/c-$c.iv
    "$IVM" run --no-stats $T < $R2/$c-read.fs > $O/d-$c.iv
    n=$(nval $c)
    a=$(printf '%s\n' $n | "$IVM" run --no-stats $O/d-$c.iv 2>&1)
    b=$(printf '%s\n' $n | "$IVM" run --no-stats $O/c-$c.iv 2>&1)
    [ -n "$a" ] && [ "$a" = "$b" ] || { echo "$c on $n: $a (direct) vs $b (compiled)"; fail=1; continue; }
    n_ok=$((n_ok + 1)); cs=$((cs + $(tot1 $O/c-$c.st))); os=$((os + $(tot1 $O/o-$c.st)))
  done
  echo "$n_ok of $(echo $CASES | wc -w | tr -d ' ') cases: compiler's output same as omix.fs's, and compiled runs right"
  echo "interactions, summed: compiler $cs, omix.fs $os"
  exit $fail
  ;;
esac
