\ // error: the memo point `PAIRS=2` is not defined
\ spec: PAIRS=2
\ bta.py takes this one.
: MAIN ( -- ) 1 KEY PAIR UNPAIR EMIT EMIT ;
