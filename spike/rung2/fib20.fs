\ FIB on 20 only: the baseline for rung 2's Jones-optimality bar.
: FIB ( n -- f ) DUP 2 < IF ELSE DUP 1 - FIB SWAP 2 - FIB + THEN ;
: . ( n -- ) DUP 10 < IF 48 + EMIT ELSE 10 /MOD . 48 + EMIT THEN ;
: MAIN ( -- ) 20 FIB . 10 EMIT ;
