: READ ( n -- n ) KEY DUP 48 < IF DROP ELSE 48 - SWAP 10 * + READ THEN ;
: . ( n -- ) DUP 10 < IF 48 + EMIT ELSE 10 /MOD . 48 + EMIT THEN ;
: NIP ( a b -- b ) SWAP DROP ;
: 2DUP ( a b -- a b a b ) OVER OVER ;
DEFER B ( n i -- ) DEFER C ( n i -- )
: A ( n i -- ) DUP 6 = IF DROP DROP ELSE OVER 3 < IF 1 + 65 EMIT ELSE 1 + 97 EMIT THEN B THEN ;
: B ( n i -- ) DUP 6 = IF DROP DROP ELSE OVER 3 < IF 1 + 66 EMIT ELSE 1 + 98 EMIT THEN C THEN ;
: C ( n i -- ) DUP 6 = IF DROP DROP ELSE OVER 3 < IF 1 + 67 EMIT ELSE 1 + 99 EMIT THEN A THEN ;
: MAIN ( -- ) 0 READ 0 A 10 EMIT ;
