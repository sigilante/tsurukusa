: READ ( n -- n ) KEY DUP 48 < IF DROP ELSE 48 - SWAP 10 * + READ THEN ;
: . ( n -- ) DUP 10 < IF 48 + EMIT ELSE 10 /MOD . 48 + EMIT THEN ;
: NIP ( a b -- b ) SWAP DROP ;
: 2DUP ( a b -- a b a b ) OVER OVER ;
: R ( n i -- ) DUP 4 = IF DROP DROP ELSE OVER 3 < IF DUP 48 + EMIT 1 + R ELSE 1 + DUP 48 + EMIT 1 + R THEN THEN ;
: MAIN ( -- ) 0 READ 0 R 10 EMIT ;
