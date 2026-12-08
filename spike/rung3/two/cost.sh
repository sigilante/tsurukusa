#!/bin/sh
# Step 8 (OFFLINE.md): how the work of the compiler generated from tski.fs grows with its input.
# For made-up programs of size n: the interactions, with their Copy and Annihilate, of the compiler
# (out/tsk/compiler.iv, or $1), and the interactions of tski.fs and of tsk on the same program.
#   uncalled  n words, none called         called  the same n words, each called once
#   body      one word of 4n "1 +"s        defers  n DEFERs
# Needs IVM and ./check6.sh comp (which makes compiler.iv and tski.iv).
set -u
cd "$(dirname "$0")"
IVM=${IVM:-ivm} C=${1:-out/tsk/compiler.iv} O=out/cost; mkdir -p $O
of() { awk -v k="$1" '$1 == k {gsub(/_/, "", $2); print $2}' "$2"; }
printf '%-9s %3s %12s %12s %12s %10s %10s\n' kind n compiler copy annihilate tski tsk
for k in uncalled called body defers; do for n in ${NS:-10 20 40 80}; do
  python3 - $n $k > $O/p.fs <<'P'
import sys
n, k = int(sys.argv[1]), sys.argv[2]
if k == 'body':
    print(': W ( n -- n ) ' + '1 + ' * (4 * n) + ';')
for i in range(n if k != 'body' else 0):
    print(f'DEFER W{i} ( n -- n )' if k == 'defers' else f': W{i} ( n -- n ) DUP {i} + SWAP DROP ;')
print(': MAIN ( -- ) KEY ' + ' '.join(f'W{i}' for i in range(n if k == 'called' else 0)) + ' EMIT ;')
P
  { cat $O/p.fs; echo RUN; } > $O/p.txt
  "$IVM" run $C < $O/p.txt > /dev/null 2> $O/c.st
  { cat $O/p.txt; echo A; } | "$IVM" run out/tsk/tski.iv > /dev/null 2> $O/i.st
  "$IVM" run ../../../boot/tsk.iv < $O/p.fs > /dev/null 2> $O/t.st
  printf '%-9s %3s %12s %12s %12s %10s %10s\n' $k $n "$(of Total $O/c.st)" "$(of Copy $O/c.st)" "$(of Annihilate $O/c.st)" "$(of Total $O/i.st)" "$(of Total $O/t.st)"
done; done
