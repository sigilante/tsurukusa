\ Mutual recursion through DEFER: EVEN? and ODD? call each other on a dynamic n.
\ Shows that a cycle between two words closes as one memoized residual pair.
DEFER ODD? ( n -- f )
: EVEN? ( n -- f ) DUP 0 = IF DROP 1 ELSE 1 - ODD? THEN ;
: ODD? ( n -- f ) DUP 0 = IF DROP 0 ELSE 1 - EVEN? THEN ;
: E ( n -- ) DUP EVEN? 48 + EMIT ODD? 48 + EMIT ;
