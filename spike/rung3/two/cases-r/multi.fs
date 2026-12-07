\ Words of several outputs, and an entry that leaves two.
: . ( n -- ) DUP 10 < IF 48 + EMIT ELSE 10 /MOD . 48 + EMIT THEN ;
: 3UP ( n -- a b c ) DUP 1 + DUP 1 + ;
: MIX ( a b c -- x y ) ROT OVER * ROT ROT - DUP 5 < IF ELSE DROP 4 THEN ;
: E ( n -- x y ) 3UP MIX OVER . 44 EMIT DUP 4 = IF 33 ELSE 63 THEN EMIT ;
