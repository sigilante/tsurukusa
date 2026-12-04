#!/bin/sh
# Rung 2, step 2: for each case, compare the program compiled directly, run by the toy
# interpreter, and the residual of mix.py specializing the interpreter to it.
# Outputs go to out/. Needs IVM (default: ivm on PATH) and python3.
set -u
cd "$(dirname "$0")"
IVM=${IVM:-ivm}
command -v "$IVM" >/dev/null || { echo "no ivm: set IVM"; exit 2; }
T=../../boot/tsk.iv
mkdir -p out
count() {
  "$IVM" run --no-stats "$T" < "$1" > "$1.iv" || return
  grep '^//' "$1.iv" && return
  out=$("$IVM" run -d "$1.iv" 2> "$1.stats" | tr -d '\n')
  echo "$out $(awk '/Total/ {print $2}' "$1.stats")"
}
printf '%-8s | %-22s | %-24s | %s\n' case direct toy residual
for c in fib evenodd sumsq rotover counter counters twins; do
  f=cases/$c.fs; n=20; case $c in counter|counters|twins) n=7;; esac
  { cat "$f"; echo ": MAIN ( -- ) $n E 10 EMIT ;"; } > out/$c-direct.fs
  { cat toyi.fs; python3 quote.py "$f" E | sed "s/: MAIN ( -- ) 20 GO/: MAIN ( -- ) $n GO/"; } > out/$c-toy.fs
  d=$(count out/$c-direct.fs); t=$(count out/$c-toy.fs)
  if python3 mix.py out/$c-toy.fs GO 1 > out/$c-resid.fs 2> out/$c-mix.err; then
    g=$(grep -o 'GO-[0-9]*' out/$c-resid.fs | head -1)
    echo ": MAIN ( -- ) $n $g 10 EMIT ;" >> out/$c-resid.fs
    r=$(count out/$c-resid.fs)
  else r="mix: $(tail -1 out/$c-mix.err)"; fi
  printf '%-8s | %-22s | %-24s | %s\n' $c "$d" "$t" "$r"
done
