\ // error: a memo point takes the row, and its widths are not given (WORD:i:j) or not static
\ spec: W:1:1,ROW=R0/R+/R-/RX
: R0 ( -- R ) 0 ;
: R+ ( R v -- R ) PAIR ;
: R- ( R -- R v ) UNPAIR ;
: RX ( R -- ) DROP ;
: W ( R n -- R ) DROP 1 R+ ;
: MAIN ( -- ) R0 KEY W R- EMIT RX ;
