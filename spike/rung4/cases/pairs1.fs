\ spec: W2,PAIRS=2
\ static: 0000000000
\ Pairs kept apart to depth 2: not for bta.fs (check.sh bta leaves it out).
: SKEY ( -- c ) KEY ;
: W0 ( x x -- x ) KEY DUP DUP DUP DROP DROP DROP DROP DROP DROP SKEY ;
: W1 ( x -- ) DROP ;
: W2 ( x x -- ) W0 DUP * KEY PAIR 2 DROP DROP ;
: MAIN ( -- ) 2 KEY PAIR KEY SKEY DUP KEY ROT KEY SWAP PAIR DUP PAIR UNPAIR UNPAIR EMIT EMIT UNPAIR EMIT EMIT EMIT EMIT EMIT UNPAIR EMIT EMIT ;
