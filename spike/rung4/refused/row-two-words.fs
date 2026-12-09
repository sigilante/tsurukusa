\ // error: the row is copied, dropped, joined with something else, used as a value, or not where it must be
\ spec: ROW=R0/R+/R-/RX
: R0 ( -- R ) 0 ;
: R+ ( R v -- R ) PAIR ;
: R- ( R -- R v ) UNPAIR ;
: RX ( R -- ) DROP ;
: W ( R -- R ) R0 RX ;
: MAIN ( -- ) R0 W RX ;
