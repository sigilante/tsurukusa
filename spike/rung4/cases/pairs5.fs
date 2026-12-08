\ spec: W0,PAIRS=2
\ static: 0000000000
: SKEY ( -- c ) KEY ;
: W0 ( x x -- x ) DUP ROT DROP DROP DROP SKEY ;
: MAIN ( -- ) 2 DUP KEY < EMIT EMIT ;
