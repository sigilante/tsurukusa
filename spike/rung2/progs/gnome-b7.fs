: READ ( n -- n ) KEY DUP 48 < IF DROP ELSE 48 - SWAP 10 * + READ THEN ;
: . ( n -- ) DUP 10 < IF 48 + EMIT ELSE 10 /MOD . 48 + EMIT THEN ;
: TWO ( a -- b c ) DUP 1 + SWAP 2 * ;
: THREE ( a -- b c d ) TWO SWAP OVER ;
: MAIN ( -- ) 0 READ THREE . . . 10 EMIT ;
