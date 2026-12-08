\ // error: a memo point takes the row, and its widths are not given (WORD:i:j) or not static
\ spec: W,ROW=R0/R+/R-/RX
: R0 ( -- R ) 0 ;
: R+ ( R v -- R ) PAIR ;
: R- ( R -- R v ) UNPAIR ;
: RX ( R -- ) DROP ;
: W ( n R -- R ) SWAP DROP 1 R+ ;
: MAIN ( -- ) 1 R0 W R- EMIT RX ;
