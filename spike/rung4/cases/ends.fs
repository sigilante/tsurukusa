\ spec: P
\ static: 3
\ dynamic: abcdefghijklmnopqrstuvwxyz
\ Loops that only a static IF ends, from within a dynamic IF, and from its second arm only.
: SKEY ( -- c ) KEY ;
: P ( x -- ) DUP 109 < IF EMIT KEY P ELSE EMIT THEN ;
: Q ( s -- ) DUP IF KEY 99 < IF 65 EMIT 1 - Q ELSE 1 - Q 66 EMIT THEN ELSE DROP KEY P THEN ;
: R ( s -- ) DUP 0 = IF DROP ELSE 1 - KEY EMIT R THEN ;
: MAIN ( -- ) SKEY 48 - DUP Q R 10 EMIT ;
