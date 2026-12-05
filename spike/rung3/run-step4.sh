#!/bin/sh
# Rung 3, step 4 (OFFLINE.md): the offline first pass.
#   ./run-step4.sh first      omix.fs on micro2a.fs gives what mix.fs gives on micro2.fs,
#                             for every program of 1-4 letters over idsx
#   ./run-step4.sh second     mix.py on omix.fs and micro2a.fs, no length mode, with the
#                             division DIV below (capped at 30 minutes); where it stops
# Needs IVM; builds out/omix.iv (from omix.fs, which mkomix.py makes from mix.fs) and
# out/mix.iv (./build.sh).
set -u
cd "$(dirname "$0")"
IVM=${IVM:-ivm}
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
    if cmp -s $O/o-$p.fs $O/m-$p.fs && ! grep -q '^//' $O/o-$p.fs; then ok=$((ok + 1)); else bad=$((bad + 1)); echo "differs: $p"; fi
  done
  tot() { cat "$@" | awk '/Total/ {gsub(/_/, "", $2); s += $2} END {print s}'; }
  echo "first projection: $ok same as mix.fs, $bad differ"
  echo "interactions, summed: omix.fs $(tot $O/o-*.st), mix.fs $(tot $O/m-*.st)"
  ;;
second)
  DIV=READ-ALL:0,REVONTO-IN:0,REVONTO-IN:1,MK-5:0,ROLL-T:0.2,PICK-T:0.2,REVONTO-D:0,REVONTO-D:1
  start=$(date +%s)
  gtimeout 1800 env MIX_DIV=$DIV MIX_JOIN_SHARE=1 MIX_TRACE=1 \
    python3 ../rung2/mix.py out/omix-full.fs MAIN 0 $O/static.txt > $O/comp.fs 2> $O/comp.err
  echo "exit $?, $(( $(date +%s) - start )) s, $(wc -c < $O/comp.fs) bytes out"
  grep '^trace: pass' $O/comp.err | tail -1
  grep -v '^  \|new key\|restart\|^trace: t' $O/comp.err | tail -1
  ;;
esac
