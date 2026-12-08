\ spec: W
\ static: 
\ dynamic: abc
\ The two calls of W have the same hash (SVH), and are two residual words.
: SKEY ( -- c ) KEY ;
: W ( a b -- ) KEY + 48 + EMIT 65 + EMIT ;
: MAIN ( -- ) 0 31 W 1 0 W 0 31 W ;
