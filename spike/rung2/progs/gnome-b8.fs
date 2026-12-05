: READ ( n -- n ) KEY DUP 48 < IF DROP ELSE 48 - SWAP 10 * + READ THEN ;
: . ( n -- ) DUP 10 < IF 48 + EMIT ELSE 10 /MOD . 48 + EMIT THEN ;
: S ( n -- s ) DUP 0 = IF ELSE DUP 1 - S SWAP 3 * + THEN ;
: MAIN ( -- ) 0 READ S . 10 EMIT ;
