\ // error: slots are held over the row at a call: any at a memo point's, or more than 4
\ spec: ROW=R0/R+/R-/RX
: R0 ( -- R ) 0 ;
: R+ ( R v -- R ) PAIR ;
: R- ( R -- R v ) UNPAIR ;
: RX ( R -- ) DROP ;
: W ( R -- R ) 1 R+ ;
: MAIN ( -- ) KEY KEY KEY KEY KEY R0 W R- EMIT RX EMIT EMIT EMIT EMIT EMIT ;
