\ spec: 
\ static: 
\ dynamic: 0abcd
\ The 1 is lifted from under three dynamic values, a shuffle that needs PAIR.
: OUT ( a b c d -- ) EMIT EMIT EMIT EMIT ;
: MAIN ( -- ) KEY 48 = IF 1 KEY KEY KEY ELSE KEY KEY KEY KEY THEN OUT ;
