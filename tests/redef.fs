\ A later definition replaces the earlier body for every caller, earlier ones too: calls bind
\ by id. SHOW was compiled calling the first DIGIT; it runs the second.
: DIGIT ( n -- c ) 48 + ;
: SHOW ( n -- ) DIGIT EMIT ;
: DIGIT ( n -- c ) 65 + ;
: MAIN ( -- ) 0 SHOW 1 SHOW 10 EMIT ;
