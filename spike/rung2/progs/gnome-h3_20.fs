: READ ( n -- n ) KEY DUP 48 < IF DROP ELSE 48 - SWAP 10 * + READ THEN ;
: . ( n -- ) DUP 10 < IF 48 + EMIT ELSE 10 /MOD . 48 + EMIT THEN ;
: NIP ( a b -- b ) SWAP DROP ;
: 2DUP ( a b -- a b a b ) OVER OVER ;
: CD ( n i -- ) DUP 0 = IF DROP DROP ELSE OVER 3 < IF 65 EMIT ELSE 66 EMIT THEN 1 - CD THEN ;
: MAIN ( -- ) 0 READ 20 CD 10 EMIT ;
