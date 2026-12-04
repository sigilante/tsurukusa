\ Lists from PAIR: a cell is ( tag . ( head . tail ) ), nil is ( 0 . ( 0 . 0 ) ).
: CONS ( h t -- l ) PAIR 1 SWAP PAIR ;
: NIL ( -- l ) 0 0 PAIR 0 SWAP PAIR ;
: SPLIT ( l -- p g ) UNPAIR SWAP ;
: STR= ( a b -- f )
  SPLIT ROT SPLIT ROT        \ p2 p1 g1 g2
  OVER OVER * 0 =
  IF = ROT DROP SWAP DROP
  ELSE DROP DROP UNPAIR ROT UNPAIR ROT SWAP STR= ROT ROT = *
  THEN ;
: AB ( -- l ) 97 98 NIL CONS CONS ;
: AC ( -- l ) 97 99 NIL CONS CONS ;
: A ( -- l ) 97 NIL CONS ;
: .F ( f -- ) 48 + EMIT ;
: MAIN ( -- ) AB AB STR= .F AB AC STR= .F A AB STR= .F NIL NIL STR= .F ." ok" 10 EMIT ;
