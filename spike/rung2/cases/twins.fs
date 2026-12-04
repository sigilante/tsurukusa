\ Two words of the same shape, differing only in literals: generalization must not fire,
\ or the interpreted program's text would become dynamic.
DEFER B ( n -- )
: A ( n -- ) DUP 0 = IF DROP ELSE 1 - 65 EMIT B THEN ;
: B ( n -- ) DUP 0 = IF DROP ELSE 1 - 66 EMIT A THEN ;
: E ( n -- ) A ;
