\ // error: a shuffle needs more than 6 steps
\ bta.py takes this one: the 1 is lifted from under four dynamic values, in more than 6 steps.
: OUT ( a b c d e -- ) EMIT EMIT EMIT EMIT EMIT ;
: MAIN ( -- ) KEY IF 1 KEY KEY KEY KEY ELSE KEY KEY KEY KEY KEY THEN OUT ;
