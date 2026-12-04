DEFER ODD? ( n -- f )
: EVEN? ( n -- f ) DUP 0 = IF DROP 1 ELSE 1 - ODD? THEN ;
: ODD? ( n -- f ) DUP 0 = IF DROP 0 ELSE 1 - EVEN? THEN ;
: E ( n -- ) DUP EVEN? 48 + EMIT ODD? 48 + EMIT ;
