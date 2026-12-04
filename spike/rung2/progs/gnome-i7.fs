: READ ( n -- n ) KEY DUP 48 < IF DROP ELSE 48 - SWAP 10 * + READ THEN ;
: . ( n -- ) DUP 10 < IF 48 + EMIT ELSE 10 /MOD . 48 + EMIT THEN ;
: NIP ( a b -- b ) SWAP DROP ;
: 2DUP ( a b -- a b a b ) OVER OVER ;
: Q ( a -- ) ." hi " . ." ! " ;
: MAIN ( -- ) 0 READ DUP 3 < IF Q ELSE ." big " DROP THEN 10 EMIT ;
