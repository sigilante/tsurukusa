: READ ( n -- n ) KEY DUP 48 < IF DROP ELSE 48 - SWAP 10 * + READ THEN ;
: . ( n -- ) DUP 10 < IF 48 + EMIT ELSE 10 /MOD . 48 + EMIT THEN ;
DEFER B ( n -- ) DEFER C ( n -- )
: A ( n -- ) DUP 0 = IF DROP ELSE 1 - 65 EMIT B THEN ;
: B ( n -- ) DUP 0 = IF DROP ELSE 1 - 66 EMIT C THEN ;
: C ( n -- ) DUP 0 = IF DROP ELSE 1 - 67 EMIT A THEN ;
: MAIN ( -- ) 0 READ A 10 EMIT ;
