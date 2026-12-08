\ // error: a shuffle needs PAIR, or more than 6 steps
\ bta.py takes this one: the 1 is lifted from under three dynamic values, a shuffle that needs PAIR.
: OUT ( a b c d -- ) EMIT EMIT EMIT EMIT ;
: MAIN ( -- ) KEY IF 1 KEY KEY KEY ELSE KEY KEY KEY KEY THEN OUT ;
