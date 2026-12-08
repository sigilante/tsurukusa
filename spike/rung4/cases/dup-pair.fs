\ spec: PAIRS=1
\ static: 
\ dynamic: 5
: SKEY ( -- c ) KEY ;
: MAIN ( -- ) 7 KEY PAIR DUP UNPAIR EMIT EMIT UNPAIR EMIT EMIT ;
