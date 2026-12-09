\ spec: READ,WALK
\ static: 
\ dynamic: abc.
\ want: cba
\ Step 0: a dynamic list, read by KEY up to a full stop, built with tagged pairs, then walked back with an IF on the tag.
: SKEY ( -- c ) KEY ;
: NIL ( -- l ) 0 0 PAIR 0 SWAP PAIR ;
: CONS ( h t -- l ) PAIR 1 SWAP PAIR ;
: NIL? ( l -- l f ) UNPAIR OVER 0 = ROT ROT PAIR SWAP ;
: UNCONS ( l -- h t ) UNPAIR SWAP DROP UNPAIR ;
: READ ( l -- l ) KEY DUP 46 = IF DROP ELSE SWAP CONS READ THEN ;
: WALK ( l -- ) NIL? IF DROP ELSE UNCONS SWAP EMIT WALK THEN ;
: MAIN ( -- ) NIL READ WALK ;
