\ // error: slots are held over the row at a call: any at a memo point's, or more than 4
\ spec: W:1:1,ROW=R0/R+/R-/RX
: R0 ( -- R ) 0 ;
: R+ ( R v -- R ) PAIR ;
: R- ( R -- R v ) UNPAIR ;
: RX ( R -- ) DROP ;
: W ( R n -- R ) DROP 1 R+ ;
: MAIN ( -- ) KEY R0 1 W R- EMIT RX EMIT ;
