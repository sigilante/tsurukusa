\ The program the toy interpreter runs: FIB and a decimal printer, entered at E.
: FIB ( n -- f ) DUP 2 < IF ELSE DUP 1 - FIB SWAP 2 - FIB + THEN ;
: . ( n -- ) DUP 10 < IF 48 + EMIT ELSE 10 /MOD . 48 + EMIT THEN ;
: E ( n -- ) FIB . ;
