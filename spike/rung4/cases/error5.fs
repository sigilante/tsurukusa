\ spec: 
\ static: 
\ error: 5
: SKEY ( -- c ) KEY ;
: MAIN ( -- ) KEY IF 1 ELSE 2 3 PAIR THEN DROP ;
