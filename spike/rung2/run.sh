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

# The rung-1 interpreter itself: mix(tsk.fs, SOURCE RUN) with the program's input dynamic.
# Each case is wrapped so that MAIN reads n from the input (READ) and runs E on it.
echo
printf '%-8s | %-22s | %-24s | %s\n' 'case' 'direct' 'tsk.fs RUN' 'mix(tsk.fs, source)'
for c in fib evenodd sumsq rotover counter counters twins; do
  n=20; case $c in counter|counters|twins) n=7;; esac
  { grep -v '^: MAIN' cases/$c.fs; echo ': READ ( n -- n ) KEY DUP 48 < IF DROP ELSE 48 - SWAP 10 * + READ THEN ;'
    echo ': MAIN ( -- ) 0 READ E 10 EMIT ;'; } > out/$c-read.fs
  "$IVM" run --no-stats "$T" < out/$c-read.fs > out/$c-read.iv
  d="$(echo $n | "$IVM" run -d out/$c-read.iv 2> out/$c-read.stats | tr -d '\n') $(awk '/Total/ {print $2}' out/$c-read.stats)"
  { cat out/$c-read.fs; echo; echo RUN; } > out/$c-static.txt
  i="$( (cat out/$c-static.txt; echo $n) | "$IVM" run -d "$T" 2> out/$c-interp.stats | tr -d '\n') $(awk '/Total/ {print $2}' out/$c-interp.stats)"
  if python3 mix.py ../../tsk.fs MAIN 0 out/$c-static.txt > out/$c-tsk-resid.fs 2> out/$c-tsk-mix.err; then
    echo ': MAIN ( -- ) MAIN-0 ;' >> out/$c-tsk-resid.fs
    "$IVM" run --no-stats "$T" < out/$c-tsk-resid.fs > out/$c-tsk-resid.iv
    r="$(grep -m1 '^//' out/$c-tsk-resid.iv || { echo $n | "$IVM" run -d out/$c-tsk-resid.iv 2> out/$c-tsk-resid.stats | tr -d '\n'; echo " $(awk '/Total/ {print $2}' out/$c-tsk-resid.stats)"; })"
  else r="mix: $(tail -1 out/$c-tsk-mix.err)"; fi
  printf '%-8s | %-22s | %-24s | %s\n' $c "$d" "$i" "$r"
done
