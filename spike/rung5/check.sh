#!/bin/sh
# Rung 5 (README.md): every case through go.sh, then the padding test: 20 unreachable instructions after first0 must
# not change its compiled program's interactions (but for the one jump over them), though they cost the interpreter.
# Needs IVM, memcap, gtimeout and python3 (bta.py, for the comparison with bta.fs).
set -u
cd "$(dirname "$0")"
bad=0
./go.sh tm/list.fs || bad=1
for c in tm/cases/*.txt; do ./go.sh tm/tm.fs $c || bad=1; done
[ $bad = 0 ] || exit 1
tot() { awk '/Total/ {gsub(/_/, "", $2); print $2}' "$1"; }
a=$(tot out/first0.out.st) b=$(tot out/first0-pad.out.st) i=$(tot out/first0.ref.st) j=$(tot out/first0-pad.ref.st)
[ $b -le $((a + 5)) ] && [ $j -gt $((2 * i)) ] || { echo "FAIL padding: compiled $a then $b; interpreted $i then $j"; exit 1; }
echo "ok   padding: compiled $a then $b interactions; interpreted $i then $j"
