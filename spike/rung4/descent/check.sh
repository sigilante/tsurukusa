#!/bin/sh
# The prototype ../../rung3/two/descent.py (README.md, "Loops with a static exit"): on each program here, the words it
# flags must be those of the line "\ descent:", and tlmix.py, given 4 s of CPU, must finish or run away as "\ tlmix:"
# says. Then the subjects with their memo points (none flagged but where README.md says) and with BODY or CALLEE taken
# away (flagged). Needs python3; a few seconds.
cd "$(dirname "$0")"
R=../../rung3/two; bad=0
I=../out/tski.fs; mkdir -p ../out; cat ../../../tsk.fs ../tski.fs > $I    # tsk.fs's interpreter
for f in *.fs; do
  want=$(sed -n 's/^\\ descent: *//p' $f) t=$(sed -n 's/^\\ tlmix: *//p' $f)
  got=$(python3 $R/descent.py $f "" 2>&1 | tail -1)
  err=$(sh -c 'ulimit -t 4; exec python3 "$@"' x $R/tlmix.py $f "" in 2>&1 > /dev/null) && run=finished ||
    { case $err in *RecursionError*|*Cputime*|'') run=runaway;; *) run="error: $(echo "$err" | tail -1)";; esac; }
  [ "$got" = "$want" ] && [ "$run" = "$t" ] || { echo "FAIL $f: flagged [$got], want [$want]; tlmix $run, want $t"; bad=1; }
done
. ../points.sh
s() { got=$(python3 $R/descent.py $1 "$2" 2>&1 | tail -1); [ "$got" = "$3" ] || { echo "FAIL $1 [$2]: [$got], want [$3]"; bad=1; }; }
s ../mix.fs "$SPEC" ""
s $R/toys.fs "$TOYS" ""
s $I "$TSKI" ""
s ../../rung3/toyra.fs READ,EVAL,CONCAT ""
s ../../rung3/toyra-nc.fs READ ""
s ../mix.fs "$(echo $SPEC | sed 's/,MKZ//')" ""
s ../mix.fs "$(echo $SPEC | sed 's/,BODY//')" "BODY D-IF E-ARM I-CALL I-IF ITEM RUNARM S-IF SPEC T-ARM UNFOLD"
s $R/toys.fs READ,ROW=S0/PUSH/POP/S-END,PAIRS=1 "CALL CALLEE DO-IF EVAL RUN-ARM STEP"
s $I ROW=ONIL/OPUSH/OPOP/OEND,PAIRS=1 "CALLEE IF-N N-CALL N-EVAL N-EVAL-ITEM STEP-N SUB"
[ $bad = 0 ] && echo "ok   descent: $(ls *.fs | wc -l | tr -d ' ') programs, and the subjects with and without BODY and CALLEE"
exit $bad
