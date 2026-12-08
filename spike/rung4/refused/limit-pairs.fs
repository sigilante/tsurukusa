\ // error: `PAIRS=2`, among the points, is not defined
\ spec: PAIRS=2
\ bta.py takes this one.
: MAIN ( -- ) 1 KEY PAIR UNPAIR EMIT EMIT ;
