: READ ( n -- n ) KEY DUP 48 < IF DROP ELSE 48 - SWAP 10 * + READ THEN ;
: . ( n -- ) DUP 10 < IF 48 + EMIT ELSE 10 /MOD . 48 + EMIT THEN ;
: MAIN ( -- ) 0 READ DUP 5 < IF ." small" ELSE ." big" THEN . 10 EMIT ;
