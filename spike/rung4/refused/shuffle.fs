\ // error: a shuffle needs PAIR, or more than 6 steps
\ spec: W
: W ( a b c d e f g h -- h g f e d c b a ) ;
: MAIN ( -- ) 1 2 3 4 5 6 7 KEY W EMIT EMIT EMIT EMIT EMIT EMIT EMIT EMIT ;
