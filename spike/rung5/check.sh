#!/bin/sh
# Rung 5 (README.md): every case through go.sh; the padding test: 20 unreachable instructions after first0 must not
# change its compiled program's interactions (but for the one jump over them), though they cost the interpreter; and
# the scaling test: first0 on 20, 40 and 80 cells, and WHILE's reverse on lists of 20, 40 and 80, cost the compiled
# program and the interpreter the same for each 20 more (within 2%): no copying that grows with the data.
# Needs what go.sh needs, and python3 (bta.py, for the comparison with bta.fs). About 2.5 minutes.
set -u
cd "$(dirname "$0")"
bad=0
./go.sh tm/list.fs || bad=1
for c in tm/cases/*.txt; do ./go.sh tm/tm.fs $c || bad=1; done
for c in while/cases/*.txt; do ./go.sh while/while.fs $c || bad=1; done
[ $bad = 0 ] || exit 1
tot() { awk '/Total/ {gsub(/_/, "", $2); print $2}' "$1"; }
a=$(tot out/tm-first0.out.st) b=$(tot out/tm-first0-pad.out.st) i=$(tot out/tm-first0.ref.st) j=$(tot out/tm-first0-pad.ref.st)
[ $b -le $((a + 5)) ] && [ $j -gt $((2 * i)) ] || { echo "FAIL padding: compiled $a then $b; interpreted $i then $j"; exit 1; }
echo "ok   padding: compiled $a then $b interactions; interpreted $i then $j"
mkdir -p out/scale
for n in 20 40 80; do
  # the list alternates nil and (nil . nil), so that its reverse differs from it
  t=$(printf "%${n}s" | tr ' ' 1)0 l=$(printf "%$((n / 2))s" | sed 's/ /cnccnn/g')n r=$(printf "%$((n / 2))s" | sed 's/ /ccnncn/g')n
  sed "s/^\\\\ dynamic: .*/\\\\ dynamic: $t./; s/^\\\\ want: .*/\\\\ want: 1/" tm/cases/first0.txt > out/scale/first0-$n.txt
  sed "s/^\\\\ dynamic: .*/\\\\ dynamic: $l/; s/^\\\\ want: .*/\\\\ want: $r/" while/cases/reverse.txt > out/scale/reverse-$n.txt
  for x in "tm/tm.fs out/scale/first0-$n.txt" "while/while.fs out/scale/reverse-$n.txt"; do
    o=$(./go.sh $x) || { echo "$o"; exit 1; }
  done
done
for c in tm-first0 while-reverse; do for w in out ref; do
  x=$(tot out/$c-20.$w.st) y=$(tot out/$c-40.$w.st) z=$(tot out/$c-80.$w.st)   # go.sh writes out/<subject>-<case>.*
  [ -n "$x" ] && [ -n "$y" ] && [ -n "$z" ] || { echo "FAIL scaling: $c $w: no counts"; exit 1; }
  d=$(((z - y) - 2 * (y - x))); [ ${d#-} -le $(((z - y) / 50)) ] || { echo "FAIL scaling: $c $w: $x, $y, $z for 20, 40, 80"; exit 1; }
  echo "ok   scaling: $c, $([ $w = out ] && echo compiled || echo interpreted): $(((y - x) / 20)) interactions for each one more ($x, $y, $z)"
done; done
