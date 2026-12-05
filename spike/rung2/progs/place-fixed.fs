: READ ( n -- n ) KEY DUP 48 < IF DROP ELSE 48 - SWAP 10 * + READ THEN ;
: . ( n -- ) DUP 10 < IF 48 + EMIT ELSE 10 /MOD . 48 + EMIT THEN ;
: T ( y z x -- z y f ) ROT DUP ROT SWAP = ;
: MAIN ( -- ) 0 READ DUP 1 + OVER 2 + T . . . 10 EMIT ;
