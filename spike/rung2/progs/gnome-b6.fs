: . ( n -- ) DUP 10 < IF 48 + EMIT ELSE 10 /MOD . 48 + EMIT THEN ;
: READ ( n -- n ) KEY DUP 48 < IF DROP ELSE 48 - SWAP 10 * + READ THEN ;
: D ( a b c d e f g -- x ) + + + + + + ;
: E ( a b c d e f g -- x ) ROT ROT SWAP ROT OVER + + + + + + + ;
: MAIN ( -- ) 0 READ DUP DUP 1 2 3 4 D . 10 EMIT 0 READ 1 2 3 4 5 6 E . 10 EMIT ;
