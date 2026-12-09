\ A word defined again must keep its effect: SHOW was checked against the first.
: DIGIT ( n -- c ) 48 + ;
: SHOW ( n -- ) DIGIT EMIT ;
: DIGIT ( a b -- c ) + ;
: MAIN ( -- ) 0 SHOW 10 EMIT ;
