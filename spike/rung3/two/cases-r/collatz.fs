\ The steps from n + 1 down to 1.
: . ( n -- ) DUP 10 < IF 48 + EMIT ELSE 10 /MOD . 48 + EMIT THEN ;
: HALF ( n -- q r ) 2 /MOD SWAP ;
: STEP ( n -- m ) DUP HALF IF DROP 3 * 1 + ELSE SWAP DROP THEN ;
: GO ( s n -- s ) DUP 1 = IF DROP ELSE STEP SWAP 1 + SWAP GO THEN ;
: E ( n -- ) 1 + 0 SWAP GO . ;
