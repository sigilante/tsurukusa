\ spec: READT,PRINT,WHILE
\ Jones's WHILE language (Computability and Complexity, ch. 2), without =?. The program is static, read by SKEY in prefix:
\   expression   a digit k (variable k), n (nil), c E F (cons), h E (head), t E (tail)
\   command      : k E (assign), { C ... } (in order), w E C (while E is not nil)
\   program      the number of variables (a digit), a command, the output variable (a digit)
\ The input is variable 0; the others start as nil. Trees are dynamic, read by KEY and printed in prefix: n, or c then
\ the head and the tail. hd and tl of nil are nil. The store is a dynamic tuple ( v0 . ( v1 . ... ( vn-1 . 0 ) ) ), and
\ variable k, a static number, is reached by k UNPAIRs.
: SKEY ( -- c ) KEY ;
: NIL ( -- l ) 0 0 PAIR 0 SWAP PAIR ;
: CONS ( h t -- l ) PAIR 1 SWAP PAIR ;
: NIL? ( l -- l f ) UNPAIR OVER 0 = ROT ROT PAIR SWAP ;
: UNCONS ( l -- h t ) UNPAIR SWAP DROP UNPAIR ;
: -ROT ( a b c -- c a b ) ROT ROT ;
: NIP ( a b -- b ) SWAP DROP ;
\ ---- the program, static: expressions ( tag . args ), commands ( tag . args )
: DIGIT ( -- k ) SKEY 48 - ;
: PE ( -- e ) SKEY DUP 110 = IF DROP 1 0 PAIR ELSE DUP 99 = IF DROP PE PE PAIR 2 SWAP PAIR ELSE
  DUP 104 = IF DROP PE 3 SWAP PAIR ELSE DUP 116 = IF DROP PE 4 SWAP PAIR ELSE 48 - 0 SWAP PAIR THEN THEN THEN THEN ;
DEFER PC1 ( c -- c )
: PCS ( -- l ) SKEY DUP 125 = IF DROP NIL ELSE PC1 PCS CONS THEN ;
: PC1 ( c -- c ) DUP 58 = IF DROP DIGIT PE PAIR 0 SWAP PAIR ELSE DUP 123 = IF DROP PCS 1 SWAP PAIR ELSE
  DROP PE SKEY PC1 PAIR 2 SWAP PAIR THEN THEN ;
\ ---- trees and the store, dynamic
: READT ( -- t ) KEY 110 = IF NIL ELSE READT READT CONS THEN ;
: PRINT ( t -- ) NIL? IF DROP 110 EMIT ELSE 99 EMIT UNCONS SWAP PRINT PRINT THEN ;
: HD ( t -- t ) NIL? IF ELSE UNCONS DROP THEN ;
: TL ( t -- t ) NIL? IF ELSE UNCONS NIP THEN ;
: GET ( st k -- st v ) DUP 0 = IF DROP UNPAIR SWAP DUP -ROT -ROT PAIR SWAP
  ELSE 1 - SWAP UNPAIR ROT GET -ROT PAIR SWAP THEN ;
\ p = ( x . st ): the store with variable k set to x
: SETP ( p k -- st ) DUP 0 = IF DROP UNPAIR UNPAIR NIP PAIR
  ELSE 1 - SWAP UNPAIR UNPAIR ROT SWAP PAIR ROT SETP PAIR THEN ;
: SET ( st x k -- st ) -ROT SWAP PAIR SWAP SETP ;
: NILS ( n -- st ) DUP 0 = IF ELSE 1 - NILS NIL SWAP PAIR THEN ;
: STORE ( x n -- st ) 1 - NILS PAIR ;
\ ---- running
: EVAL ( st e -- st v ) UNPAIR SWAP
  DUP 0 = IF DROP GET ELSE DUP 1 = IF DROP DROP NIL ELSE DUP 2 = IF DROP UNPAIR -ROT EVAL ROT SWAP -ROT EVAL ROT SWAP CONS ELSE
  3 = IF EVAL HD ELSE EVAL TL THEN THEN THEN THEN ;
DEFER EXEC ( st c -- st )
: EXECS ( st l -- st ) NIL? IF DROP ELSE UNCONS -ROT EXEC SWAP EXECS THEN ;
: WHILE ( st w -- st ) DUP UNPAIR DROP ROT SWAP EVAL NIL? IF DROP NIP ELSE DROP SWAP DUP UNPAIR NIP ROT SWAP EXEC SWAP WHILE THEN ;
: EXEC ( st c -- st ) UNPAIR SWAP
  DUP 0 = IF DROP UNPAIR SWAP -ROT EVAL ROT SET ELSE 1 = IF EXECS ELSE WHILE THEN THEN ;
: MAIN ( -- ) DIGIT SKEY PC1 DIGIT PAIR READT ROT STORE SWAP UNPAIR -ROT EXEC SWAP GET PRINT DROP ;
