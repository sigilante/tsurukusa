\ FIB on a number read from the input: the subject for mix(tsk.fs, this source).
: FIB ( n -- f ) DUP 2 < IF ELSE DUP 1 - FIB SWAP 2 - FIB + THEN ;
: . ( n -- ) DUP 10 < IF 48 + EMIT ELSE 10 /MOD . 48 + EMIT THEN ;
: READ ( n -- n ) KEY DUP 48 < IF DROP ELSE 48 - SWAP 10 * + READ THEN ;
: MAIN ( -- ) 0 READ FIB . 10 EMIT ;
