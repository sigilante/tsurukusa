#!/bin/sh
# Rung 2: checks the prototype mix.py, in three parts. Each compares program outputs and
# prints them with the Total interactions of `ivm run -d`; any mismatch is a FAIL, and the
# script exits 1 if there was one.
#  1. toy:   each cases/*.fs (it defines E ( n -- )) compiled directly with MAIN = `n E`, run
#            by the toy interpreter (toyi.fs + quote.py), and as the residual of mix.py
#            specializing the toy to it. Cases quote.py cannot quote (PAIR, UNPAIR, KEY, .")
#            are n/a here.
#  2. tsk:   the same cases with n read from the input (READ is added), compiled directly,
#            run by tsk.fs's interpreter (source, RUN, input), and as the residual of
#            mix(tsk.fs, source + RUN), the first projection on the rung-1 interpreter.
#  3. tests: tests/*.fs (not err_*) through mix(tsk.fs, source + RUN), against NAME.out, with
#            NAME.in as the program's input. tests/fib.fs is skipped: its control is all
#            static, so mix would run FIB(20) at specialization time (minutes, in Python).
#  4. progs: whole programs from the review (progs/README.md) through mix(tsk.fs, source),
#            on each line of NAME.in (else of progs/default.in) as input, against the
#            direct compile.
#  5. entry: a residual entry word takes every input of the source's, also one it never uses
#            (MIX_LAYOUT=4 once dropped it; tried with 0 and 4, whatever MIX_LAYOUT is).
# In parts 1, 2 and 4 a residual that costs more interactions than the direct compile is a
# FAIL too. A case in REFUSE must instead be refused by mix with the given message.
# Outputs go to out/ (or $O). Needs IVM (default: ivm on PATH) and python3. MIX names the
# specializer (default mix.py; spike/rung3/offline.py takes the same arguments).
set -u
cd "$(dirname "$0")"
IVM=${IVM:-ivm}
MIX=${MIX:-mix.py}
O=${O:-out}
command -v "$IVM" >/dev/null || { echo "no ivm: set IVM"; exit 2; }
T=../../boot/tsk.iv
REFUSE_grows='grows in structure'
CASES="fib evenodd sumsq rotover counter counters twins keys grows keepjoin"
mkdir -p $O
fail=0
# run NET INPUT TAG: prints "OUTPUT TOTAL"; OUTPUT has newlines removed
# Each run is cut off after LIMIT seconds (default 300): its output is then "timeout".
LIMIT=${LIMIT:-300}
run() { out=$(printf "$2" | timeout $LIMIT "$IVM" run -d "$1" 2> "$1.$3.stats" | tr '\n' '/')
        grep -q Total "$1.$3.stats" && echo "$out $(awk '/Total/ {print $2}' "$1.$3.stats")" || echo "timeout"; }
compile() { "$IVM" run --no-stats "$T" < "$1" > "$1.iv"; ! grep -q '^//' "$1.iv"; }
nof() { echo "${1% *}"; }    # the output part of "OUTPUT TOTAL"
nval() { case $1 in counter|counters|twins|grows) echo 7;; keepjoin) echo 1;; keys) echo 20;; *) echo 20;; esac; }
tot() { echo "${1##* }" | tr -d '_'; }    # the Total part of "OUTPUT TOTAL"
# Cases exempt from the cost rule, each with its reason. keepjoin: a test of correctness at a
# join; its residual copies a kept slot with PAIR/UNPAIR where the source moves it with
# ROT DUP, which settle may not do to a kept slot (1 interaction more on the toy path).
NOCOST="keepjoin"
check() { # name, expected output, then "label value" pairs; the first is the direct compile,
          # and a pair labelled "residual" must not cost more than it (unless in NOCOST)
  name=$1; want=$2; shift 2; line=$(printf '%-9s' "$name"); ok=1; base=""; why=""
  while [ $# -gt 0 ]; do
    line="$line | $1: $2"
    case $2 in
      "n/a"*) ;;
      "refused"*) ok=0;;
      timeout) ok=0; why="timeout";;
      *) [ "$(nof "$2")" = "$want" ] || { ok=0; why="output"; }
         [ -z "$base" ] && base=$(tot "$2")
         case " $NOCOST " in *" $name "*) ;; *)
         if [ "$1" = residual ] && [ -n "$base" ] && [ "$(tot "$2")" -gt "$base" ] 2>/dev/null; then ok=0; why="cost"; fi;; esac;;
    esac
    shift 2
  done
  [ $ok = 1 ] && echo "ok   $line" || { echo "FAIL ($why) $line"; fail=1; }
}
mixrun() { # program static-input-or-empty entry ndyn out.fs: 0 ok, 1 refused (message in out.fs.err)
  if [ -n "$2" ]; then python3 $MIX "$1" "$3" "$4" "$2" > "$5" 2> "$5.err"; else python3 $MIX "$1" "$3" "$4" > "$5" 2> "$5.err"; fi
}

echo "== 1. toy interpreter: direct | toy | mix(toy, program)"
for c in $CASES; do
  n=$(nval $c); f=cases/$c.fs
  { cat $f; echo ": MAIN ( -- ) $n E 10 EMIT ;"; } > $O/$c-direct.fs
  if ! python3 quote.py $f E > $O/$c-prog.fs 2>/dev/null; then echo "n/a  $c (quote.py: not in the toy's language)"; continue; fi
  sed -i.bak "s/: MAIN ( -- ) 20 GO/: MAIN ( -- ) $n GO/" $O/$c-prog.fs
  cat toyi.fs $O/$c-prog.fs > $O/$c-toy.fs
  compile $O/$c-direct.fs && d=$(run $O/$c-direct.fs.iv '' d) || d="compile error"
  compile $O/$c-toy.fs && t=$(run $O/$c-toy.fs.iv '' t) || t="compile error"
  if mixrun $O/$c-toy.fs "" GO 1 $O/$c-resid.fs; then
    echo ": MAIN ( -- ) $n GO-0 10 EMIT ;" >> $O/$c-resid.fs
    compile $O/$c-resid.fs && r=$(run $O/$c-resid.fs.iv '' r) || r="compile error"
  else r="refused: $(tail -1 $O/$c-resid.fs.err)"; fi
  eval "rf=\${REFUSE_$c:-}"
  if [ -n "$rf" ]; then case $r in *"$rf"*) echo "ok   $c refused as expected";; *) echo "FAIL $c: expected refusal '$rf', got $r"; fail=1;; esac; continue; fi
  check $c "$(nof "$d")" direct "$d" toy "$t" residual "$r"
done

echo "== 2. rung-1 interpreter: direct | tsk.fs RUN | mix(tsk.fs, source)"
for c in $CASES; do
  n=$(nval $c)
  { cat cases/$c.fs; echo ': READ ( n -- n ) KEY DUP 48 < IF DROP ELSE 48 - SWAP 10 * + READ THEN ;'
    echo ': MAIN ( -- ) 0 READ E 10 EMIT ;'; } > $O/$c-read.fs
  in="$n\nAB7\n"
  compile $O/$c-read.fs && d=$(run $O/$c-read.fs.iv "$in" d) || d="compile error"
  { cat $O/$c-read.fs; echo; echo RUN; } > $O/$c-static.txt
  i=$( (cat $O/$c-static.txt; printf "$in") | "$IVM" run -d "$T" 2> $O/$c-interp.stats | tr '\n' '/'); i="$i $(awk '/Total/ {print $2}' $O/$c-interp.stats)"
  if mixrun ../../tsk.fs $O/$c-static.txt MAIN 0 $O/$c-tsk-resid.fs; then
    sed -i.bak 's/MAIN-0/MAIN/g' $O/$c-tsk-resid.fs    # the entry is MAIN itself: no wrapper call
    compile $O/$c-tsk-resid.fs && r=$(run $O/$c-tsk-resid.fs.iv "$in" r) || r="compile error"
  else r="refused: $(tail -1 $O/$c-tsk-resid.fs.err)"; fi
  eval "rf=\${REFUSE_$c:-}"
  if [ -n "$rf" ]; then case $r in *"$rf"*) echo "ok   $c refused as expected";; *) echo "FAIL $c: expected refusal '$rf', got $r"; fail=1;; esac; continue; fi
  check $c "$(nof "$d")" direct "$d" "tsk RUN" "$i" residual "$r"
done

echo "== 3. tests/*.fs: golden | mix(tsk.fs, source)"
for t in ../../tests/*.fs; do
  n=$(basename $t .fs); case $n in err_*|fib) continue;; esac
  { cat $t; echo; echo RUN; } > $O/t-$n-static.txt
  in=''; [ -f ../../tests/$n.in ] && in=$(cat ../../tests/$n.in | sed 's/$/\\n/' | tr -d '\n')
  if mixrun ../../tsk.fs $O/t-$n-static.txt MAIN 0 $O/t-$n-resid.fs; then
    sed -i.bak 's/MAIN-0/MAIN/g' $O/t-$n-resid.fs
    compile $O/t-$n-resid.fs && r=$(run $O/t-$n-resid.fs.iv "$in" r) || r="compile error"
  else r="refused: $(tail -1 $O/t-$n-resid.fs.err)"; fi
  check $n "$(tr '\n' '/' < ../../tests/$n.out)" residual "$r"
done

echo "== 4. progs from the review: direct | mix(tsk.fs, source), per input"
for p in progs/*.fs; do
  n=$(basename $p .fs)
  command cp -f $p $O/p-$n.fs
  compile $O/p-$n.fs || { echo "FAIL $n: tsk rejects it"; fail=1; continue; }
  { cat $p; echo; echo RUN; } > $O/p-$n-static.txt
  if mixrun ../../tsk.fs $O/p-$n-static.txt MAIN 0 $O/p-$n-resid.fs; then
    sed -i.bak 's/MAIN-0/MAIN/g' $O/p-$n-resid.fs
    compile $O/p-$n-resid.fs || { echo "FAIL $n: residual rejected"; fail=1; continue; }
  else echo "FAIL $n: refused: $(tail -1 $O/p-$n-resid.fs.err)"; fail=1; continue; fi
  if [ -f progs/$n.in ]; then ins=progs/$n.in; else ins=progs/default.in; fi
  while IFS= read -r i; do
    d=$(run $O/p-$n.fs.iv "$i\n" d); r=$(run $O/p-$n-resid.fs.iv "$i\n" r)
    check "$n<$i" "$(nof "$d")" direct "$d" residual "$r"
  done < $ins
done

echo "== 5. an entry with an unused input: direct | mix(program)"
echo ': E ( a b -- ) DROP 48 + EMIT ;' > $O/entry.fs
{ cat $O/entry.fs; echo ': MAIN ( -- ) 3 4 E 10 EMIT ;'; } > $O/entry-direct.fs
compile $O/entry-direct.fs && d=$(run $O/entry-direct.fs.iv '' d) || d="compile error"
for l in 0 4; do
  if (MIX_LAYOUT=$l; export MIX_LAYOUT; mixrun $O/entry.fs "" E 2 $O/entry-l$l.fs); then
    echo ': MAIN ( -- ) 3 4 E-0 10 EMIT ;' >> $O/entry-l$l.fs
    compile $O/entry-l$l.fs && r=$(run $O/entry-l$l.fs.iv '' r) || r="compile error"
  else r="refused: $(tail -1 $O/entry-l$l.fs.err)"; fi
  check entry-l$l "3/" direct "$d" residual "$r"
done
exit $fail
