\ micro3.fs: micro2 with a fixed program (iids) built as a literal list, for netpe/openport.py.
\ Words, as tsk numbers them: w0 OP, w1 -ROT, w2 NIL, w3 CONS, w4 RUNP, w5 P, w6 SPEC,
\ w7 ., w8 SPECP, w9 MAIN. MAIN runs SPEC on 3 and prints 100.
: OP ( n c -- n )
  DUP 105 = IF DROP 1 + ELSE DUP 100 = IF DROP 2 * ELSE 115 = IF DUP * ELSE 1 - THEN THEN THEN ;
: -ROT ( a b c -- c a b ) ROT ROT ;
: NIL ( -- l ) 0 0 PAIR ;
: CONS ( l c -- l ) PAIR 1 SWAP PAIR ;
: RUNP ( n l -- n ) UNPAIR SWAP 0 = IF DROP ELSE UNPAIR -ROT RUNP SWAP OP THEN ;
: P ( -- l ) NIL 105 CONS 105 CONS 100 CONS 115 CONS ;
: SPEC ( n -- n ) P RUNP ;
: . ( n -- ) DUP 10 < IF 48 + EMIT ELSE 10 /MOD . 48 + EMIT THEN ;
: SPECP ( n -- n ) P RUNP . 0 ;
: MAIN ( -- ) 3 SPEC . 10 EMIT ;
