\ Two static counters that grow together, one of them by a computed step.
: -ROT ( a b c -- c a b ) ROT ROT ;
: . ( n -- ) DUP 10 < IF 48 + EMIT ELSE 10 /MOD . 48 + EMIT THEN ;
: C2 ( n i j -- ) ROT DUP 0 = IF DROP DROP DROP ELSE 1 - -ROT OVER + . 1 + DUP 2 * C2 THEN ;
: E ( n -- ) 0 0 C2 ;
