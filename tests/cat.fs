\ Copy stdin to stdout: KEY, EMIT, end of input (2^32 - 1), IF without ELSE is not used.
: CAT ( -- ) KEY DUP 4294967295 = IF DROP ELSE EMIT CAT THEN ;
: MAIN ( -- ) CAT ;
