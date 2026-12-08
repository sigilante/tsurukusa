\ spec: 
\ static: 12
\ error: 4
: SKEY ( -- c ) KEY ;
: MAIN ( -- ) KEY 0 = IF SKEY EMIT ELSE 65 EMIT THEN ;
