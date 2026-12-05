\ Generalization: the counter i is static and grows; only n, dynamic, stops it.
: CNT ( n i -- ) OVER OVER SWAP < IF DUP 48 + EMIT 1 + CNT ELSE DROP DROP THEN ;
: E ( n -- ) 0 CNT ;
