\ spec: ROW=R0/R+/R-/RX,PAIRS=1
\ static: 0
\ dynamic: abbxcghij
\ Words that reach the row only through an arm or through other words, with a slot held over it; and a pair
\ that holds the row, whose other half is dynamic in one arm.
: SKEY ( -- c ) KEY ;
: R0 ( -- R ) 0 ;
: R+ ( R v -- R ) PAIR ;
: R- ( R -- R v ) UNPAIR ;
: RX ( R -- ) DROP ;
: A1 ( R f -- R ) IF R- 1 + R+ ELSE R- DROP 65 R+ THEN ;
: A2 ( R -- R ) KEY 98 = A1 ;
: A3 ( R -- R ) A2 KEY SWAP A2 SWAP EMIT ;
: B1 ( R f -- R ) IF ELSE KEY R+ THEN ;
: HALF ( R f -- p ) IF 66 PAIR ELSE KEY PAIR THEN ;
: MAIN ( -- )
  SKEY 48 - R0 KEY R+ KEY SWAP A3 SWAP EMIT SWAP B1 KEY 103 = HALF UNPAIR EMIT R- EMIT R- EMIT RX ;
