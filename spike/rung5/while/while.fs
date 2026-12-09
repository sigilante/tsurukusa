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
\ A variable read through h and t: kp = ( k . p ), p the selectors (3 h, 4 t) innermost first. The tree is not copied,
\ only the part selected, the rest being put back (GETP); or, when the variable is not read again before it is set, the
\ part is taken and nil left in its place (TAKEP).
DEFER SEL ( x p -- x v )
: SELH ( x p -- x v ) SWAP NIL? IF NIP DUP ELSE UNCONS -ROT SWAP SEL -ROT SWAP CONS SWAP THEN ;
: SELT ( x p -- x v ) SWAP NIL? IF NIP DUP ELSE UNCONS ROT SEL -ROT CONS SWAP THEN ;
: SEL ( x p -- x v ) NIL? IF DROP DUP ELSE UNCONS SWAP 3 = IF SELH ELSE SELT THEN THEN ;
: SELD ( x p -- v ) NIL? IF DROP ELSE UNCONS SWAP 3 = IF SWAP HD SWAP SELD ELSE SWAP TL SWAP SELD THEN THEN ;
: GETP ( st kp -- st v ) DUP UNPAIR DROP 0 = IF UNPAIR NIP SWAP UNPAIR -ROT SWAP SEL -ROT SWAP PAIR SWAP
  ELSE UNPAIR SWAP 1 - SWAP PAIR SWAP UNPAIR ROT GETP -ROT PAIR SWAP THEN ;
\ The same, but for whether the part is nil, so that a loop's test copies nothing.
DEFER SELN ( x p -- x f )
: SELNH ( x p -- x f ) SWAP NIL? IF NIP NIL? ELSE UNCONS -ROT SWAP SELN -ROT SWAP CONS SWAP THEN ;
: SELNT ( x p -- x f ) SWAP NIL? IF NIP NIL? ELSE UNCONS ROT SELN -ROT CONS SWAP THEN ;
: SELN ( x p -- x f ) NIL? IF DROP NIL? ELSE UNCONS SWAP 3 = IF SELNH ELSE SELNT THEN THEN ;
: GETPN ( st kp -- st f ) DUP UNPAIR DROP 0 = IF UNPAIR NIP SWAP UNPAIR -ROT SWAP SELN -ROT SWAP PAIR SWAP
  ELSE UNPAIR SWAP 1 - SWAP PAIR SWAP UNPAIR ROT GETPN -ROT PAIR SWAP THEN ;
: TAKEP ( st kp -- st v ) DUP UNPAIR DROP 0 = IF UNPAIR NIP SWAP UNPAIR NIL SWAP PAIR -ROT SWAP SELD
  ELSE UNPAIR SWAP 1 - SWAP PAIR SWAP UNPAIR ROT TAKEP -ROT PAIR SWAP THEN ;
\ p = ( x . st ): the store with variable k set to x
: SETP ( p k -- st ) DUP 0 = IF DROP UNPAIR UNPAIR NIP PAIR
  ELSE 1 - SWAP UNPAIR UNPAIR ROT SWAP PAIR ROT SETP PAIR THEN ;
: SET ( st x k -- st ) -ROT SWAP PAIR SWAP SETP ;
: NILS ( n -- st ) DUP 0 = IF ELSE 1 - NILS NIL SWAP PAIR THEN ;
: STORE ( x n -- st ) 1 - NILS PAIR ;
\ ---- running
\ Static: whether e is a variable read through h and t, and which; how often e reads variable k.
: PATHA ( acc e -- kp f ) UNPAIR SWAP DUP 0 = IF DROP SWAP PAIR 1 ELSE DUP 3 < IF DROP DROP DROP 0 0 PAIR 0
  ELSE ROT CONS SWAP PATHA THEN THEN ;
: PATH ( e -- kp f ) NIL SWAP PATHA ;
: OCC ( e k -- n ) SWAP UNPAIR SWAP DUP 0 = IF DROP = IF 1 ELSE 0 THEN ELSE DUP 1 = IF DROP DROP DROP 0 ELSE
  2 = IF UNPAIR ROT DUP ROT SWAP OCC -ROT OCC + ELSE SWAP OCC THEN THEN THEN ;
\ em = ( e . m ): m is a variable that e may take rather than copy, or 99.
: EVAL ( st em -- st v ) DUP UNPAIR DROP PATH IF SWAP UNPAIR NIP OVER UNPAIR DROP = IF TAKEP ELSE GETP THEN
  ELSE DROP UNPAIR SWAP UNPAIR SWAP DUP 1 = IF DROP DROP DROP NIL
  ELSE DUP 2 = IF DROP UNPAIR ROT DUP -ROT PAIR -ROT PAIR ROT SWAP EVAL ROT SWAP -ROT EVAL ROT SWAP CONS
  ELSE -ROT SWAP PAIR ROT SWAP EVAL ROT 3 = IF HD ELSE TL THEN THEN THEN THEN ;
: TESTE ( st e -- st f ) DUP PATH IF NIP GETPN ELSE DROP 99 PAIR EVAL NIL? NIP THEN ;
\ An assignment k := E: E takes k if it reads it once, as k is set after.
: MV ( kE -- Em k ) UNPAIR OVER OVER SWAP OCC 1 = IF OVER ELSE 99 THEN PAIR SWAP ;
DEFER EXEC ( st c -- st )
: EXECS ( st l -- st ) NIL? IF DROP ELSE UNCONS -ROT EXEC SWAP EXECS THEN ;
: WHILE ( st w -- st ) DUP UNPAIR DROP ROT SWAP TESTE IF NIP ELSE SWAP DUP UNPAIR NIP ROT SWAP EXEC SWAP WHILE THEN ;
: EXEC ( st c -- st ) UNPAIR SWAP
  DUP 0 = IF DROP MV -ROT EVAL ROT SET ELSE 1 = IF EXECS ELSE WHILE THEN THEN ;
: MAIN ( -- ) DIGIT SKEY PC1 DIGIT PAIR READT ROT STORE SWAP UNPAIR -ROT EXEC SWAP NIL PAIR GETP PRINT DROP ;
