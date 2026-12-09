\ descent: A B
\ tlmix: runaway
\ A tests b, B counts a down: a wraps below 0, so the loop runs some 2^32 times.
: SKEY ( -- c ) KEY ;
: NIL ( -- l ) 0 0 PAIR 0 SWAP PAIR ;
: CONS ( h t -- l ) PAIR 1 SWAP PAIR ;
: NIL? ( l -- l f ) UNPAIR OVER 0 = -ROT PAIR SWAP ;
: UNCONS ( l -- h t ) UNPAIR SWAP DROP UNPAIR ;
: -ROT ( a b c -- c a b ) ROT ROT ;
: LIST3 ( -- l ) 1 2 3 NIL CONS CONS CONS ;
DEFER B ( a b -- )
: A ( a b -- ) DUP 0 = IF DROP DROP ELSE KEY EMIT SWAP B THEN ;
: B ( a b -- ) KEY EMIT 1 - SWAP A ;
: MAIN ( -- ) 3 4 A ;
