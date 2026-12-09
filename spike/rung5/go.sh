#!/bin/sh
# Rung 5 (README.md): a subject through cog1. ./go.sh subject.fs [case]: the subject's "\ spec:" line gives its memo
# points and options; the case's lines (or else the subject's) give "\ static:" and "\ dynamic:" (inputs) and "\ want:"
# (the output, if given; "for ever": the compiled program is not run). bta.fs annotates it (and must agree with bta.py), cog1 makes its
# compiler, the compiler compiles the static input, tsk compiles that, and it runs on the dynamic input. The output
# must be the subject's, run by tsk on both inputs. Prints both outputs' interactions. Needs IVM, memcap (MEMCAP= for
# none) and gtimeout (TIMEOUT=timeout on Linux).
set -u
H=$(cd "$(dirname "$0")" && pwd); R4=$H/../rung4; R=$H/../rung3/two; B=$H/../../boot/tsk.iv
IVM=${IVM:-ivm}; O=$H/out; mkdir -p $O
f=$1; k=${2:-$1}; c=$(basename $k); c=${c%.*}; s=$O/$(basename $f .fs)-$c
die() { echo "FAIL $c: $*"; exit 1; }
h() { sed -n "s/^\\\\ $1: //p" $k | tr -d '\n'; }
go() { # memcap runs its command in the background, so the input is redirected inside it
  ${MEMCAP-memcap} ${TIMEOUT:-gtimeout} ${RUNCAP:-300} sh -c '"$0" run "$1" < "$2"' "$IVM" "$1" "$2" > "$3" 2> "$3.st" || die "$1: $(tail -1 "$3.st")"
  ! grep -q '^// error' "$3" || die "$1: $(head -1 "$3")"; }
tsk() { "$IVM" run --no-stats $B < $1.fs > $1.iv; [ -s $1.iv ] && ! grep -q '^//' $1.iv || die "$1.fs does not compile: $(head -1 $1.iv)"; }
tot() { awk '/Total/ {gsub(/_/, "", $2); print $2}' "$1"; }
[ -s $O/cog1.iv ] && [ $O/cog1.iv -nt $R4/cog1.fs ] && [ $O/cog1.iv -nt $B ] || { command cp -f $R4/cog1.fs $O/cog1.fs; tsk $O/cog1; }
[ -s $O/bta.iv ] && [ $O/bta.iv -nt $R4/bta.fs ] && [ $O/bta.iv -nt $B ] || { command cp -f $R4/bta.fs $O/bta.fs; tsk $O/bta; }
spec=$(sed -n "s/^\\\\ spec: //p" $f | tr -d "\n"); h static > $s.in; h dynamic > $s.dyn
{ echo "$spec ;" | tr , ' '; cat $f; } > $s.bin; go $O/bta.iv $s.bin $s.ann
python3 $R/bta.py $f "$spec" --enc > $s.py 2> $s.py.err || die "bta.py: $(tail -1 $s.py.err)"
cmp -s $s.ann $s.py || die "bta.fs and bta.py differ"
go $O/cog1.iv $s.ann $s-c.fs; tsk $s-c                        # the compiler
go $s-c.iv $s.in $s-r.fs; tsk $s-r                             # the compiled program
[ "$(h want)" = "for ever" ] && { echo "ok   $c: compiled, $(wc -c < $s-r.fs) bytes (not run: it runs for ever)"; exit 0; }
go $s-r.iv $s.dyn $s.out
command cp -f $f $s-d.fs; tsk $s-d; cat $s.in $s.dyn > $s.both; go $s-d.iv $s.both $s.ref
w=$(h want); [ -z "$w" ] || [ "$(cat $s.out)" = "$w" ] || die "prints [$(cat $s.out)], not [$w]"
cmp -s $s.out $s.ref || die "the compiled program prints [$(cat $s.out)], the subject [$(cat $s.ref)]"
echo "ok   $c: [$(cat $s.out)]; compiled $(tot $s.out.st), subject $(tot $s.ref.st) interactions; compiler $(wc -c < $s-c.fs) bytes, compiled program $(wc -c < $s-r.fs)"
