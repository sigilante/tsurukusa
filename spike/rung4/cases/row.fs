\ spec: M:1:2,ROW=R0/R+/R-/RX,PAIRS=1
\ static: 2
\ dynamic: abcdef
\ The row under slots held by this frame and by callers, in a pair, in a join, and through a memo point.
: SKEY ( -- c ) KEY ;
: R0 ( -- R ) 0 ;
: R+ ( R v -- R ) PAIR ;
: R- ( R -- R v ) UNPAIR ;
: RX ( R -- ) DROP ;
: IN ( R v -- R ) SWAP KEY R+ SWAP R+ ;
: M ( R i o k -- R ) ROT ROT DROP DROP DUP 0 = IF DROP ELSE SWAP R- 1 + R+ SWAP 1 - 1 1 ROT M THEN ;
: ARM ( p -- p ) UNPAIR SWAP R- 99 = IF 1 R+ ELSE KEY R+ THEN SWAP PAIR ;
: MAIN ( -- )
  SKEY 48 - R0 KEY R+ 7 PAIR ARM UNPAIR DROP   \ the row in a pair, then alone
  KEY SWAP 66 IN                               \ one slot held over it by the caller
  R- SWAP R- SWAP ROT ROT EMIT EMIT SWAP EMIT SWAP 1 1 ROT M R- EMIT RX ;
