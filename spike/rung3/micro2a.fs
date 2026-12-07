\ micro2a.fs: micro2.fs with its program read by SKEY (rung 3, step 4, OFFLINE.md).
\ micro2.fs: the subject of rung 3, step 3b (README). As micro.fs, a program is a string of
\ letters ending in ; (i adds 1, d doubles, s squares, any other letter subtracts 1), run on
\ n, read after it. Two differences make the second projection possible: the program is kept
\ as a list, so its length is the list's, and n's first digit is read with KEY, so n is
\ dynamic on every path (micro.fs's READ, finding no digit, leaves a static 0, and the
\ printing of a number computed from it at specialization time does not terminate when the
\ program is unknown).
: -ROT ( a b c -- c a b ) ROT ROT ;
\ SKEY reads static input: the annotation omix.fs follows (OFFLINE.md).
: SKEY ( -- c ) KEY ;
: READ ( n -- n ) KEY DUP 48 < IF DROP ELSE 48 - SWAP 10 * + READ THEN ;
: . ( n -- ) DUP 10 < IF 48 + EMIT ELSE 10 /MOD . 48 + EMIT THEN ;
: OP ( n c -- n )
  DUP 105 = IF DROP 1 + ELSE DUP 100 = IF DROP 2 * ELSE 115 = IF DUP * ELSE 1 - THEN THEN THEN ;
\ The program as a list, last character first: NIL = (0 . 0), a cell (1 . (rest . c)).
: NIL ( -- l ) 0 0 PAIR ;
: CONS ( l c -- l ) PAIR 1 SWAP PAIR ;
\ The program ends at ; or at the end of the input (a mix may reach that path).
: END? ( c -- c f ) DUP 59 = OVER 4294967295 = + ;
\ SRAW: the program list is static structure, opaque to omix.fs (the annotation it follows).
: SRAW ( x -- x ) ;
\ (on entry, so the empty program is opaque too: one representation for one kind of data)
: PROG ( l -- l ) SRAW SKEY END? IF DROP ELSE CONS PROG THEN ;
\ Run the rest (the characters before) first, then this one.
: RUNP ( n l -- n ) UNPAIR SWAP 0 = IF DROP ELSE UNPAIR -ROT RUNP SWAP OP THEN ;
: MAIN ( -- ) NIL PROG KEY 48 - READ SWAP RUNP . 10 EMIT ;
