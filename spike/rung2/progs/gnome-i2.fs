: READ ( n -- n ) KEY DUP 48 < IF DROP ELSE 48 - SWAP 10 * + READ THEN ;
: . ( n -- ) DUP 10 < IF 48 + EMIT ELSE 10 /MOD . 48 + EMIT THEN ;
: NIP ( a b -- b ) SWAP DROP ;
: 2DUP ( a b -- a b a b ) OVER OVER ;
: M8 ( a b c d e f g h -- x ) + + + + + + + ;
: M9 ( a b c d e f g h i -- x ) + M8 ;
: MAIN ( -- ) 0 READ DUP DUP DUP DUP DUP DUP DUP DUP M9 . 10 EMIT ;
