: L ( a b c d n -- a b c d ) DUP 0 = IF DROP ELSE 1 - ROT ROT L THEN ;
: MAIN ( -- ) KEY KEY KEY KEY KEY 48 - L EMIT EMIT EMIT EMIT 10 EMIT ;
