: READ ( n -- n ) KEY DUP 48 < IF DROP ELSE 48 - SWAP 10 * + READ THEN ;
: . ( n -- ) DUP 10 < IF 48 + EMIT ELSE 10 /MOD . 48 + EMIT THEN ;
: NIP ( a b -- b ) SWAP DROP ;
: 2DUP ( a b -- a b a b ) OVER OVER ;
: D ( n -- r ) DUP 0 = IF ELSE 1 - D 1 + THEN ;
: MAIN ( -- ) 0 READ D . 10 EMIT ;
