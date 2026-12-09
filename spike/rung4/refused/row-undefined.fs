\ // error: `NOPE`, among the points, is not defined
\ spec: ROW=R0/NOPE/R-/RX
: R0 ( -- R ) 0 ;
: R+ ( R v -- R ) PAIR ;
: R- ( R -- R v ) UNPAIR ;
: RX ( R -- ) DROP ;
: MAIN ( -- ) R0 RX ;
