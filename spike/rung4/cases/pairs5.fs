\ spec: W0,PAIRS=2
\ static: 0000000000
\ Pairs kept apart to depth 2: not for bta.fs (check.sh bta leaves it out).
: SKEY ( -- c ) KEY ;
: W0 ( x x -- x ) DUP ROT DROP DROP DROP SKEY ;
: MAIN ( -- ) 2 DUP KEY < EMIT EMIT ;
