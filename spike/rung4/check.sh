#!/bin/sh
# Rung 4 (README.md): mix.fs, the compiler generators made from it, and the fixpoint. (build.sh is the part without Python.)
#   ./check.sh first    mix.fs's first projections are tl.fs's, byte for byte (the row toy, 11 programs)
#   ./check.sh cogen    cog0 = tlmix.py(mix.fs, mix.fs); cog1 = cog0(mix.fs), the same definitions;
#                       the test: cog1(mix.fs) is cog1, byte for byte; and that the test can fail: cog1
#                       with one token changed does not reproduce itself; and the seed cog1.fs is that cog1
#   ./check.sh toy      cog1(toy) is tlmix.py(mix.fs, toy); that compiler's output is tl.fs's on the 11
#   ./check.sh small    the small subjects of cases/, chosen so that forcing an IF of mix.fs to one side changes
#                       some output (README.md): mix.fs's residual is tl.fs's, byte for byte, and tlmix.py's
#                       (the same definitions); so is that of the compiler cog1 makes; and the residual
#                       prints what the subject does. A case's first lines give its memo points, its
#                       inputs, and the error all must print, if any
#   ./check.sh tsk      cog1(tsk.fs's interpreter), from bta.fs's annotations (so for toy); that compiler's output on rung 3's 63 programs and on
#                       tsk.fs is that of rung 3's generated compiler, and its tsk writes tsk's net
#   ./check.sh bta      bta.fs, the analysis in L0, writes bta.py's annotations, byte for byte: of mix.fs, rung 3's
#                       toyra-nc.fs and toyra.fs, the row toy, tsk.fs's interpreter, bta.fs, and the cases without PAIRS=2; it refuses the programs of
#                       refused/, as bta.py does (but for limit-*, which bta.py takes); and cog1, given bta.fs's annotations of mix.fs, writes cog1
#   ./check.sh all      first, cogen, toy, small, bta, tsk (all but first need cogen's output, for this mix.fs)
# "mix.fs" as an argument is its annotations, from bta.py with the memo points SPEC of points.sh.
# "The same definitions": cmpdefs.py. Every mode needs python3, if only for that. Needs IVM (the ivm binary, built from Vine; see the top README),
# gtimeout (GNU timeout) and memcap (a local wrapper that caps a job's memory; MEMCAP= for none). A run is
# stopped after RUNCAP seconds (900). All of it takes about 9 minutes, 0.7 GB.
# What it compares with is rung 3's output, which is not in the repository. In ../rung3/two: check4.sh row
# (4 minutes; for first and toy); check6.sh py, second, comp, self, selfc (80 minutes, 72 of them second; for tsk).
set -u
cd "$(dirname "$0")"
IVM=${IVM:-ivm}
R=../rung3/two
B=../../boot/tsk.iv
O=out; mkdir -p $O
cat ../../tsk.fs tski.fs > $O/tski.fs                       # tsk.fs's interpreter (tski.fs)
. ./points.sh
tot() { awk '/Total/ {gsub(/_/, "", $2); print $2}' "$1"; }
die() { echo "FAIL $*"; exit 1; }
tsk() { "$IVM" run --no-stats $B < $1.fs > $1.iv; [ -s $1.iv ] && ! grep -q '^//' $1.iv || die "$1.fs does not compile: $(head -1 $1.iv)"; }
run() { # net input output: the interactions go to output.st
  ${MEMCAP-memcap} gtimeout ${RUNCAP:-900} sh -c '"$0" run "$1" < "$2"' "$IVM" "$1" "$2" > "$3" 2> "$3.st" || die "$1 on $2: $(tail -1 "$3.st")"
  [ -s "$3" ] && ! grep -q '^// error' "$3" || die "$1 on $2: $(head -1 "$3")"; }
py() { ${MEMCAP-memcap} gtimeout 600 python3 $R/tlmix.py mix.fs $SPEC $1 > $2 2> $2.err || die "tlmix.py: $(tail -1 $2.err)"; }
toys() { for f in $R/out/s7/l-*.fs; do c=$(basename $f .fs); echo ${c#l-}; done; }
cog() { [ -s $O/cog1.iv ] && cmp -s $O/ann-mix.txt $O/ann-cog.txt || die "$1: run cogen first (mix.fs has changed, or cogen has not passed)"; }
need() { for f in "$@"; do [ -s $f ] || { echo "missing $f: run rung 3's checks first (see the top of this script)"; exit 2; }; done; }
python3 $R/bta.py mix.fs $SPEC --enc > $O/ann-mix.txt || exit 2

first() {
  need $R/out/s7/ann.txt $R/out/s7/l-fib.fs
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
  command rm -f $O/ann-cog.txt
  py $O/ann-mix.txt $O/cog0.fs; tsk $O/cog0
  run $O/cog0.iv $O/ann-mix.txt $O/cog1.fs; tsk $O/cog1
  python3 cmpdefs.py $O/cog0.fs $O/cog1.fs || die "cogen: cog0 and cog1 differ"
  run $O/cog1.iv $O/ann-mix.txt $O/cog2.fs
  cmp $O/cog1.fs $O/cog2.fs || die "cogen: not a fixpoint"
  sed '/ 17 PAIR/{s/ 17 PAIR/ 18 PAIR/;:a
n;ba
}' $O/cog1.fs > $O/bad.fs; cmp -s $O/cog1.fs $O/bad.fs && die "cogen: no token changed"
  tsk $O/bad; gtimeout 300 "$IVM" run --no-stats $O/bad.iv < $O/ann-mix.txt > $O/bad2.fs 2> /dev/null
  cmp -s $O/bad.fs $O/bad2.fs && die "cogen: a changed cog1 reproduces itself too"
  cmp $O/cog1.fs cog1.fs || die "cogen: the seed cog1.fs is not this cog1 (./build.sh seed makes a new one)"
  command cp -f $O/ann-mix.txt $O/ann-cog.txt
  echo "ok   cogen: cog1(mix.fs) is cog1, $(wc -c < $O/cog1.fs) bytes, $(tot $O/cog2.fs.st) interactions"
}
toy() {
  need $R/out/s7/ann.txt $R/out/s7/l-fib.fs
  cog toy; tsk_bta; ann $R/toys.fs $TOYS $O/bta-toys.txt
  py $O/bta-toys.txt $O/toyc0.fs
  run $O/cog1.iv $O/bta-toys.txt $O/toyc.fs; tsk $O/toyc
  python3 cmpdefs.py $O/toyc0.fs $O/toyc.fs || die "toy: cog1(toy) is not tlmix.py(mix.fs, toy)"
  n=0 a=0
  for c in $(toys); do
    run $O/toyc.iv $R/out/s7/$c.txt $O/t-$c.fs; cmp $O/t-$c.fs $R/out/s7/l-$c.fs || die "toy: $c"
    n=$((n + 1)) a=$((a + $(tot $O/t-$c.fs.st)))
  done
  [ $n = 11 ] || die "toy: $n programs, not 11"
  echo "ok   toy: cog1 took $(tot $O/toyc.fs.st) interactions; compiler $(wc -c < $O/toyc.fs) bytes; its $n outputs are tl.fs's, in $a"
}
small() {
  cog small; tsk_mix; command cp -f $R/tl.fs $O/tl.fs; tsk $O/tl; n=0 e=0 d=0
  for f in cases/*.fs; do
    c=$(basename $f .fs) s=$O/s-$(basename $f .fs)
    h() { sed -n "s/^\\\\ $1: //p" $f | tr -d '\n'; }
    h static > $s.in; h dynamic > $s.dyn; err=$(h error)
    python3 $R/bta.py $f "$(h spec)" --enc > $s.ann || die "small: $c: bta.py"
    { tr -d '\n' < $s.ann; cat $s.in; } > $s.all   # a newline after the annotations would be static input
    go() { gtimeout 60 "$IVM" run --no-stats "$1" < "$2" > "$3" 2> "$3.err" || die "small: $c: $1: $(head -1 "$3.err")"; }
    go $O/mix.iv $s.all $s.mix; go $O/tl.iv $s.all $s.tl
    go $O/cog1.iv $s.ann $s-c.fs; tsk $s-c; go $s-c.iv $s.in $s.comp
    cmp $s.mix $s.tl || die "small: $c: mix.fs's residual is not tl.fs's"
    cmp $s.mix $s.comp || die "small: $c: the compiler's residual is not mix.fs's"
    n=$((n + 1))
    if [ -n "$err" ]; then [ "$(cat $s.mix)" = "// error $err" ] || die "small: $c: not error $err"; e=$((e + 1)); continue; fi
    python3 $R/tlmix.py $f "$(h spec)" $s.in > $s.py 2> $s.py.err || die "small: $c: tlmix.py: $(tail -1 $s.py.err)"
    python3 cmpdefs.py $s.py $s.mix > $s.cmp 2>&1 || die "small: $c: not tlmix.py's residual: $(head -1 $s.cmp)"
    if [ -s $s.dyn ]; then
      command cp -f $s.mix $s-r.fs; tsk $s-r; command cp -f $f $s-d.fs; tsk $s-d; cat $s.in $s.dyn > $s.both
      go $s-r.iv $s.dyn $s.r; go $s-d.iv $s.both $s.d
      [ -s $s.d ] && cmp $s.r $s.d || die "small: $c: the residual does not do what the subject does"; d=$((d + 1))
    fi
  done
  [ "$n $e $d" = "23 4 14" ] || die "small: $n cases, $e errors, $d run; not 23, 4, 14"
  echo "ok   small: $n cases, $e of them errors, as tl.fs's and the compilers'; $((n - e)) as tlmix.py's; $d residuals run"
}
tsk_bta() { command cp -f bta.fs $O/bta.fs; tsk $O/bta; }
ann() { # program memo-points output: by bta.fs
  { case $2 in *' '*) echo "$2 ;";; *) echo "$2 ;" | tr , ' ';; esac; cat $1; } > $O/bta-in.txt
  gtimeout 300 "$IVM" run $O/bta.iv < $O/bta-in.txt > $3 2> $3.st || die "bta: $1: $(head -1 $3.st)"; }
bta() {
  cog bta; tsk_bta; n=0 e=0
  same() { python3 $R/bta.py $1 "$2" --enc > $O/bta-py.txt || die "bta: bta.py refuses $1"
    ann $1 "$2" $3; cmp $3 $O/bta-py.txt || die "bta: $1"; n=$((n + 1)); }
  same mix.fs $SPEC $O/bta-mix.txt; i=$(tot $O/bta-mix.txt.st)
  same ../rung3/toyra-nc.fs READ $O/bta-out.txt; same ../rung3/toyra.fs READ,EVAL,CONCAT $O/bta-out.txt
  same $R/toys.fs $TOYS $O/bta-toys.txt
  same $O/tski.fs $TSKI $O/bta-tski.txt
  same bta.fs "$BTAP" $O/bta-self.txt
  for f in cases/*.fs; do m=$(sed -n 's/^\\ spec: //p' $f); case $m in *PAIRS=2*) ;; *) same $f "$m" $O/bta-out.txt;; esac; done
  for f in refused/*.fs; do
    m=$(sed -n 's/^\\ spec: //p' $f)
    python3 $R/bta.py $f "$m" --enc > $O/bta-py.txt 2> $O/bta-py.err; r=$?
    case $f in */limit-*) [ $r = 0 ];; *) [ $r != 0 ] && ! grep -q Traceback $O/bta-py.err;; esac || die "bta: bta.py on $f: exit $r"
    ann $f "$m" $O/bta-out.txt; [ "$(head -1 $O/bta-out.txt)" = "$(sed -n '1s/^\\ //p' $f)" ] && ! grep -qv '^// error' $O/bta-out.txt || die "bta: $f: $(head -1 $O/bta-out.txt)"; e=$((e + 1))
  done
  [ "$n $e" = "27 41" ] || die "bta: $n programs and $e refused, not 27 and 41"
  run $O/cog1.iv $O/bta-mix.txt $O/cog3.fs; cmp $O/cog1.fs $O/cog3.fs || die "bta: cog1 from bta.fs's annotations"
  echo "ok   bta: $n programs' annotations are bta.py's, interactions: mix.fs $i, the row toy $(tot $O/bta-toys.txt.st), tsk.fs's interpreter $(tot $O/bta-tski.txt.st), bta.fs $(tot $O/bta-self.txt.st); $e refused; cog1 reproduces itself from them"
}
tski() {
  need $R/out/tsk/self.txt $R/out/tsk/selfc.fs $R/out/tsk/c-c-fib.fs
  cog tsk; tsk_bta; ann $O/tski.fs $TSKI $O/bta-tski.txt
  run $O/cog1.iv $O/bta-tski.txt $O/tskc.fs; tsk $O/tskc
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
first) first;; cogen) cogen;; toy) toy;; small) small;; bta) bta;; tsk) tski;;
all) first; cogen; toy; small; bta; tski;;
*) echo "usage: check.sh first|cogen|toy|small|bta|tsk|all"; exit 2;;
esac
