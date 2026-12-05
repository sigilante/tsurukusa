: READ ( n -- n ) KEY DUP 48 < IF DROP ELSE 48 - SWAP 10 * + READ THEN ;
: . ( n -- ) DUP 10 < IF 48 + EMIT ELSE 10 /MOD . 48 + EMIT THEN ;
: NIP ( a b -- b ) SWAP DROP ;
: 2DUP ( a b -- a b a b ) OVER OVER ;
: P1 ( a b -- p ) PAIR ;
: P2 ( p -- a b ) UNPAIR ;
: MAIN ( -- ) 0 READ DUP 1 + P1 DUP P2 . . P2 + . 10 EMIT ;
