\ Stack shuffling: ROT and OVER on a mix of static and dynamic values, no recursion in MIX3.
\ Shows that shuffles cost nothing in the residual and static arithmetic is folded.
: MIX3 ( a b c -- x ) ROT OVER - SWAP DUP * + + ;
: . ( n -- ) DUP 10 < IF 48 + EMIT ELSE 10 /MOD . 48 + EMIT THEN ;
: E ( n -- ) DUP DUP 3 MIX3 SWAP 7 SWAP MIX3 . ;
