: READ ( n -- n ) KEY DUP 48 < IF DROP ELSE 48 - SWAP 10 * + READ THEN ;
: . ( n -- ) DUP 10 < IF 48 + EMIT ELSE 10 /MOD . 48 + EMIT THEN ;
: NIP ( a b -- b ) SWAP DROP ;
: 2DUP ( a b -- a b a b ) OVER OVER ;
: W ( i b -- i ) 2DUP = IF DROP ELSE SWAP 1 + SWAP W THEN ;
: K ( n -- ) DUP 3 < IF 5 ELSE 6 THEN 0 SWAP W DROP DROP ;
: MAIN ( -- ) 0 READ K 10 EMIT ;
