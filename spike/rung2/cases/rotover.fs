: MIX3 ( a b c -- x ) ROT OVER - SWAP DUP * + + ;
: . ( n -- ) DUP 10 < IF 48 + EMIT ELSE 10 /MOD . 48 + EMIT THEN ;
: E ( n -- ) DUP DUP 3 MIX3 SWAP 7 SWAP MIX3 . ;
