#!/bin/sh
# The ladder without the IVM (README.md). l0, a C machine that runs L0 source directly, runs every L0 tool of the
# ladder: tsk.fs, bta.fs, cog1.fs, the compilers cog1 makes, and what they write. Each step's output is L0 or Hedera
# text, and must be what the same step writes on the IVM.
#   ./check.sh          the chain on l0 alone: the tests, tsk.fs writing boot/tsk.iv, rung 4's fixpoints, rung 5's cases
#   IVM=ivm ./check.sh  and each step's output compared byte for byte with the same step on the IVM
# l0 is built here with cc. Output goes to out/, which is emptied first.
set -u
cd "$(dirname "$0")"; L=$(pwd); T=$L/..; R4=$T/spike/rung4; R5=$T/spike/rung5
O=$L/out; command rm -rf $O; mkdir -p $O
cc -O2 -Wall -o $O/l0 l0.c || { echo "FAIL l0.c does not build"; exit 1; }
IVM=${IVM:-}; bad=0; ncmp=0
fail() { echo "FAIL $*"; bad=1; }
[ -n "$IVM" ] || echo "-- IVM not set: l0 alone, nothing is compared with the IVM"
l0() { "$O/l0" "$@"; }
# same name: the l0 output name.out against the IVM's, when IVM is set: net, input
same() {
  [ -n "$IVM" ] || return 0
  "$IVM" run --no-stats "$2" < "$3" > "$1.ivm" 2> "$1.ivm.err" || { fail "$(basename $1): the IVM stops: $(head -1 "$1.ivm.err")"; return; }
  ncmp=$((ncmp + 1))
  cmp -s "$1" "$1.ivm" && echo "ok     the IVM writes the same: $(basename $1)" || fail "$(basename $1): l0 and the IVM differ"; }
tskiv() { "$IVM" run --no-stats $T/boot/tsk.iv < "$1" > "$2" && [ -s "$2" ] && ! grep -q '^//' "$2" || fail "$(basename $1) does not compile on the IVM"; }

echo "-- the tests: each program run on l0, and tsk.fs compiling it on l0"
for t in $T/tests/*.fs; do
  n=$(basename $t .fs); i=/dev/null; [ -f ${t%.fs}.in ] && i=${t%.fs}.in
  if [ -f ${t%.fs}.out ]; then l0 $t < $i > $O/$n.out 2>/dev/null; cmp -s $O/$n.out ${t%.fs}.out && echo "ok   $n runs" || fail "$n: l0 prints other output"; fi
  l0 $T/tsk.fs < $t > $O/$n.iv && same $O/$n.iv $T/boot/tsk.iv $t || fail "$n: tsk.fs on l0"
done

echo "-- tsk.fs on l0 compiles itself to boot/tsk.iv"
l0 -s $T/tsk.fs < $T/tsk.fs > $O/tsk.iv 2> $O/tsk.st && cmp -s $O/tsk.iv $T/boot/tsk.iv && echo "ok   boot/tsk.iv, byte for byte: $(cat $O/tsk.st)" || fail "tsk.fs on l0 does not write boot/tsk.iv"

echo "-- rung 4: bta.fs and cog1.fs on l0"
. $R4/points.sh
{ echo "$SPEC ;" | tr , ' '; cat $R4/mix.fs; } > $O/mix.bin
l0 -s $R4/bta.fs < $O/mix.bin > $O/mix.ann 2> $O/mix.ann.st || fail "bta.fs on mix.fs"
[ -z "$IVM" ] || { tskiv $R4/bta.fs $O/bta.iv; same $O/mix.ann $O/bta.iv $O/mix.bin; }
l0 -s $R4/cog1.fs < $O/mix.ann > $O/cog1.fs 2> $O/cog1.st && cmp -s $O/cog1.fs $R4/cog1.fs && echo "ok   cog1.fs writes itself from mix.fs: $(cat $O/cog1.st)" || fail "cog1.fs does not write itself on l0"
[ -z "$IVM" ] || { tskiv $R4/cog1.fs $O/cog1.iv; same $O/cog1.fs $O/cog1.iv $O/mix.ann; }
cat $T/tsk.fs $R4/tski.fs > $O/tski.fs; { echo "$TSKI ;" | tr , ' '; cat $O/tski.fs; } > $O/tski.bin
l0 $R4/bta.fs < $O/tski.bin > $O/tski.ann || fail "bta.fs on tsk.fs's interpreter"
[ -z "$IVM" ] || same $O/tski.ann $O/bta.iv $O/tski.bin
l0 -s $R4/cog1.fs < $O/tski.ann > $O/comp.fs 2> $O/comp.st && echo "ok   a compiler from tsk.fs's interpreter: $(cat $O/comp.st)" || fail "cog1 on tsk.fs's interpreter"
[ -z "$IVM" ] || same $O/comp.fs $O/cog1.iv $O/tski.ann
{ cat $T/tsk.fs; echo; echo RUN; } > $O/tsk.in
l0 -s $O/comp.fs < $O/tsk.in > $O/gen.fs 2> $O/gen.st && echo "ok   it makes a tsk from tsk.fs: $(cat $O/gen.st)" || fail "the compiler on tsk.fs"
[ -z "$IVM" ] || { tskiv $O/comp.fs $O/comp.iv; same $O/gen.fs $O/comp.iv $O/tsk.in; }
l0 $O/gen.fs < $T/tsk.fs > $O/gen-boot.iv && cmp -s $O/gen-boot.iv $T/boot/tsk.iv && echo "ok   that tsk writes boot/tsk.iv" || fail "the made tsk does not write boot/tsk.iv"
l0 $O/gen.fs < $O/gen.fs > $O/gen-self.iv && l0 $T/tsk.fs < $O/gen.fs > $O/gen-tsk.iv && cmp -s $O/gen-self.iv $O/gen-tsk.iv && echo "ok   and compiles its own source as tsk.fs does" || fail "the made tsk on its own source"

echo "-- rung 5: the Turing machine and WHILE through cog1, on l0"
one() { # subject case
  f=$1; k=${2:-$1}; c=$(basename $k .txt); c=${c%.fs}; s=$O/$(basename $f .fs)-$c
  h() { sed -n "s/^\\\\ $1: //p" $k | tr -d '\n'; }
  spec=$(sed -n "s/^\\\\ spec: //p" $f | tr -d '\n'); h static > $s.in; h dynamic > $s.dyn
  { echo "$spec ;" | tr , ' '; cat $f; } > $s.bin
  l0 $R4/bta.fs < $s.bin > $s.ann && l0 $R4/cog1.fs < $s.ann > $s-c.fs && l0 $s-c.fs < $s.in > $s-r.fs || { fail "$c: the chain"; return; }
  [ -z "$IVM" ] || { same $s.ann $O/bta.iv $s.bin; same $s-c.fs $O/cog1.iv $s.ann; tskiv $s-c.fs $s-c.iv; same $s-r.fs $s-c.iv $s.in; }
  [ "$(h want)" = "for ever" ] && { echo "ok   $c: compiled (not run: it runs for ever)"; return; }
  l0 -s $s-r.fs < $s.dyn > $s.out 2> $s.st || fail "$c: the compiled program stops on l0: $(head -1 $s.st)"
  cat $s.in $s.dyn | l0 -s $f > $s.ref 2> $s.ref.st || fail "$c: the subject stops on l0: $(head -1 $s.ref.st)"
  [ -z "$IVM" ] || { tskiv $s-r.fs $s-r.iv; same $s.out $s-r.iv $s.dyn; }     # the compiled program's run, too
  w=$(h want); { [ -z "$w" ] || [ "$(cat $s.out)" = "$w" ]; } && cmp -s $s.out $s.ref \
    && echo "ok   $c: [$(cat $s.out)]; compiled $(sed 's/l0: \([0-9]*\) operations.*/\1/' $s.st), subject $(sed 's/l0: \([0-9]*\) operations.*/\1/' $s.ref.st) operations" \
    || fail "$c: prints [$(cat $s.out)], the subject [$(cat $s.ref)], want [$w]"
}
one $R5/tm/list.fs
for k in $R5/tm/cases/*.txt; do one $R5/tm/tm.fs $k; done
for k in $R5/while/cases/*.txt; do one $R5/while/while.fs $k; done

[ -z "$IVM" ] || echo "-- $ncmp outputs compared with the IVM's"
[ $bad = 0 ] && echo "all ok" || { echo "some FAIL"; exit 1; }
