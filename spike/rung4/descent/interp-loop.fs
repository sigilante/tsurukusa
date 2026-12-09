\ descent: RUN
\ tlmix: runaway
\ An interpreter that never moves its program counter: the static exit is never taken.
: SKEY ( -- c ) KEY ;
: NIL ( -- l ) 0 0 PAIR 0 SWAP PAIR ;
: CONS ( h t -- l ) PAIR 1 SWAP PAIR ;
: NIL? ( l -- l f ) UNPAIR OVER 0 = -ROT PAIR SWAP ;
: UNCONS ( l -- h t ) UNPAIR SWAP DROP UNPAIR ;
: -ROT ( a b c -- c a b ) ROT ROT ;
: LIST3 ( -- l ) 1 2 3 NIL CONS CONS CONS ;
: RUN ( prog pc -- ) OVER OVER LOOK DUP 0 = IF DROP DROP DROP ELSE KEY EMIT DROP RUN THEN ;
: LOOK ( prog pc -- x ) DROP UNPAIR DROP ;
: MAIN ( -- ) 1 0 PAIR 0 RUN ;
