\ spec: M,PAIRS=1
\ static: 
\ dynamic: abc0d1e2f
\ Pairs kept apart that go into words and come out, with a half dynamic in one arm only, and in a pair.
: F ( p -- p ) UNPAIR 1 + SWAP PAIR ;
: M ( p -- p ) UNPAIR OVER + PAIR ;
: H ( f -- p ) IF 65 KEY PAIR ELSE KEY 66 PAIR THEN ;
: OUT ( p -- ) UNPAIR EMIT EMIT ;
: MAIN ( -- )
  67 KEY PAIR F OUT 1 KEY PAIR M OUT 2 KEY PAIR M OUT
  KEY 48 = H OUT KEY 48 = H OUT 68 KEY PAIR 69 PAIR UNPAIR EMIT OUT ;
