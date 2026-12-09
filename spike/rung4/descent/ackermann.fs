\ descent: 
\ tlmix: finished
\ Ends by a lexicographic order of its two arguments, which size-change finds.
: SKEY ( -- c ) KEY ;
: NIL ( -- l ) 0 0 PAIR 0 SWAP PAIR ;
: CONS ( h t -- l ) PAIR 1 SWAP PAIR ;
: NIL? ( l -- l f ) UNPAIR OVER 0 = -ROT PAIR SWAP ;
: UNCONS ( l -- h t ) UNPAIR SWAP DROP UNPAIR ;
: -ROT ( a b c -- c a b ) ROT ROT ;
: LIST3 ( -- l ) 1 2 3 NIL CONS CONS CONS ;
: ACK ( m n -- r ) OVER 0 = IF SWAP DROP 1 + ELSE DUP 0 = IF DROP 1 - 1 ACK ELSE OVER SWAP 1 - ACK SWAP 1 - SWAP ACK THEN THEN ;
: MAIN ( -- ) 2 2 ACK KEY + EMIT ;
