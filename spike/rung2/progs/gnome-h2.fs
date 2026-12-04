: READ ( n -- n ) KEY DUP 48 < IF DROP ELSE 48 - SWAP 10 * + READ THEN ;
: . ( n -- ) DUP 10 < IF 48 + EMIT ELSE 10 /MOD . 48 + EMIT THEN ;
: NIP ( a b -- b ) SWAP DROP ;
: 2DUP ( a b -- a b a b ) OVER OVER ;
: G ( n p -- ) OVER 0 = IF DROP DROP ELSE SWAP 1 - SWAP UNPAIR 1 + SWAP 2 + PAIR DUP UNPAIR + . G THEN ;
: MAIN ( -- ) 0 READ 0 0 PAIR G 10 EMIT ;
