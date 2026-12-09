#!/bin/sh
# Rung 4 without Python, and without rung 3's outputs (README.md, "The seed"). It starts from boot/tsk.iv, the
# sources (bta.fs, mix.fs, tsk.fs, and tski.fs, whose later definitions make tsk.fs its own interpreter) and the seed
# cog1.fs, a compiler generator in L0.
#   ./build.sh          cog1.fs, given bta.fs's annotations of mix.fs, writes cog1.fs; given those of tsk.fs's
#                       interpreter it writes a compiler; that compiler makes a tsk from tsk.fs; that tsk
#                       writes boot/tsk.iv from tsk.fs, and its own net from its own source
#   ./build.sh seed     after a change to mix.fs (or to its annotations): a new cog1.fs from the old one, by
#                       running each generator on mix.fs until one writes itself
# That cog1.fs writes itself does not show that it is mix.fs's: check.sh cogen does, making it again with Python.
# Needs IVM (the ivm binary, built from Vine; see the top README). An absolute path, or a
# name on PATH. Output goes to out/build, which is emptied first.
set -u
case ${1:-all} in all|seed) ;; *) echo "usage: build.sh [seed]"; exit 2;; esac
cd "$(dirname "$0")"
IVM=${IVM:-ivm}
T=../../boot/tsk.iv
O=out/build; command rm -rf $O; mkdir -p $O
. ./points.sh
die() { echo "FAIL $*"; exit 1; }
run() { # net input output: the interactions go to output.st
  "$IVM" run "$1" < "$2" > "$3" 2> "$3.st" || die "$1 on $2: $(head -1 "$3.st")"
  [ -s "$3" ] && ! grep -q '^// error' "$3" || die "$1 on $2: $(head -1 "$3")"; }
tot() { awk '/Total/ {gsub(/_/, "", $2); print $2}' "$1.st"; }
ann() { # program memo-points output
  { echo "$2 ;" | tr , ' '; cat "$1"; } > $O/in.txt; run $O/bta.iv $O/in.txt "$3"; }

# tski.fs's words are tsk.fs's, defined again, but for those it names as new: a word tsk.fs renamed would
# otherwise make its override a new word nothing calls
new=" $(sed -n 's/^\\ new: //p' tski.fs) "
for w in $(sed -n 's/^: \([^ ]*\) .*/\1/p; s/^DEFER \([^ ]*\) .*/\1/p' tski.fs | sort -u); do
  case "$new" in *" $w "*) ! grep -q "^\(: \|DEFER \)$w " ../../tsk.fs || die "tski.fs: $w is named new, but tsk.fs has it";;
  *) grep -q "^: $w " ../../tsk.fs || die "tski.fs: $w is not one of tsk.fs's words, nor named new";; esac
done
run $T bta.fs $O/bta.iv
ann mix.fs "$SPEC" $O/mix.txt
run $T cog1.fs $O/cog1.iv
case ${1:-all} in
all)
  run $O/cog1.iv $O/mix.txt $O/cog1.fs
  cmp cog1.fs $O/cog1.fs || die "cog1.fs does not write itself from mix.fs (if mix.fs has changed: ./build.sh seed)"
  echo "ok   cog1.fs writes itself from mix.fs: $(tot $O/cog1.fs) interactions"
  cat ../../tsk.fs tski.fs > $O/tski.fs; ann $O/tski.fs "$TSKI" $O/tski.txt
  run $O/cog1.iv $O/tski.txt $O/comp.fs; run $T $O/comp.fs $O/comp.iv
  echo "ok   a compiler from tsk.fs's interpreter: $(tot $O/comp.fs) interactions"
  { cat ../../tsk.fs; echo; echo RUN; } > $O/in.txt
  run $O/comp.iv $O/in.txt $O/tsk.fs; run $T $O/tsk.fs $O/tsk.iv
  run $O/tsk.iv ../../tsk.fs $O/boot.iv
  cmp $T $O/boot.iv || die "the tsk that compiler makes does not write boot/tsk.iv"
  echo "ok   the tsk it makes from tsk.fs ($(tot $O/tsk.fs) interactions) writes boot/tsk.iv"
  run $O/tsk.iv $O/tsk.fs $O/self.iv
  cmp $O/tsk.iv $O/self.iv || die "that tsk does not write its own net from its own source"
  echo "ok   and it writes its own net from its own source";;
seed)
  command cp -f cog1.fs $O/new.fs; command cp -f $O/cog1.iv $O/new.iv; n=0
  while :; do
    run $O/new.iv $O/mix.txt $O/next.fs
    cmp -s $O/new.fs $O/next.fs && break
    n=$((n + 1)); [ $n -le 3 ] || die "no generator wrote itself after 3 steps; cog1.fs is unchanged"
    command mv -f $O/next.fs $O/new.fs; run $T $O/new.fs $O/new.iv
  done
  if [ $n = 0 ]; then echo "ok   cog1.fs already writes itself; unchanged"
  else command cp -f $O/new.fs cog1.fs; echo "ok   a new cog1.fs, after $n steps; now run check.sh all, which can tell whether it is right"; fi;;
esac
