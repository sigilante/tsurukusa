#!/bin/sh
# Rung 3, step 2: check mix.fs (mix written in L0, run on the IVM) on spike/rung2's cases.
#  toy: each case run by the toy interpreter (spike/rung2/toyi.fs, the program quoted by
#       quote.py) with MAIN reading n from the input, specialized by mix.fs with the
#       specialization points "CALL EVAL READ READ" (the toy's callee entry, and READ's
#       loop). The residual is compiled and run on n, against the case compiled directly
#       (READ plus the case, as spike/rung2/run.sh part 2 builds it).
# A residual whose output differs, or that costs more interactions than the direct compile,
# is a FAIL. Needs spike/rung2/run.sh to have been run (it writes ../rung2/out/).
# Outputs go to out/. Needs IVM.
set -u
cd "$(dirname "$0")"
IVM=${IVM:-ivm}
T=../../boot/tsk.iv
[ -n "${NOBUILD:-}" ] || ./build.sh >/dev/null || { echo "mix.fs does not build"; exit 2; }
fail=0
R=': READ ( n -- n ) KEY DUP 48 < IF DROP ELSE 48 - SWAP 10 * + READ THEN ;'
nval() { case $1 in counter|counters|twins) echo 7;; *) echo 20;; esac; }
tot() { awk '/Total/ {gsub(/_/, "", $2); print $2}' "$1"; }
for c in fib evenodd sumsq rotover counter counters twins; do
  n=$(nval $c)
  { grep -v '^: MAIN ' ../rung2/out/$c-toy.fs; echo "$R"; echo ': MAIN ( -- ) 0 READ GO 10 EMIT ;'; } > out/toy-$c.fs
  (echo 'CALL EVAL READ READ ;'; cat out/toy-$c.fs; echo RUN) | "$IVM" run -d out/mix.iv > out/toy-$c-resid.fs 2> out/toy-$c.mixstats
  "$IVM" run --no-stats $T < out/toy-$c-resid.fs > out/toy-$c-resid.iv
  "$IVM" run --no-stats $T < ../rung2/out/$c-read.fs > out/$c-direct.iv
  if grep -q '^//' out/toy-$c-resid.iv; then r="residual rejected: $(grep '^//' out/toy-$c-resid.iv | head -1)"; rt=0
  else r=$(printf "$n\n" | "$IVM" run -d out/toy-$c-resid.iv 2> out/toy-$c-resid.st | tr '\n' '/'); rt=$(tot out/toy-$c-resid.st); fi
  d=$(printf "$n\n" | "$IVM" run -d out/$c-direct.iv 2> out/$c-direct.st | tr '\n' '/'); dt=$(tot out/$c-direct.st)
  m=$(tot out/toy-$c.mixstats)
  if [ "$r" != "$d" ]; then s="FAIL (output)"; fail=1
  elif [ "$rt" -gt "$dt" ]; then s="FAIL (cost)"; fail=1
  else s="ok  "; fi
  printf '%s %-9s | direct: %s %s | mix.fs residual: %s %s | mix.fs run: %s\n' "$s" $c "$d" $dt "$r" $rt $m
done
# tsk: with TSK=1, also each case's source (as spike/rung2/run.sh part 2 builds it, READ
# included) as static input to the rung-1 interpreter tsk.fs, specialized by mix.fs with the
# point "N-RUN EVAL"; the residual is run on "n AB7", against the direct compile. Minutes per
# case: mix.fs simulates tsk's parser and checker on the source.
if [ -n "${TSK:-}" ]; then
  for c in ${TSK_CASES:-fib evenodd sumsq rotover counter counters twins keys}; do
    n=$(nval $c); [ $c = keys ] && n=20
    (echo 'N-RUN EVAL ;'; cat ../../tsk.fs; echo RUN; cat ../rung2/out/$c-static.txt) > out/tsk-$c.in
    "$IVM" run -d out/mix.iv < out/tsk-$c.in > out/tsk-$c-resid.fs 2> out/tsk-$c.mixstats
    "$IVM" run --no-stats $T < out/tsk-$c-resid.fs > out/tsk-$c-resid.iv
    "$IVM" run --no-stats $T < ../rung2/out/$c-read.fs > out/$c-direct.iv
    if grep -q '^//' out/tsk-$c-resid.iv; then r="residual rejected"; rt=0
    else r=$(printf "$n\nAB7\n" | "$IVM" run -d out/tsk-$c-resid.iv 2> out/tsk-$c-resid.st | tr '\n' '/'); rt=$(tot out/tsk-$c-resid.st); fi
    d=$(printf "$n\nAB7\n" | "$IVM" run -d out/$c-direct.iv 2> out/$c-direct2.st | tr '\n' '/'); dt=$(tot out/$c-direct2.st)
    m=$(tot out/tsk-$c.mixstats)
    if [ "$r" != "$d" ]; then s="FAIL (output)"; fail=1
    elif [ "$rt" -gt "$dt" ]; then s="FAIL (cost)"; fail=1
    else s="ok  "; fi
    printf '%s tsk:%-9s | direct: %s %s | mix.fs residual: %s %s | mix.fs run: %s\n' "$s" $c "$d" $dt "$r" $rt $m
  done
fi
exit $fail
