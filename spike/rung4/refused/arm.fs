\ // error: a word or an arm never returns
: L ( -- ) 66 EMIT L ;
: MAIN ( -- ) KEY IF L 67 EMIT ELSE 65 EMIT THEN 68 EMIT ;
