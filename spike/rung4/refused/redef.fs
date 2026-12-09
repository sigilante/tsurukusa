\ // error: `DIGIT` is defined again with another effect
\ SHOW was checked against the first DIGIT, and would run the second.
: DIGIT ( n -- c ) 48 + ;
: SHOW ( n -- ) DIGIT EMIT ;
: DIGIT ( a b -- c ) + ;
: MAIN ( -- ) 0 SHOW 10 EMIT ;
