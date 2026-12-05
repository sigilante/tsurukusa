#!/bin/sh
# Rung 3, step 3: the second projection on micro.fs, with the program's length unknown. Not
# reachable as of step 3b (README): mix.py does not produce comp.fs. For a known length, see
# run-step3b.sh. Needs out/micro/comp.fs (defining MAIN-0), the residual of
#   mix.py(mix.fs, "READ READ . . ;" micro.fs RUN)
# with the program text dynamic (see README, step 3): a compiler for micro's language, written
# in L0. For each program below it checks:
#   1. the compiler's output is, character for character, what mix.fs prints for that program
#      (the first projection run on the IVM), and
#   2. that output, compiled, gives what micro.fs interpreting the program gives, on each n.
# It prints the interactions each takes: the compiler against mix.fs (both on the IVM).
# Outputs go to out/micro/. Needs IVM, and out/mix.iv (./build.sh).
set -u
cd "$(dirname "$0")"
IVM=${IVM:-ivm}
T=../../boot/tsk.iv
O=out/micro
tot() { awk '/Total/ {gsub(/_/, "", $2); print $2}' "$1"; }
{ cat $O/comp.fs; echo ': MAIN ( -- ) MAIN-0 ;'; } > $O/compiler.fs
"$IVM" run --no-stats $T < $O/compiler.fs > $O/compiler.iv
if grep -q '^//' $O/compiler.iv; then echo "the compiler does not compile: $(grep '^//' $O/compiler.iv | head -1)"; exit 2; fi
"$IVM" run --no-stats $T < micro.fs > $O/micro.iv
fail=0
for p in '' i d s x iids sdi iiiiiiii dsdsx; do
  name=${p:-empty}
  printf '%s;' "$p" | "$IVM" run -d $O/compiler.iv > $O/c-$name.fs 2> $O/c-$name.st
  (echo 'READ READ . . ;'; cat micro.fs; echo RUN; printf '%s;' "$p") | "$IVM" run -d out/mix.iv > $O/m-$name.fs 2> $O/m-$name.st
  if cmp -s $O/c-$name.fs $O/m-$name.fs; then same=same; else same=DIFFERENT; fail=1; fi
  "$IVM" run --no-stats $T < $O/c-$name.fs > $O/c-$name.iv
  runs=ok
  for n in 0 3 12; do
    a=$(printf '%s;%s\n' "$p" $n | "$IVM" run --no-stats $O/micro.iv)
    b=$(printf '%s\n' $n | "$IVM" run --no-stats $O/c-$name.iv 2>&1)
    [ "$a" = "$b" ] || { runs="FAIL on $n: $a vs $b"; fail=1; }
  done
  printf '%-9s | output vs mix.fs: %-9s | compiled runs: %s | interactions: compiler %s, mix.fs %s\n' \
    "$name" $same "$runs" "$(tot $O/c-$name.st)" "$(tot $O/m-$name.st)"
done
exit $fail
