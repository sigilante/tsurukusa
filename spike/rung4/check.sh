#!/bin/sh
# Rung 4 (README.md): mix.fs, the compiler generators made from it, and the fixpoint.
#   ./check.sh first    mix.fs's first projections are tl.fs's, byte for byte (the row toy, 11 programs)
#   ./check.sh cogen    cog0 = tlmix.py(mix.fs, mix.fs); cog1 = cog0(mix.fs), the same definitions;
#                       the test: cog1(mix.fs) is cog1, byte for byte
#   ./check.sh toy      cog1(toy) is tlmix.py(mix.fs, toy); that compiler's output is tl.fs's on the 11
#   ./check.sh tsk      cog1(tsk.fs's interpreter); that compiler's output on rung 3's 63 programs and on
#                       tsk.fs is that of rung 3's generated compiler, and its tsk writes tsk's net
#   ./check.sh all      these, in this order (toy and tsk need cogen's output)
# "mix.fs" as an argument is its annotations, from bta.py with the memo points SPEC below.
# "The same definitions": cmpdefs.py. Needs IVM (the ivm binary), gtimeout, memcap (MEMCAP= for none),
# and rung 3's outputs: ../rung3/two/check4.sh row; check6.sh py, second, comp, self, selfc.
set -u
cd "$(dirname "$0")"
IVM=${IVM:-ivm}
R=../rung3/two
B=../../boot/tsk.iv
O=out; mkdir -p $O
SPEC=REVONTO,.,LIFT,SV=,SVS=,SVH,SVSH,MLOOK,MKZ,BODY,DRIVE,.XS,.CODE,.DEFS,.DEFERS
tot() { awk '/Total/ {gsub(/_/, "", $2); print $2}' "$1"; }
die() { echo "FAIL $*"; exit 1; }
tsk() { "$IVM" run --no-stats $B < $1.fs > $1.iv; [ -s $1.iv ] && ! grep -q '^//' $1.iv || die "$1.fs does not compile: $(head -1 $1.iv)"; }
run() { # net input output: the interactions go to output.st
  gtimeout ${RUNCAP:-900} ${MEMCAP-memcap} sh -c '"$0" run "$1" < "$2"' "$IVM" "$1" "$2" > "$3" 2> "$3.st" || die "$1 on $2: $(tail -1 "$3.st")"
  [ -s "$3" ] && ! grep -q '^// error' "$3" || die "$1 on $2: $(head -1 "$3")"; }
py() { gtimeout 600 ${MEMCAP-memcap} python3 $R/tlmix.py mix.fs $SPEC $1 > $2 2> $2.err || die "tlmix.py: $(tail -1 $2.err)"; }
toys() { for f in $R/out/s7/l-*.fs; do c=$(basename $f .fs); echo ${c#l-}; done; }
python3 $R/bta.py mix.fs $SPEC --enc > $O/ann-mix.txt || exit 2

first() {
  tsk_mix; n=0 a=0 b=0
  for c in $(toys); do
    cat $R/out/s7/ann.txt $R/out/s7/$c.txt > $O/in.txt; run $O/mix.iv $O/in.txt $O/f-$c.fs
    cmp $O/f-$c.fs $R/out/s7/l-$c.fs || die "first: $c"
    n=$((n + 1)) a=$((a + $(tot $O/f-$c.fs.st))) b=$((b + $(tot $R/out/s7/l-$c.st)))
  done
  [ $n = 11 ] || die "first: $n programs, not 11"
  echo "ok   first: $n residuals are tl.fs's; interactions: mix.fs $a, tl.fs $b"
}
tsk_mix() { command cp -f mix.fs $O/mix.fs; tsk $O/mix; }
cogen() {
  py $O/ann-mix.txt $O/cog0.fs; tsk $O/cog0
  run $O/cog0.iv $O/ann-mix.txt $O/cog1.fs; tsk $O/cog1
  python3 cmpdefs.py $O/cog0.fs $O/cog1.fs || die "cogen: cog0 and cog1 differ"
  run $O/cog1.iv $O/ann-mix.txt $O/cog2.fs
  cmp $O/cog1.fs $O/cog2.fs || die "cogen: not a fixpoint"
  echo "ok   cogen: cog1(mix.fs) is cog1, $(wc -c < $O/cog1.fs) bytes, $(tot $O/cog2.fs.st) interactions"
}
toy() {
  py $R/out/s7/ann.txt $O/toyc0.fs
  run $O/cog1.iv $R/out/s7/ann.txt $O/toyc.fs; tsk $O/toyc
  python3 cmpdefs.py $O/toyc0.fs $O/toyc.fs || die "toy: cog1(toy) is not tlmix.py(mix.fs, toy)"
  n=0 a=0
  for c in $(toys); do
    run $O/toyc.iv $R/out/s7/$c.txt $O/t-$c.fs; cmp $O/t-$c.fs $R/out/s7/l-$c.fs || die "toy: $c"
    n=$((n + 1)) a=$((a + $(tot $O/t-$c.fs.st)))
  done
  [ $n = 11 ] || die "toy: $n programs, not 11"
  echo "ok   toy: cog1 took $(tot $O/toyc.fs.st) interactions; compiler $(wc -c < $O/toyc.fs) bytes; its $n outputs are tl.fs's, in $a"
}
tski() {
  run $O/cog1.iv $R/out/tsk/ann.txt $O/tskc.fs; tsk $O/tskc
  n=0 a=0 b=0
  for f in $R/out/tsk/src/*.txt; do
    c=$(basename $f .txt); "$IVM" run $O/tskc.iv < $f > $O/k-$c.fs 2> $O/k-$c.st
    [ -s $O/k-$c.fs ] && cmp $O/k-$c.fs $R/out/tsk/c-$c.fs || die "tsk: $c"
    n=$((n + 1)) a=$((a + $(tot $O/k-$c.st))) b=$((b + $(tot $R/out/tsk/t-$c.st)))
  done
  [ $n = 63 ] || die "tsk: $n programs, not 63"
  echo "ok   tsk: cog1 took $(tot $O/tskc.fs.st) interactions; compiler $(wc -c < $O/tskc.fs) bytes; its $n outputs are rung 3's, in $a, tsk $b"
  run $O/tskc.iv $R/out/tsk/self.txt $O/self.fs; cmp $O/self.fs $R/out/tsk/selfc.fs || die "tsk: tsk.fs"
  tsk $O/self; run $O/self.iv ../../tsk.fs $O/self-net.iv
  cmp $O/self-net.iv $B || die "tsk: the tsk it makes does not write boot/tsk.iv"
  echo "ok   tsk: tsk.fs in $(tot $O/self.fs.st) interactions, as rung 3's; that tsk writes boot/tsk.iv from tsk.fs in $(tot $O/self-net.iv.st)"
}
case ${1:-all} in
first) first;; cogen) cogen;; toy) toy;; tsk) tski;;
all) first; cogen; toy; tski;;
*) echo "usage: check.sh first|cogen|toy|tsk|all"; exit 2;;
esac
