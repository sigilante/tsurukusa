\ The interpreter specialized to FIB by hand, keeping the object stack as a
\ run-time list in the interpreter's own representation (cell = 1 . (h . t)).
\ The program text and the dispatch on item codes are gone; the stack is not.
: NIP ( a b -- b ) SWAP DROP ;
: -ROT ( a b c -- c a b ) ROT ROT ;
: NIL ( -- l ) 0 0 PAIR 0 SWAP PAIR ;
: CONS ( h t -- l ) PAIR 1 SWAP PAIR ;
: UNCONS ( l -- h t ) UNPAIR NIP UNPAIR ;
: POP ( S -- S v ) UNCONS SWAP ;
: PUSH ( S v -- S ) SWAP CONS ;
: R-DUP ( S -- S ) POP DUP -ROT PUSH SWAP PUSH ;
: R-SWAP ( S -- S ) POP SWAP POP ROT SWAP -ROT PUSH SWAP PUSH ;
: R-< ( S -- S ) POP SWAP POP ROT < PUSH ;
: R-+ ( S -- S ) POP SWAP POP ROT + PUSH ;
: R-- ( S -- S ) POP SWAP POP ROT - PUSH ;
: FIB-R ( S -- S )
  R-DUP 2 PUSH R-< POP IF ELSE R-DUP 1 PUSH R-- FIB-R R-SWAP 2 PUSH R-- FIB-R R-+ THEN ;
: . ( n -- ) DUP 10 < IF 48 + EMIT ELSE 10 /MOD . 48 + EMIT THEN ;
: MAIN ( -- ) NIL 20 PUSH FIB-R POP . DROP 10 EMIT ;
