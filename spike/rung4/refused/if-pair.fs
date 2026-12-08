\ // error: IF on a pair
\ spec: PAIRS=1
: MAIN ( -- ) 1 KEY PAIR IF 65 EMIT ELSE 66 EMIT THEN ;
