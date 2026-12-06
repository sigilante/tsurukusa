#!/bin/sh
# Rung 3, steps 4 and 4b (OFFLINE.md): the offline route to the second projection.
#   ./run-step4.sh first      omix.fs on micro2a.fs gives what mix.fs gives on micro2.fs,
#                             for every program of 1-4 letters over idsx
#   ./run-step4.sh second     mix.py on omix.fs and micro2a.fs, no length mode, with the
#                             division DIV below (capped at 30 minutes): makes out/s4/comp.fs
#   ./run-step4.sh check      the compiler second made (run second first), against omix.fs
#                             (its outputs from first are reused if present) and micro2.fs
# Needs IVM (the ivm binary) and gtimeout (GNU coreutils). Builds out/omix.iv (from omix.fs,
# which mkomix.py makes from mix.fs); first also needs out/mix.iv, made by ./build.sh.
set -u
cd "$(dirname "$0")"
IVM=${IVM:-ivm}
command -v "$IVM" > /dev/null || { echo "no ivm ($IVM); set IVM"; exit 2; }
O=out/s4
mkdir -p $O
python3 mkomix.py > /dev/null
sed '/^\\ ---- Compiling everything/,$d' ../../tsk.fs > out/omix-full.fs
cat omix.fs >> out/omix-full.fs
"$IVM" run --no-stats ../../boot/tsk.iv < out/omix-full.fs > out/omix.iv
if grep -q '^//' out/omix.iv; then echo "omix.fs does not compile"; exit 2; fi
{ echo 'READ READ . . ;'; cat micro2a.fs; echo RUN; } > $O/static.txt
{ echo 'READ READ . . ;'; cat micro2.fs; echo RUN; } > $O/static0.txt
progs=$(python3 -c "import itertools; print(' '.join(''.join(t) for L in range(1, 5) for t in itertools.product('idsx', repeat=L)))")
case ${1:-first} in
first)
  ok=0 bad=0
  for p in $progs; do
    (cat $O/static.txt; printf '%s;' "$p") | "$IVM" run -d out/omix.iv > $O/o-$p.fs 2> $O/o-$p.st
    (cat $O/static0.txt; printf '%s;' "$p") | "$IVM" run -d out/mix.iv > $O/m-$p.fs 2> $O/m-$p.st
    if [ -s $O/o-$p.fs ] && cmp -s $O/o-$p.fs $O/m-$p.fs && ! grep -q '^//' $O/o-$p.fs; then ok=$((ok + 1)); else bad=$((bad + 1)); echo "differs: $p"; fi
  done
  # summed over these programs only (check leaves o-*.st files for others in $O)
  tot() { for p in $progs; do cat "$O/$1-$p.st"; done | awk '/Total/ {gsub(/_/, "", $2); s += $2} END {print s}'; }
  echo "first projection: $ok same as mix.fs, $bad differ"
  echo "interactions, summed: omix.fs $(tot o), mix.fs $(tot m)"
  ;;
second)
  # Each entry is needed: without any one of them mix.py refuses or does not finish in 10 min
  # (leave-one-out, OFFLINE.md step 4b). DIV=... overrides.
  DIV=${DIV:-READ-ALL:0,REVONTO-IN:0,MK-5:0,ROLL-C:0,PICK-C:0,REVONTO-D:0}
  start=$(date +%s)
  gtimeout 1800 env MIX_DIV=$DIV MIX_JOIN_SHARE=1 MIX_TRACE=1 \
    python3 ../rung2/mix.py out/omix-full.fs MAIN 0 $O/static.txt > $O/comp.fs 2> $O/comp.err
  echo "exit $?, $(( $(date +%s) - start )) s, $(wc -c < $O/comp.fs) bytes out"
  grep '^trace: pass' $O/comp.err | tail -1
  grep -v '^  \|new key\|restart\|^trace: t' $O/comp.err | tail -1
  ;;
check)
  # The compiler second made: its output against omix.fs's, then that output compiled
  # against micro2.fs interpreting the program, on n = 0, 3, 12. All 340 programs of 1-4
  # letters and 40 random ones of 5-10 letters (seeded).
  T=../../boot/tsk.iv
  { cat $O/comp.fs; echo ': MAIN ( -- ) MAIN-0 ;'; } > $O/compiler.fs
  "$IVM" run --no-stats $T < $O/compiler.fs > $O/compiler.iv
  if grep -q '^//' $O/compiler.iv; then echo "the compiler does not compile: $(grep '^//' $O/compiler.iv | head -1)"; exit 2; fi
  "$IVM" run --no-stats $T < micro2.fs > $O/micro2.iv
  rnd=$(python3 -c "import random; r = random.Random(4); print(' '.join(''.join(r.choice('idsx') for _ in range(r.randint(5, 10))) for _ in range(40)))")
  fail=0 n_ok=0 cs=0 os=0
  tot1() { awk '/Total/ {gsub(/_/, "", $2); print $2}' "$1"; }
  for p in $progs $rnd; do
    # the reference: omix.fs's output, made again unless there and newer than out/omix.iv
    [ -s $O/o-$p.fs ] && [ $O/o-$p.fs -nt out/omix.iv ] || (cat $O/static.txt; printf '%s;' "$p") | "$IVM" run -d out/omix.iv > $O/o-$p.fs 2> $O/o-$p.st
    printf '%s;' "$p" | "$IVM" run -d $O/compiler.iv > $O/c-$p.fs 2> $O/c-$p.st
    if ! [ -s $O/c-$p.fs ] || ! cmp -s $O/c-$p.fs $O/o-$p.fs; then echo "$p: output differs from omix.fs"; fail=1; continue; fi
    "$IVM" run --no-stats $T < $O/c-$p.fs > $O/c-$p.iv
    for n in 0 3 12; do
      a=$(printf '%s;%s\n' "$p" $n | "$IVM" run --no-stats $O/micro2.iv)
      b=$(printf '%s\n' $n | "$IVM" run --no-stats $O/c-$p.iv 2>&1)
      [ -n "$a" ] && [ "$a" = "$b" ] || { echo "$p on $n: $a (micro2) vs $b (compiled)"; fail=1; }
    done
    n_ok=$((n_ok + 1)); cs=$((cs + $(tot1 $O/c-$p.st))); os=$((os + $(tot1 $O/o-$p.st)))
  done
  echo "$n_ok of $(echo $progs $rnd | wc -w | tr -d ' ') programs: compiler's output same as omix.fs's, and compiled runs right on n = 0, 3, 12"
  echo "interactions, summed: compiler $cs, omix.fs $os"
  exit $fail
  ;;
esac
