\ spec: 
\ static: 001
\ dynamic: x
: SKEY ( -- c ) KEY ;
: MAIN ( -- ) ." hi " SKEY 48 = IF MAIN ELSE KEY EMIT THEN ;
