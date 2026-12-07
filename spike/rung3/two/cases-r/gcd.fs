\ gcd(n, 36) and gcd(n, 35), by remainders.
: . ( n -- ) DUP 10 < IF 48 + EMIT ELSE 10 /MOD . 48 + EMIT THEN ;
: GCD ( a b -- g ) DUP 0 = IF DROP ELSE SWAP OVER /MOD DROP GCD THEN ;
: E ( n -- ) DUP 36 GCD . 32 EMIT 35 GCD . ;
