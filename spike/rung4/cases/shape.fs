\ spec: PAIRS=1
\ static: 001
\ dynamic: x
\ W gives a static value in the first round of the analysis and a pair in a later one.
: SKEY ( -- c ) KEY ;
: W ( -- p ) SKEY 48 = IF W UNPAIR DROP 1 PAIR ELSE 1 KEY PAIR THEN ;
: MAIN ( -- ) W UNPAIR EMIT EMIT ;
