\ descent: 
\ tlmix: finished
: SKEY ( -- c ) KEY ;
: NIL ( -- l ) 0 0 PAIR 0 SWAP PAIR ;
: CONS ( h t -- l ) PAIR 1 SWAP PAIR ;
: NIL? ( l -- l f ) UNPAIR OVER 0 = -ROT PAIR SWAP ;
: UNCONS ( l -- h t ) UNPAIR SWAP DROP UNPAIR ;
: -ROT ( a b c -- c a b ) ROT ROT ;
: LIST3 ( -- l ) 1 2 3 NIL CONS CONS CONS ;
: L ( l -- ) NIL? IF DROP ELSE UNCONS SWAP KEY + EMIT L THEN ;
: MAIN ( -- ) LIST3 L ;
