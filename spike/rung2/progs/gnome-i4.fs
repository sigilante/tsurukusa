: READ ( n -- n ) KEY DUP 48 < IF DROP ELSE 48 - SWAP 10 * + READ THEN ;
: . ( n -- ) DUP 10 < IF 48 + EMIT ELSE 10 /MOD . 48 + EMIT THEN ;
: NIP ( a b -- b ) SWAP DROP ;
: 2DUP ( a b -- a b a b ) OVER OVER ;
DEFER B ( n -- m )
: A ( n -- m ) DUP 0 = IF ELSE 1 - B 2 + THEN ;
: B ( n -- m ) DUP 0 = IF ELSE 1 - A 3 + THEN ;
: MAIN ( -- ) 0 READ A . 10 EMIT ;
