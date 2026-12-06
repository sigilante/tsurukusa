#!/bin/sh
# Rung 3, step 3b: the second projection on micro2.fs, for programs of a given length L.
# Makes the compiler, mix.py(mix.fs, micro2.fs) with the program's L letters dynamic (the
# opt-in modes README step 3b lists), then, for every program of L letters drawn from i d s
# x, checks that
#   1. the compiler's output is, byte for byte, what mix.fs prints for that program (the
#      first projection, on the IVM), and
#   2. that output, compiled, gives what micro2.fs interpreting the program gives, on each n.
# Usage: ./run-step3b.sh L. Needs IVM, and out/mix-full.fs and out/mix.iv (./build.sh).
# Outputs in out/step3b/.
set -u
cd "$(dirname "$0")"
L=${1:-1}
IVM=${IVM:-ivm}
T=../../boot/tsk.iv
O=out/step3b
mkdir -p $O
tot() { awk '/Total/ {gsub(/_/, "", $2); print $2}' "$1"; }
{ echo 'READ READ . . ;'; cat micro2.fs; echo RUN; } > $O/static.txt
start=$(date +%s)
MIX_DYN_LEN=$L MIX_DYN_CHARS=97,122 MIX_DYN_TAIL=';' MIX_JOIN_SHARE=1 \
  python3 ../rung2/mix.py out/mix-full.fs MAIN 0 $O/static.txt > $O/comp$L.fs 2> $O/comp$L.err \
  || { echo "mix.py failed: $(tail -1 $O/comp$L.err)"; exit 2; }
echo "compiler for $L letters: $(wc -c < $O/comp$L.fs) bytes, $(( $(date +%s) - start )) s ($(tail -1 $O/comp$L.err))"
{ cat $O/comp$L.fs; echo ': MAIN ( -- ) MAIN-0 ;'; } > $O/compiler$L.fs
"$IVM" run --no-stats $T < $O/compiler$L.fs > $O/compiler$L.iv
if grep -q '^//' $O/compiler$L.iv; then echo "the compiler does not compile: $(grep '^//' $O/compiler$L.iv | head -1)"; exit 2; fi
"$IVM" run --no-stats $T < micro2.fs > $O/micro2.iv
# all L-letter words over i d s x
progs=$(python3 -c "import itertools; print(' '.join(''.join(t) for t in itertools.product('idsx', repeat=$L)))")
fail=0; n_ok=0; cs=0; ms=0
for p in $progs; do
  printf '%s' "$p" | "$IVM" run -d $O/compiler$L.iv > $O/c-$p.fs 2> $O/c-$p.st
  (cat $O/static.txt; printf '%s;' "$p") | "$IVM" run -d out/mix.iv > $O/m-$p.fs 2> $O/m-$p.st
  if ! cmp -s $O/c-$p.fs $O/m-$p.fs; then echo "$p: output differs from mix.fs"; fail=1; continue; fi
  "$IVM" run --no-stats $T < $O/c-$p.fs > $O/c-$p.iv
  for n in 0 3 12; do
    a=$(printf '%s;%s\n' "$p" $n | "$IVM" run --no-stats $O/micro2.iv)
    b=$(printf '%s\n' $n | "$IVM" run --no-stats $O/c-$p.iv 2>&1)
    [ "$a" = "$b" ] || { echo "$p on $n: $a (micro2) vs $b (compiled)"; fail=1; }
  done
  n_ok=$((n_ok + 1)); cs=$((cs + $(tot $O/c-$p.st))); ms=$((ms + $(tot $O/m-$p.st)))
done
echo "$n_ok programs: output same as mix.fs's, compiled runs checked on n = 0, 3, 12"
echo "interactions, summed: compiler $cs, mix.fs $ms"
exit $fail
