: READ ( n -- n ) KEY DUP 48 < IF DROP ELSE 48 - SWAP 10 * + READ THEN ;
: . ( n -- ) DUP 10 < IF 48 + EMIT ELSE 10 /MOD . 48 + EMIT THEN ;
: F ( n -- m ) DUP 3 < IF 10 + ELSE 20 + THEN ;
: MAIN ( -- ) 0 READ F F F . 10 EMIT ;
