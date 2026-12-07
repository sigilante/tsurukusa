\ toys.fs: toyra.fs with its object stack marked (step 7). Made by mktoys.py; edit that.
\ toyra.fs: toyr.fs with its program text read by SKEY (rung 3, step 5; OFFLINE.md). Made by
\ mktoyra.py from toyr.fs; edit that, not this.
\ toyr.fs: spike/rung2/toyi.fs, the toy interpreter, reading the program it runs (rung 3, step 3).
\ It runs a parsed L0 program held as data, with the rung-1 representations:
\   list   NIL = (0 . (0 . 0)), cell = (1 . (h . t))
\   item   (0 . n) literal, (1 . code) primitive, (2 . id) call, (3 . (then . else)) IF
\   defs   a list of entries (ins . (outs . body)); a call's id is its index in defs
\   C      (items . defs): what is left to run, and the program
\   S      the object stack, a list, top first
\ Primitives: 6 DUP 7 DROP 8 SWAP 9 OVER 10 ROT 11 + 12 - 13 * 14 = 15 < 16 /MOD 20 EMIT.
\ A call runs the callee on the whole stack; its effect keeps it to its inputs. Unlike tsk.fs, the toy has no PAIR, UNPAIR, KEY or ." in the programs it
\ runs, and does not check effects.

: NIP ( a b -- b ) SWAP DROP ;
: -ROT ( a b c -- c a b ) ROT ROT ;
: NIL ( -- l ) 0 0 PAIR 0 SWAP PAIR ;
: CONS ( h t -- l ) PAIR 1 SWAP PAIR ;
: NIL? ( l -- l f ) UNPAIR OVER 0 = -ROT PAIR SWAP ;
: UNCONS ( l -- h t ) UNPAIR NIP UNPAIR ;
: POP ( S -- S v ) UNCONS SWAP ;
: PUSH ( S v -- S ) SWAP CONS ;
\ Open an object stack; close an empty one.
: S0 ( -- S ) NIL ;
: S-END ( S -- ) DROP ;

\ ---- Primitives on the object stack ----
: P-DUP ( S -- S ) POP DUP -ROT PUSH SWAP PUSH ;
: P-DROP ( S -- S ) POP DROP ;
: P-SWAP ( S -- S ) POP SWAP POP ROT SWAP -ROT PUSH SWAP PUSH ;
: P-OVER ( S -- S ) POP SWAP POP DUP ROT SWAP PUSH ROT PUSH SWAP PUSH ;
: P-ROT ( S -- S ) POP SWAP POP ROT PAIR SWAP POP -ROT SWAP UNPAIR -ROT PUSH SWAP PUSH SWAP PUSH ;
: P-ADD ( S -- S ) POP SWAP POP ROT + PUSH ;
: P-SUB ( S -- S ) POP SWAP POP ROT - PUSH ;
: P-MUL ( S -- S ) POP SWAP POP ROT * PUSH ;
: P-EQ ( S -- S ) POP SWAP POP ROT = PUSH ;
: P-LT ( S -- S ) POP SWAP POP ROT < PUSH ;
: P-DIVMOD ( S -- S ) POP SWAP POP ROT /MOD -ROT PUSH SWAP PUSH ;
: P-EMIT ( S -- S ) POP EMIT ;
: PRIM ( S k -- S )
  DUP 6 = IF DROP P-DUP ELSE DUP 7 = IF DROP P-DROP ELSE DUP 8 = IF DROP P-SWAP
  ELSE DUP 9 = IF DROP P-OVER ELSE DUP 10 = IF DROP P-ROT ELSE DUP 11 = IF DROP P-ADD
  ELSE DUP 12 = IF DROP P-SUB ELSE DUP 13 = IF DROP P-MUL ELSE DUP 14 = IF DROP P-EQ
  ELSE DUP 15 = IF DROP P-LT ELSE 16 = IF P-DIVMOD ELSE P-EMIT
  THEN THEN THEN THEN THEN THEN THEN THEN THEN THEN THEN ;

\ ---- The program ----
: DEFS@ ( C -- C defs ) UNPAIR DUP -ROT PAIR SWAP ;
: ENTER ( C body -- C C' ) SWAP DEFS@ ROT SWAP PAIR ;
: LOOK ( defs id -- E ) DUP 0 = IF DROP UNCONS DROP ELSE 1 - SWAP UNCONS NIP SWAP LOOK THEN ;
: ENTRY ( C id -- C E ) SWAP DEFS@ ROT LOOK ;
: TAKE ( C -- C item f ) UNPAIR SWAP NIL? IF SWAP PAIR 0 0 ELSE UNCONS ROT PAIR SWAP 1 THEN ;

\ ---- The evaluator ----
DEFER EVAL ( C S -- C S )
\ Run a callee: C is its body; ins and outs, its effect, only give a residual word's header.
: CALLEE ( S C ins outs -- S ) DROP DROP SWAP EVAL NIP ;
: CALL ( C S id -- C S )
  ROT SWAP ENTRY SWAP OVER UNPAIR NIP UNPAIR NIP ENTER ROT PAIR ROT SWAP
  UNPAIR UNPAIR UNPAIR DROP CALLEE ;
\ Run an arm, and drop its spent program.
: RUN-ARM ( C S arm -- C S ) ROT SWAP ENTER ROT EVAL NIP ;
\ IF: pop the flag, run the arm it picks, then the rest of the body.
: DO-IF ( C S te -- C S )
  SWAP POP IF SWAP UNPAIR DROP RUN-ARM ELSE SWAP UNPAIR NIP RUN-ARM THEN EVAL ;
\ The annotations omix.fs follows. SNUM: a literal from the program becomes a number.
\ SRAW: the program, and every value of its kind, is static structure, opaque to omix.fs:
\ the reader's stack, and the control state C (one representation for one kind of data:
\ a join compares an opaque value only with an opaque one).
: SNUM ( x -- x ) ;
: SRAW ( x -- x ) ;
: STEP ( C S item -- C S )
  UNPAIR SWAP DUP 0 = IF DROP SNUM PUSH EVAL ELSE DUP 1 = IF DROP PRIM EVAL
  ELSE 2 = IF CALL EVAL ELSE DO-IF THEN THEN THEN ;
: EVAL ( C S -- C S ) SWAP TAKE IF ROT SWAP STEP ELSE DROP SWAP THEN ;
\ Run word `id` of program `defs` on the stack S, then drop its results and close S.
: CLOSE ( S n -- ) DUP 0 = IF DROP S-END ELSE 1 - SWAP POP DROP SWAP CLOSE THEN ;
: OUTS ( C id -- C n ) ENTRY UNPAIR NIP UNPAIR DROP ;
: RUN ( defs S id -- )
  ROT NIL SRAW SWAP PAIR OVER OUTS -ROT SWAP PAIR ROT SWAP UNPAIR
  ROT SWAP CALL NIP SWAP CLOSE ;

\ ---- Reading the program ----
\ The program is text: numbers, and the letters N (nil), C (cons: h t -- l) and P (pair),
\ applied to a stack of values as they come, then the entry word's id, then ; . It is the
\ body of the PROG word that spike/rung2/quote.py writes, with NIL CONS PAIR as N C P.
: OR ( a b -- f ) + 0 = 0 = ;
\ SKEY reads static input: the annotation omix.fs follows (OFFLINE.md).
: SKEY ( -- c ) KEY ;
: RNUM ( n -- n c ) SKEY DUP 48 < OVER 57 SWAP < OR IF ELSE 48 - SWAP 10 * + RNUM THEN ;
: RP ( stk c -- stk )
  SWAP SRAW SWAP DUP 59 = OVER 4294967295 = + IF DROP
  ELSE DUP 48 < OVER 57 SWAP < OR
    IF DUP 78 = IF DROP NIL SWAP CONS
      ELSE DUP 67 = IF DROP UNCONS UNCONS -ROT SWAP CONS SWAP CONS
      ELSE 80 = IF UNCONS UNCONS -ROT SWAP PAIR SWAP CONS THEN THEN THEN
      SKEY RP
    ELSE 48 - RNUM -ROT SWAP CONS SWAP RP THEN
  THEN ;
: READ ( n -- n ) KEY DUP 48 < IF DROP ELSE 48 - SWAP 10 * + READ THEN ;
\ Read the program, then n, and run the entry word on n.
: MAIN ( -- ) NIL SKEY RP UNCONS UNCONS DROP 0 READ S0 SWAP PUSH ROT RUN 10 EMIT ;
