\ descent: L
\ tlmix: runaway
\ Counts up from 1; its exit, 0, is reached only after wrapping.
: SKEY ( -- c ) KEY ;
: NIL ( -- l ) 0 0 PAIR 0 SWAP PAIR ;
: CONS ( h t -- l ) PAIR 1 SWAP PAIR ;
: NIL? ( l -- l f ) UNPAIR OVER 0 = -ROT PAIR SWAP ;
: UNCONS ( l -- h t ) UNPAIR SWAP DROP UNPAIR ;
: -ROT ( a b c -- c a b ) ROT ROT ;
: LIST3 ( -- l ) 1 2 3 NIL CONS CONS CONS ;
: L ( n -- ) DUP 0 = IF DROP ELSE KEY EMIT 1 + L THEN ;
: MAIN ( -- ) 1 L ;
