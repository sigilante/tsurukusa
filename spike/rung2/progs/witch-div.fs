: D ( f -- ) IF 7 0 /MOD + 48 + EMIT ELSE 66 EMIT THEN ;
: MAIN ( -- ) KEY 48 - D 10 EMIT ;
