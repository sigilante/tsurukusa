\ spec: READ,WALK,RUN
\ A Turing machine interpreter (Jones, Gomard and Sestoft, Partial Evaluation, ch. 4). The program is static, read by SKEY,
\ one instruction after another to a semicolon: R (right), L (left), Wa (write a), Gn (goto n), Ian (if a goto n), where
\ n is one character, the instruction's index plus 48 (so 0 is the first). The tape is dynamic, read by KEY to a full
\ stop: Left holds the symbols left of the head, nearest first; Right the scanned symbol and those after it. Past either
\ end the tape is blank, B. Running off the end of the program halts, printing Right: the
\ blanks written are printed; moving or testing past the end does not add one.
: SKEY ( -- c ) KEY ;
: NIL ( -- l ) 0 0 PAIR 0 SWAP PAIR ;
: CONS ( h t -- l ) PAIR 1 SWAP PAIR ;
: NIL? ( l -- l f ) UNPAIR OVER 0 = ROT ROT PAIR SWAP ;
: UNCONS ( l -- h t ) UNPAIR SWAP DROP UNPAIR ;
: -ROT ( a b c -- c a b ) ROT ROT ;
\ ---- the program, static: a list of instructions ( op . arg ), arg ( a . n ) for I; K = ( program . pc )
: INSTR ( c -- i ) DUP 87 = IF SKEY PAIR ELSE DUP 71 = IF SKEY 48 - PAIR ELSE DUP 73 = IF SKEY SKEY 48 - PAIR PAIR ELSE 0 PAIR THEN THEN THEN ;
: PARSE ( p -- p ) SKEY DUP 59 = IF DROP ELSE INSTR SWAP CONS PARSE THEN ;
: REVONTO ( acc l -- l ) NIL? IF DROP ELSE UNCONS -ROT SWAP CONS SWAP REVONTO THEN ;
: PROGRAM ( -- p ) NIL NIL PARSE REVONTO ;
\ The instruction at n, and whether there is one.
: SKIP ( l n -- i f ) SWAP NIL? IF DROP DROP 0 0 PAIR 0 ELSE UNCONS ROT DUP 0 = IF DROP DROP 1 ELSE 1 - ROT DROP SKIP THEN THEN ;
: NEXT ( K -- K ) UNPAIR 1 + PAIR ;
: JUMP ( K n -- K ) SWAP UNPAIR DROP SWAP PAIR ;
\ ---- the tape, dynamic: T = ( Left . Right )
: FIRST ( l -- t s ) NIL? IF 66 ELSE UNCONS SWAP THEN ;
: RIGHT ( T -- T ) UNPAIR FIRST ROT CONS SWAP PAIR ;
: LEFT ( T -- T ) UNPAIR SWAP FIRST ROT CONS PAIR ;
: WRITE ( T a -- T ) SWAP UNPAIR FIRST DROP ROT SWAP CONS PAIR ;
\ The scanned symbol, Right unchanged (a blank past the end is not added to it, as in the book).
: PEEK ( l -- l s ) NIL? IF 66 ELSE UNCONS OVER -ROT CONS SWAP THEN ;
: SCAN ( T -- T s ) UNPAIR PEEK -ROT PAIR SWAP ;
: READ ( -- l ) KEY DUP 46 = IF DROP NIL ELSE READ CONS THEN ;
: WALK ( l -- ) NIL? IF DROP ELSE UNCONS SWAP EMIT WALK THEN ;
: HALT ( T -- ) UNPAIR SWAP DROP WALK ;
\ ---- running
DEFER RUN ( T K -- )
: IFGO ( T K arg -- ) ROT SCAN ROT UNPAIR -ROT = IF ROT SWAP JUMP RUN ELSE DROP SWAP NEXT RUN THEN ;
: STEP ( T K i -- ) UNPAIR SWAP
  DUP 82 = IF DROP DROP SWAP RIGHT SWAP NEXT RUN ELSE
  DUP 76 = IF DROP DROP SWAP LEFT SWAP NEXT RUN ELSE
  DUP 87 = IF DROP ROT SWAP WRITE SWAP NEXT RUN ELSE
  71 = IF JUMP RUN ELSE IFGO THEN THEN THEN THEN ;
: RUN ( T K -- ) DUP UNPAIR SKIP IF STEP ELSE DROP DROP HALT THEN ;
: MAIN ( -- ) PROGRAM 0 PAIR NIL READ PAIR SWAP RUN ;
