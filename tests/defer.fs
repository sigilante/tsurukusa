\ DEFER: mutual recursion. EVEN? and ODD? call each other.
DEFER ODD? ( n -- f )
: EVEN? ( n -- f ) DUP 0 = IF DROP 1 ELSE 1 - ODD? THEN ;
: ODD? ( n -- f ) DUP 0 = IF DROP 0 ELSE 1 - EVEN? THEN ;
: MAIN ( -- ) 10 EVEN? 48 + EMIT 7 EVEN? 48 + EMIT 7 ODD? 48 + EMIT 10 EMIT ;
