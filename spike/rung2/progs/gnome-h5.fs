: READ ( n -- n ) KEY DUP 48 < IF DROP ELSE 48 - SWAP 10 * + READ THEN ;
: . ( n -- ) DUP 10 < IF 48 + EMIT ELSE 10 /MOD . 48 + EMIT THEN ;
: NIP ( a b -- b ) SWAP DROP ;
: 2DUP ( a b -- a b a b ) OVER OVER ;
: F ( n i -- n i ) 1 + OVER 3 < IF 2 + THEN ;
: R ( n i -- ) DUP 20 < IF DUP . F R ELSE DROP DROP THEN ;
: MAIN ( -- ) 0 READ 0 R 10 EMIT ;
