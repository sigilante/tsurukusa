\ tski.fs: later definitions that turn tsk.fs into its own interpreter, a subject for bta.fs and cog1.
\ The subject is the two files in turn:   cat ../../tsk.fs tski.fs
\ A word defined again keeps its id and its effect, and its new body replaces the old one for every
\ caller (tsk.fs, "A name defined again"). What changes, and why (rung 3, OFFLINE.md, step 7):
\ - the reader's KEYs are SKEY: the source is static input; what follows RUN is the program's;
\ - the object stack has its own words, ONIL OPUSH OPOP OEND (the binding time "row");
\ - a call runs the callee on the whole stack, through the memo point CALLEE (no N-SPLIT, N-JOIN);
\ - IF-N runs the arm inside the IF, then the rest after THEN;
\ - N-EVAL is the number domain's evaluator alone, and GO without RUN compiles nothing, so this is
\   tsk.fs the interpreter, not tsk.fs the compiler.
\ Words MAIN no longer reaches (the compiler's) are left in; bta.fs does not annotate them.
\ Each word defined here is one of tsk.fs's, defined again, but for these new ones (build.sh checks):
\ new: SKEY ONIL OPUSH OPOP OEND LOOK-OUTS N-OUTS N-IO N-EVAL SUB CALLEE N-EVAL-ITEM

\ The source is static input.
: SKEY ( -- c ) KEY ;
: SKIPWS ( -- c ) SKEY WS? IF DROP SKIPWS THEN ;
: ACC ( acc c -- acc c ) WS? IF ELSE EOF? IF ELSE SWAP CONS SKEY ACC THEN THEN ;
: SKIPLINE ( -- ) SKEY DUP 10 = SWAP 4294967295 = OR IF ELSE SKIPLINE THEN ;
: DQ ( acc -- acc ) SKEY DUP 34 = OVER 4294967295 = OR IF DROP ELSE SWAP CONS DQ THEN ;

\ The object stack: open, push, pop, close an empty one.
: ONIL ( -- S ) NIL ;
: OPUSH ( S v -- S ) SWAP CONS ;
: OPOP ( S -- S v ) UNCONS SWAP ;
: OEND ( S -- ) DROP ;
: N-POP ( N -- N v ) UNPAIR SWAP OPOP -ROT SWAP PAIR SWAP ;
: N-PUSH ( N v -- N ) SWAP UNPAIR -ROT SWAP OPUSH SWAP PAIR ;

\ A callee's output count, as N-INS gives its input count.
: LOOK-OUTS ( id d -- d outs )
  NIL? IF NIP 0
  ELSE UNCONS ROT ROT T1@ ROT 2DUP =
    IF DROP DROP T3@ -ROT SWAP CONS SWAP ELSE NIP ROT LOOK-OUTS ROT ROT CONS SWAP THEN
  THEN ;
: N-OUTS ( N id -- N outs ) SWAP UNPAIR ROT SWAP UNPAIR -ROT LOOK-OUTS -ROT SWAP PAIR ROT SWAP PAIR SWAP ;
: N-IO ( N id -- N io ) DUP ROT SWAP N-INS ROT ROT SWAP N-OUTS ROT SWAP PAIR ;

DEFER N-EVAL ( N -- N )
\ Run items on N's stack, then put N's own items back.
: SUB ( N items -- N ) SWAP N-DRAIN -ROT SWAP N-SETI N-EVAL SWAP N-SETI ;
\ A callee: its body, and its effect, which only gives a residual word's header.
: CALLEE ( S defs body ins outs -- S ) DROP DROP PAIR PAIR N-EVAL UNPAIR DROP ;
: N-CALL ( N id -- N )
  DUP ROT SWAP N-IO ROT ROT SWAP N-LOOK ROT PAIR
  SWAP UNPAIR ROT OVER UNPAIR DROP SWAP PAIR ROT SWAP UNPAIR UNPAIR UNPAIR CALLEE SWAP PAIR ;
: IF-N ( N TE -- N )
  SWAP N-POP IF SWAP UNPAIR DROP SUB ELSE SWAP UNPAIR NIP SUB THEN N-EVAL ;
: N-EVAL-ITEM ( N item -- N ) DUP UNPAIR DROP 3 = IF UNPAIR NIP IF-N ELSE STEP-N N-EVAL THEN ;
: N-EVAL ( N -- N ) N-TAKE IF N-EVAL-ITEM ELSE DROP THEN ;

: RUN-MAIN ( defs A -- ) DROP S-MAIN OVER FIND DROP BODY-OF PAIR ONIL SWAP PAIR N-EVAL UNPAIR DROP OEND ;
: GO ( mode defs A -- )
  ROT 2 /MOD IF DROP DROP DROP ELSE IF RUN-MAIN ELSE DROP DROP THEN THEN ;
