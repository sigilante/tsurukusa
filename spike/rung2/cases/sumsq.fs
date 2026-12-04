\ Non-tail recursion with a helper word (SQ) that mix should inline: sum of squares 1..n.
: SQ ( n -- m ) DUP * ;
: SUMSQ ( n -- s ) DUP 0 = IF ELSE DUP SQ SWAP 1 - SUMSQ + THEN ;
: . ( n -- ) DUP 10 < IF 48 + EMIT ELSE 10 /MOD . 48 + EMIT THEN ;
: E ( n -- ) SUMSQ . ;
