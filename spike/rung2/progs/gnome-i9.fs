: READ ( n -- n ) KEY DUP 48 < IF DROP ELSE 48 - SWAP 10 * + READ THEN ;
: . ( n -- ) DUP 10 < IF 48 + EMIT ELSE 10 /MOD . 48 + EMIT THEN ;
: S20 ( a b c d e f g h i j k l m n o p q r s t -- x ) + + + + + + + + + + + + + + + + + + + ;
: MAIN ( -- ) 0 READ 1 2 3 4 5 6 7 8 9 10 11 12 13 14 15 16 17 18 19 S20 . 10 EMIT ;
