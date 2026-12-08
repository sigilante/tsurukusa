\ // error: ROW= is not four words ( -- R ) ( R v -- R ) ( R -- R v ) ( R -- )
\ spec: ROW=R0/R+/R-/RX/RX
: R0 ( -- R ) 0 ;
: R+ ( R v -- R ) PAIR ;
: R- ( R -- R v ) UNPAIR ;
: RX ( R -- ) DROP ;
: MAIN ( -- ) R0 RX ;
