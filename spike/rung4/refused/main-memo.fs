\ // error: MAIN cannot be a memo point
\ spec: MAIN
: MAIN ( -- ) KEY IF 65 EMIT ELSE MAIN THEN ;
