\ descent: L
\ tlmix: runaway
\ 1 becomes 0 on one arm only; with more than 8 alternatives the arms are joined, and the join must not count as equal to n, or a test of n would vouch that 0 1 - does not wrap.
: SKEY ( -- c ) KEY ;
: NIL ( -- l ) 0 0 PAIR 0 SWAP PAIR ;
: CONS ( h t -- l ) PAIR 1 SWAP PAIR ;
: NIL? ( l -- l f ) UNPAIR OVER 0 = -ROT PAIR SWAP ;
: UNCONS ( l -- h t ) UNPAIR SWAP DROP UNPAIR ;
: -ROT ( a b c -- c a b ) ROT ROT ;
: L ( n -- ) DUP 0 = IF DROP ELSE DUP DUP 1 = IF 1 - ELSE THEN DUP 3 * 2 < IF 1 ELSE 2 THEN SWAP DUP 3 * 4 < IF 1 ELSE 2 THEN SWAP DUP 3 * 6 < IF 1 ELSE 2 THEN SWAP DUP 3 * 8 < IF 1 ELSE 2 THEN SWAP SWAP DROP SWAP DROP SWAP DROP SWAP DROP OVER 1 < IF DROP DROP ELSE SWAP DROP 1 - L THEN THEN ;
: MAIN ( -- ) 1 L ;
