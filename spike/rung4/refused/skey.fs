\ // error: SKEY is not ( -- c )
: SKEY ( a b -- c ) + ;
: MAIN ( -- ) 1 2 SKEY EMIT ;
