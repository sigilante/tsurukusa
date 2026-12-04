\ FIB and a decimal printer: recursion, IF/ELSE, /MOD.
: FIB ( n -- f ) DUP 2 < IF ELSE DUP 1 - FIB SWAP 2 - FIB + THEN ;
: . ( n -- ) DUP 10 < IF 48 + EMIT ELSE 10 /MOD . 48 + EMIT THEN ;
: MAIN ( -- ) 0 FIB . 10 EMIT 1 FIB . 10 EMIT 10 FIB . 10 EMIT 20 FIB . 10 EMIT ;
